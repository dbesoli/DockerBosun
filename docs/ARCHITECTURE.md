# DockerBosun — Architecture

DockerBosun is a Telegram bot that manages a **fleet of Docker hosts** (N nodes) from a single
Telegram chat. Every node runs the same binary; one node is the **leader** at any moment and owns
the Telegram client. If the leader goes down, the highest-priority surviving node automatically
takes over; it relinquishes the role when a higher-priority node returns.

The bot is a **from-scratch .NET 9 implementation** with a peer-to-peer cluster, no central
coordination store, and full container/stack (Docker Compose) control.

---

## Solution layout

```
DockerBosun.sln
├── src/
│   ├── DockerBosun.Core        # Models + abstractions + config (no external deps)
│   │     ├── Models/           # NodeInfo, ContainerInfo, StackInfo, ClusterState, DockerEvent...
│   │     ├── Abstractions/     # IDockerService, IClusterService, IRpcClient, INotifier...
│   │     └── Configuration/    # BotConfig, NodeConfig, ...
│   ├── DockerBosun.Docker      # Docker.DotNet + docker compose exec + update checker
│   ├── DockerBosun.Cluster     # ClusterService, leader election, fleet service,
│   │                           # RPC DTOs/clients, node clients, update checker,
│   │                           # event filter/debouncer
│   ├── DockerBosun.Telegram    # Gateway abstraction, command router, keyboards, formatters
│   └── DockerBosun.Host        # Composition root: DI wiring, RPC server (ASP.NET minimal API),
│                               # HTTP RPC client, hosted services, Docker event source, Dockerfile
└── tests/
      ├── DockerBosun.Cluster.Tests   # leader election, peer-list merge
      ├── DockerBosun.Docker.Tests    # stack grouping from labels, digest comparison
      └── DockerBosun.Telegram.Tests  # keyboard builders / navigation state machine
```

**Framework**: .NET 9, Generic Host / Worker Service; each service is an `IHostedService`.

**Pure / IO split**: `Core` has no external dependencies; pure logic (leader election, stack
grouping, digest comparison, event filtering) lives there and is fully unit-tested without Docker or
Telegram. I/O implementations (RPC server, Docker socket, Telegram polling) live in `Host` and
implement the `Core` interfaces.

**Test framework**: xUnit.

### Key libraries

| Library | Role |
|---------|------|
| `Telegram.Bot` | Telegram client (long-polling) |
| `Docker.DotNet` | Docker Engine API over the local Unix socket |
| ASP.NET Core minimal API | RPC server |
| `docker compose` (child process) | Stack pull / up operations |

---

## Services per node

| Service | Responsibility | Active on |
|---------|----------------|-----------|
| **ClusterService** | Peer list, heartbeats, liveness, deterministic leader election | all nodes |
| **RpcServer** (HTTP `:9100`) | Endpoints peers call (list, action, notify, propagate config) | all nodes |
| **RpcClient** | Typed HTTP client to call peers | all nodes |
| **DockerService** | Local Docker via Docker.DotNet + `docker compose` for stacks | all nodes |
| **EventMonitor** | Watch local Docker events; push to the current leader | all nodes |
| **TelegramService** | Polling, command handlers, inline-button navigation, notifications | **leader only** |
| **UpdateMonitor** | Periodic fleet-wide update checks and proactive notifications | **leader only** |

---

## Cluster and failover

### Leader election

Leader election is **deterministic and fully local** — no voting, no consensus, no external store.

- Every node sends a **heartbeat** to all peers every **~5 seconds**.
- A peer is considered **alive** if it has replied within **~15 seconds** (~3 missed beats).
- **Leader = the alive node with the highest priority** (tie-break: alphabetical `nodeId`).
- When a node computes that it should be leader and is not, it **starts** `TelegramService`.
- When it computes that it should no longer be leader (a higher-priority node returned), it
  **stops** `TelegramService` cleanly.

### Failover safety net

During a transition window, two nodes may momentarily both poll Telegram. Telegram returns
`409 Conflict` in this case; the receiving node backs off and releases the client. This is the
final safety net against dual-leader polling.

### Navigation state

Inline-button navigation state lives in the leader's process. If the leader changes mid-navigation
the user re-issues the command. Ephemeral navigation state is intentionally not replicated across
nodes.

---

## RPC layer

All inter-node communication uses plain HTTP on port `9100`. Every request must carry the header
`X-Bosun-Token: <shared-token>`; an invalid or missing token returns `401`.

