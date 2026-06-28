# DockerBosun Host — running a cluster node

Each node runs this same Host. One node is the leader (owns the Telegram client); if it goes down, the highest-priority surviving node takes over automatically.

## Prerequisites
- A Telegram bot token (from @BotFather) and your Telegram numeric user id (from @userinfobot) — the SAME values on every node.
- Docker running locally on each node (`/var/run/docker.sock` accessible).
- The nodes can reach each other over the LAN on the RPC port.

## Environment variables (per node)
| Variable | rpi5 example | macmini example | Meaning |
|----------|--------------|-----------------|---------|
| `BOSUN_NODE_ID` | `rpi5` | `macmini` | This node's id (unique) |
| `BOSUN_PRIORITY` | `100` | `50` | Higher wins leadership |
| `BOSUN_SHARED_TOKEN` | `<token>` | `<same token>` | Cluster RPC secret (identical on all nodes) |
| `BOSUN_TELEGRAM_BOT_TOKEN` | `<bot token>` | `<same bot token>` | From BotFather (same on all nodes) |
| `BOSUN_TELEGRAM_ALLOWED_USER_ID` | `<your id>` | `<your id>` | Your Telegram user id |
| `BOSUN_DOCKER_BASE_PATH` | `/home/user/docker` | `/home/user/docker` | Stack base path |
| `BOSUN_RPC_PORT` | `9100` | `9100` | RPC / heartbeat port |
| `BOSUN_CLUSTER_FILE` | `/home/user/docker/dockerbosun/mounts/cluster.json` | `/home/user/docker/dockerbosun/mounts/cluster.json` | Mutable peer list path |

## cluster.json
Seed each node's `cluster.json` with the OTHER nodes as peers (a node does not list itself). On the RPi:
```json
{
  "peers": [
    { "nodeId": "macmini", "host": "192.168.1.11", "port": 9100, "priority": 50 }
  ],
  "updateCheck": { "enabled": true, "intervalHours": 72, "ignored": [] },
  "events": { "enabled": true, "monitored": ["start","stop","die","create"], "ignored": [] }
}
```
On the Mac mini, list the RPi (`192.168.1.10`, priority 100) instead. You can also add peers live with `/addnode <host>:<port>` once running.

## Run
```bash
export BOSUN_NODE_ID=rpi5
export BOSUN_PRIORITY=100
export BOSUN_SHARED_TOKEN=<token>
export BOSUN_TELEGRAM_BOT_TOKEN=<bot-token>
export BOSUN_TELEGRAM_ALLOWED_USER_ID=<your-id>
export BOSUN_DOCKER_BASE_PATH=/home/user/docker
export BOSUN_RPC_PORT=9100
export BOSUN_CLUSTER_FILE=/home/user/docker/dockerbosun/mounts/cluster.json
dotnet run --project src/DockerBosun.Host
```

## Two-node smoke checklist
1. Start both nodes. `/nodes` lists both with roles (rpi5 leader, macmini follower) and online status.
2. `/cluster` shows the leader and follower count.
3. `/list` shows containers from BOTH nodes, grouped by node.
4. `/stop`, tap a container on either node → it stops; `/list` confirms. `/run` and `/restart` likewise, on either node.
5. `/info`, tap any container → details from its node.
6. **Failover:** stop the RPi process. Within ~15s the Mac mini takes over Telegram (`/cluster` now shows macmini as leader; the bot keeps responding).
7. Bring the RPi back → it reclaims leadership (priority 100 > 50); `/cluster` shows rpi5 leader again.
8. `/addnode <host>:<port>` adds a peer live (discovered & propagated); `/removenode` removes one.
9. From a different Telegram account, any command → ignored (unauthorized).

Notes: only the leader polls Telegram, so during a brief transition Telegram may return `409 Conflict` to the losing node — this is expected and self-corrects. Docker-event notifications arrive in a later milestone.

## Updates

DockerBosun detects when a container's image has a newer version in its registry and can apply updates per stack.

### Requirements (on each node)
- `docker login` to any private registries (the bot reuses the host's `~/.docker/config.json`).
- `docker compose` v2 and `docker buildx` available (used for upgrades and remote digest lookups).

### Commands
- `/update` — checks the whole fleet and lists containers with a newer image, per node. Stack containers are upgradable; standalone containers (no compose project) are reported but must be upgraded manually.
- `/upgrade` — pick a stack with an update → the bot runs `docker compose pull && docker compose up -d` in that stack's working directory on its node.
- `/upgradeall` — upgrades every stack that has an update across the fleet and reports a per-stack ✅/❌ summary.

### Proactive monitor
The leader checks for updates every `updateCheck.intervalHours` (default 72h) and messages you about **newly-appeared** updates only (it won't repeat the same pending update each cycle). Configure in `cluster.json`:
```json
"updateCheck": { "enabled": true, "intervalHours": 72, "ignored": ["watchtower"] }
```
- `enabled: false` disables the proactive monitor (manual `/update` still works).
- `ignored` — container names to skip (e.g. ones that auto-update daily).
- Known limitation: the "already announced" set is in-memory, so a process restart re-announces current updates once.

### Update smoke checklist
1. `/update` → lists images with a newer version across both nodes (or "✅ The fleet is up to date.").
2. `/upgrade` → pick a stack → it pulls + recreates on that node; `/update` afterwards no longer lists it.
3. `/upgradeall` → summary of every upgraded stack.
4. Wait for (or shorten `intervalHours` to test) the proactive monitor → you receive a "⬆️ New updates available" message from the leader only.

## Events

DockerBosun notifies you about Docker container lifecycle events across the fleet.

### How it works
Each node watches its own Docker events; the **leader** forwards them to Telegram (only the leader sends, so no duplicates). Events are filtered by type and debounced (at most one notification per container+action per ~30s, so a restart-loop won't flood the chat).

### Configuration (`cluster.json`)
```json
"events": { "enabled": true, "monitored": ["start","stop","die","create"], "ignored": ["noisy-container"] }
```
- `enabled: false` turns event notifications off.
- `monitored` — the Docker event actions to report.
- `ignored` — container names to skip.

### Smoke checklist
1. With both nodes running, `docker start`/`docker stop` a container on either node (or stop/start one from the bot).
2. You receive a `🔔` message from the leader, e.g. `🔔 die: web on macmini`.
3. Trigger the same event many times quickly → you get one message, then silence for ~30s (debounce).
4. Add a container name to `events.ignored` in `cluster.json` → its events stop being reported.

### Known limitations
- Debounce state is in-memory and per-node, so a process restart can produce one extra message for a flapping container.
- An event that occurs exactly during a leader election (no current leader, up to the ~15s liveness window) may be missed — this is the safe failure direction (a drop, never a duplicate).
