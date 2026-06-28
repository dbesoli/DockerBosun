# 🔱 DockerBosun

**A .NET 9 Telegram bot for managing a fleet of Docker hosts — peer-to-peer, no central dependency.**

DockerBosun lets you control containers across multiple Docker nodes from a single Telegram chat.
Every node runs the same binary. One node is the **leader** and owns the Telegram client; if it
goes down, the highest-priority surviving node takes over automatically and relinquishes when a
higher-priority node comes back. No coordinator, no message broker, no single point of failure.

Inspired by the idea behind [dgongut/docker-controller-bot](https://github.com/dgongut/docker-controller-bot);
DockerBosun is an independent, from-scratch .NET implementation with its own architecture and identity.

---

## Features

### Fleet control
- Manage N Docker nodes from one Telegram chat with a single authorized user.
- Inline-button-driven navigation — no need to memorize container names.
- `/list` shows containers grouped **node → stack → container** with live status icons across the whole fleet.
- Container actions (`/run`, `/stop`, `/restart`, `/info`) routed to the correct node transparently.
- Callback data carries `node:action:id` so buttons work correctly after a leader change.

### High-availability leader election
- Deterministic, peer-to-peer: no voting, no consensus, no external store.
- Each node sends heartbeats every ~5 s; a peer is considered alive within a ~15 s liveness window.
- Leader = the alive node with the highest configured priority (tie-break: alphabetical node id).
- On a leader change, `TelegramService` is started/stopped cleanly; Telegram `409 Conflict` serves as the final safety net against dual-leader polling.

### Cluster management
- `/cluster` — leader + follower count + health.
- `/nodes` — all nodes with role, container count, and reachability.
- `/addnode` / `/removenode` — manage the peer list live; changes propagate to all nodes and persist in `cluster.json`.

### Image updates
- Detects image updates by comparing local `RepoDigests` against the remote manifest digest (`docker buildx imagetools inspect`), multi-arch aware.
- `/update` — fleet-wide update report (stack containers are upgradable; standalone containers are reported).
- `/upgrade` — pick a stack → `docker compose pull && docker compose up -d` on its node.
- `/upgradeall` — upgrades every stack with an available update and reports a per-stack summary.
- **Proactive monitor** (leader-only): checks for updates at a configurable interval; announces only newly-appeared updates to avoid repeated noise.

### Docker-event notifications
- Each node watches its own Docker events; followers push them to the current leader — no duplicate notifications.
- Configurable: which event actions to monitor (`start`, `stop`, `die`, `create`, …) and which containers to ignore.
- Per-container debounce (~30 s) prevents restart-loop floods.

---

## Telegram commands

| Command | Description |
|---------|-------------|
| `/start` | Welcome message and command menu |
| `/list` | Fleet containers grouped node → stack → container |
| `/run` | Start a stopped container |
| `/stop` | Stop a running container |
| `/restart` | Restart a container |
| `/info` | Detailed container card (image, status, ports, mounts, health) |
| `/update` | Check the whole fleet for image updates |
| `/upgrade` | Pull and recreate a specific stack |
| `/upgradeall` | Upgrade every stack that has an available update |
| `/cluster` | Leader identity, follower count, cluster health |
| `/nodes` | All nodes with roles and reachability |
| `/addnode` | Add a peer node to the cluster live |
| `/removenode` | Remove a peer node from the cluster live |

---

## Quick start

### Prerequisites

- Docker Engine + Docker Compose v2 on each node.
- `docker buildx` available (bundled with modern Docker Desktop / Engine).
- A Telegram bot token from [@BotFather](https://t.me/BotFather) and your numeric Telegram user id
  from [@userinfobot](https://t.me/userinfobot) — the **same values on every node**.
- `~/.docker/config.json` must exist before first run (see [docs/DEPLOY.md](docs/DEPLOY.md)).

For the full per-node setup guide, including the `cluster.json` peer seed file, see
**[docs/DEPLOY.md](docs/DEPLOY.md)**.

### Environment variables

Each node needs its own `.env` file (copy `.env.example`):

| Variable | Example | Notes |
|----------|---------|-------|
| `BOSUN_NODE_ID` | `node-a` | Unique identifier for this node |
| `BOSUN_PRIORITY` | `100` | Higher value wins leadership (tie-break: alphabetical node id) |
| `BOSUN_SHARED_TOKEN` | `changeme` | Cluster RPC secret — **identical on all nodes** |
| `BOSUN_TELEGRAM_BOT_TOKEN` | `123456:ABC-…` | From @BotFather — **same on all nodes** |
| `BOSUN_TELEGRAM_ALLOWED_USER_ID` | `987654321` | Your numeric Telegram user id |
| `BOSUN_DOCKER_BASE_PATH` | `/home/user/docker` | Directory where your Compose stacks live on this node |
| `BOSUN_RPC_PORT` | `9100` | Port exposed for inter-node RPC and heartbeats |
| `BOSUN_CLUSTER_FILE` | `/app/mounts/cluster.json` | Path to the mutable peer list (container-side path) |

Seed `./mounts/cluster.json` with the **other** nodes as peers (a node does not list itself).
Example for `node-a` (priority 100, address `192.168.1.10`):

```json
{
  "peers": [
    { "nodeId": "node-b", "host": "192.168.1.11", "port": 9100, "priority": 50 }
  ],
  "updateCheck": { "enabled": true, "intervalHours": 72, "ignored": [] },
  "events": { "enabled": true, "monitored": ["start","stop","die","create"], "ignored": [] }
}
```

Then, on each node:

```bash
docker compose up -d --build
```

---

## Architecture

DockerBosun is a single process per node. Cooperating services:

| Service | Runs on |
|---------|---------|
| **ClusterService** — heartbeats, liveness tracking, leader election | All nodes |
| **RpcServer** — HTTP minimal API (`/heartbeat`, `/containers`, `/action`, `/update-check`, `/notify`, `/peers`) | All nodes |
| **RpcClient** — typed HTTP client to call peers | All nodes |
| **DockerService** — Docker.DotNet + `docker compose` child process | All nodes |
| **EventMonitor** — watches local Docker events, pushes to the current leader | All nodes |
| **TelegramService** — Telegram polling, command handlers, inline keyboard navigation | Leader only |
| **UpdateMonitor** — periodic fleet-wide update check and announcement | Leader only |

All RPC calls carry a shared `X-Bosun-Token` header; unauthenticated requests return `401`.

For a full description of the election algorithm, RPC protocol, and failover mechanics, see
**[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

---

## Building and tests

```bash
# Build the whole solution
dotnet build

# Run the 141-test suite (xUnit; no Docker/Telegram required)
dotnet test

# Build and start as a container (requires .env and mounts/cluster.json in place)
docker compose up -d --build
```

Test projects:
- `DockerBosun.Cluster.Tests` — leader election, peer-list merge, role transitions.
- `DockerBosun.Docker.Tests` — stack grouping from Compose labels, digest comparison.
- `DockerBosun.Telegram.Tests` — keyboard builders, navigation state machine.
- `DockerBosun.Core.Tests` — pure model and codec logic.

---

## Tech stack

| Component | Technology |
|-----------|-----------|
| Runtime | .NET 9 (Generic Host / Worker Service) |
| Telegram client | [Telegram.Bot](https://github.com/TelegramBots/Telegram.Bot) |
| Docker API | [Docker.DotNet](https://github.com/dotnet/Docker.DotNet) |
| RPC server | ASP.NET Core minimal API |
| Stack operations | `docker compose` child process |
| Container image | Alpine (multi-arch: `linux/arm64` + `linux/amd64`) |
| Test framework | xUnit |

---

## License

DockerBosun is released under the **GNU Affero General Public License v3.0 (AGPL-3.0)**.
See [LICENSE](LICENSE) for the full text.

AGPL-3.0 is chosen because DockerBosun is a network-facing service: the copyleft extends to
deployments where users interact over a network, not just to distributed copies of the binary.
If you run a modified version and offer it as a service, AGPL-3.0 requires you to make the
source available.

---

## Credits

Conceptually inspired by the idea behind
[dgongut/docker-controller-bot](https://github.com/dgongut/docker-controller-bot).
DockerBosun is an independent, from-scratch .NET implementation with a different architecture
(peer-to-peer leader election, multi-node fleet aggregation, xUnit test suite) and no shared code.