### Endpoints

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/heartbeat` | POST | Receive a peer's heartbeat (id, priority, perceived leader); reply with own status |
| `/containers` | GET | Return this node's local containers/stacks |
| `/action` | POST | Execute a local action: `start`/`stop`/`restart`/`upgrade` |
| `/update-check` | GET | Check which local images have a newer registry version |
| `/upgrade` | POST | Pull and restart a stack via `docker compose` |
| `/notify` | POST | Receive a peer's Docker event for forwarding to Telegram |
| `/peers` | POST | Receive an updated peer list (propagated on `/addnode`/`/removenode`) |

### Typed client and DTOs

`DockerBosun.Cluster` contains the RPC DTOs, DTO mappers, and a typed `HttpRpcClient` that wraps
all endpoint calls with the shared-token header, timeout handling, and per-node failure isolation.

---

## Fleet operations

`IFleetService` aggregates and routes operations across all nodes:

- Requests targeting **this node** go directly to the local `IDockerService`.
- Requests targeting a **remote node** go through `HttpRpcClient` to that node's RPC server.
- Failures on one node are isolated; other nodes continue to respond.
- Concurrent per-node calls run in parallel where possible (e.g., fleet-wide container listing).

The leader attributes containers to nodes by wrapping each peer's RPC result as
`NodeContainers { NodeId, GroupedContainers }` at the aggregation layer. `NodeId` is not threaded
into `ContainerInfo` itself (a local Docker layer does not need to know its own node id).

---

## Telegram layer

### Authorization

A single authorized Telegram user id (`BOSUN_TELEGRAM_ALLOWED_USER_ID`). Messages from any other
id are silently ignored and logged.

### Navigation

Interaction is **inline-button driven**. The user types a command and navigates with buttons
(node → container/stack → action → confirm) without needing to remember exact names.

### Commands

| Command | Description |
|---------|-------------|
| `/start` | Welcome + main menu |
| `/list` | Fleet containers grouped **node → stack → container** with status icons |
| `/run` | Node → stopped container → start |
| `/stop` | Node → running container → stop |
| `/restart` | Node → container → restart |
| `/info` | Node → container → detail card (image, status, ports, mounts, health) |
| `/update` | Check the whole fleet for newer image versions |
| `/upgrade` | Node → stack with an update → `docker compose pull && up -d` (with confirmation) |
| `/upgradeall` | Upgrade everything with an available update (global confirmation) |
| `/cluster` | Current leader, number of followers, cluster health |
| `/nodes` | All nodes with role, container count, and reachability |
| `/addnode` / `/removenode` | Manage the peer list live |

### Callback scheme

- **Bare verb** — main-menu button, routed as a command word.
- **`node:action:id`** — three-field scheme for node-scoped actions (node identity, action type,
  target container/stack id).

---

## Image updates

Update detection compares the **local image digest** (`RepoDigests`, populated via image inspect)
with the **remote registry digest** (via `docker buildx imagetools inspect`, which resolves
multi-arch index digests). If they differ, an update is available.

- Stack upgrades run `docker compose pull && docker compose up -d` in the stack folder.
- `/upgrade` targets a single stack; `/upgradeall` upgrades every stack with a pending update.
- Private-registry credentials are supported in config.
- `UpdateMonitor` (leader-only) checks on a configurable interval (default 72 hours) and announces
  only **newly-appeared** updates (a persistent set avoids re-announcing on each cycle).

---

## Docker events

Each node watches its own Docker daemon's event stream (`DockerEventSource`, server-side
`type=container` filter). Events pass through two pure stages before delivery:

1. **`EventFilter`** — keeps only the configured `monitored` event types; drops events for
   containers in the `ignored` list.
2. **`EventDebouncer`** — suppresses duplicate events for the same `(container, action)` pair
   within a 30-second window.

After filtering and debouncing:

- The **leader** sends the event directly to Telegram.
- A **follower** pushes it to the current leader via RPC `/notify`.

This ensures exactly one Telegram message per event, regardless of which node generated it.

---

## Configuration

Configuration is split into two layers.

### Layer 1 — identity and secrets (environment variables, set once per node)

```
BOSUN_NODE_ID=node-a
BOSUN_PRIORITY=100
BOSUN_SHARED_TOKEN=<shared-token>
BOSUN_TELEGRAM_BOT_TOKEN=<bot-token>
BOSUN_TELEGRAM_ALLOWED_USER_ID=<user-id>
BOSUN_DOCKER_BASE_PATH=/home/user/docker
BOSUN_RPC_PORT=9100
```

The shared token is the trust anchor for all inter-node RPC calls. It is placed manually on each
node and is never written or transmitted by the bot itself.

### Layer 2 — mutable cluster state (`./mounts/cluster.json`, edited live via the bot)

```json
{
  "peers": [
    { "nodeId": "node-a", "host": "192.168.1.10", "port": 9100, "priority": 100 },
    { "nodeId": "node-b", "host": "192.168.1.11", "port": 9100, "priority": 50 }
  ],
  "updateCheck": { "enabled": true, "intervalHours": 72, "ignored": ["watchtower"] },
  "events":      { "enabled": true, "monitored": ["start","stop","die","create"], "ignored": [] }
}
```

`/addnode` and `/removenode` mutate `peers` and propagate the updated list to all live nodes; each
node persists it to its own `cluster.json`.

---

## Deployment

- Multi-arch image `dockerbosun` built with `docker buildx` for `linux/arm64` + `linux/amd64`.
- Each node runs its own Compose stack (`/home/user/docker/dockerbosun/`) with:
  - `/var/run/docker.sock` mounted (Docker control).
  - `./mounts/cluster.json` on a persisted volume (mutable cluster state).
  - `.env` with the secrets/identity layer (Layer 1).
  - Port `9100` published on the LAN for peer RPC.
- The base image is Alpine (small footprint) with the Docker CLI included (required for
  `docker buildx imagetools inspect` during update detection and `docker compose` for upgrades).

---

## Error handling

| Situation | Behaviour |
|-----------|-----------|
| Peer unreachable | Marked *down* in cluster state; `/list` and `/nodes` show it offline; actions targeting it return a clear error message |
| Leader change | `TelegramService` stops/starts cleanly; in-flight button navigation is lost — re-issue the command |
| Telegram `409 Conflict` | Node backs off and releases polling — dual-leader safety net |
| Docker socket error | Reported to the caller with detail; process stays up |
| Invalid RPC token | `RpcServer` returns `401` and logs the attempt |
| `docker compose` failure on upgrade | `stderr` is captured and reported via Telegram; the stack is not left in a half-applied state silently |
| Event during leader election gap | Dropped (safe direction — never duplicated); documented behaviour |
