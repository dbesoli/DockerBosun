# DockerBosun — Deployment guide

Run DockerBosun as a container on each node. The image is built locally on each node (no registry); the Alpine base is multi-arch, so the same `Dockerfile` builds on the ARM64 RPi and the amd64 Mac mini.

## Prerequisites (per node)
- Docker Engine + Docker Compose v2.
- `docker buildx` available (bundled with modern Docker; used for update detection).
- `docker login` to any private registries you pull from (the bot reuses the host's `~/.docker/config.json`).
- A Telegram bot token (from @BotFather) and your numeric Telegram user id (from @userinfobot) — the same on every node.

> **Important — create `~/.docker/config.json` before first run.** `compose.yaml` bind-mounts it read-only. If the file does not exist, Docker creates a *directory* at that path and update detection breaks. Ensure it exists:
> ```bash
> docker login   # creates ~/.docker/config.json, or:
> mkdir -p ~/.docker && [ -f ~/.docker/config.json ] || echo '{}' > ~/.docker/config.json
> ```

## Per-node setup

1. **Get the code** on the node (clone or `git pull`) into a working directory, e.g. `~/docker/dockerbosun/`.

2. **Configure `.env`** (copy and edit):
   ```bash
   cp .env.example .env
   ```
   | Variable | rpi5 | macmini | Notes |
   |----------|------|---------|-------|
   | `BOSUN_NODE_ID` | `rpi5` | `mini` | unique per node |
   | `BOSUN_PRIORITY` | `100` | `50` | higher wins leadership |
   | `BOSUN_SHARED_TOKEN` | *same on all nodes* | *same* | cluster RPC secret |
   | `BOSUN_TELEGRAM_BOT_TOKEN` | *same* | *same* | from BotFather |
   | `BOSUN_TELEGRAM_ALLOWED_USER_ID` | *your id* | *your id* | |
   | `BOSUN_DOCKER_BASE_PATH` | `/home/user/docker` | `/home/user/docker` | each node's stacks base dir (set to that node's actual path) |
   | `BOSUN_RPC_PORT` | `9100` | `9100` | RPC/heartbeat port |
   | `BOSUN_CLUSTER_FILE` | `/app/mounts/cluster.json` | `/app/mounts/cluster.json` | inside the container (mounted) |

3. **Seed the peer list** at `./mounts/cluster.json` with the OTHER node(s) as peers (a node does not list itself). On the RPi:
   ```json
   {
     "peers": [
       { "nodeId": "mini", "host": "192.168.1.11", "port": 9100, "priority": 50 }
     ],
     "updateCheck": { "enabled": true, "intervalHours": 72, "ignored": [] },
     "events": { "enabled": true, "monitored": ["start","stop","die","create"], "ignored": [] }
   }
   ```
   On the Mac mini, list the RPi (`192.168.1.10`, priority 100) instead. (You can also adjust peers live with `/addnode`/`/removenode`.)

4. **Build and run:**
   ```bash
   docker compose up -d --build
   ```

5. **Verify:**
   ```bash
   docker logs dockerbosun
   ```
   You should see the cluster heartbeat loop start and `Now listening on http://0.0.0.0:${BOSUN_RPC_PORT}` (e.g. `:9100`). Then in Telegram, `/nodes` should list both nodes with their roles.

> **Note — `BOSUN_CLUSTER_FILE` is an in-container path.** Under the container it MUST be `/app/mounts/cluster.json` (matching the `./mounts:/app/mounts` bind). The host-path example in `src/DockerBosun.Host/README.md` applies only to running with `dotnet run`, not to the container.
>
> **Caveat — don't upgrade DockerBosun's own stack from the bot.** The dockerbosun stack lives under `BOSUN_DOCKER_BASE_PATH`, so it appears in `/list` and `/upgradeall`. Upgrading its own container mid-command will interrupt the command (it self-heals via `restart: unless-stopped`). Pull + recreate the dockerbosun stack manually (`docker compose up -d --build` in its dir) instead of via `/upgrade`.

## What the mounts are for
The `compose.yaml` mounts four things, each required:
- **`/var/run/docker.sock`** — the bot controls Docker (list/start/stop/restart, events).
- **`~/.docker/config.json` (ro)** — registry auth so `docker buildx imagetools inspect` can read remote digests for `/update`.
- **`./mounts` → `/app/mounts`** — persists `cluster.json` (peers + update/event config).
- **`${BOSUN_DOCKER_BASE_PATH}` at the same path** — so `/upgrade` can `docker compose pull && up -d` inside each stack's working directory (the compose label points at a host path; mounting it at the identical path lets the in-container CLI find it, and the host daemon resolves the stack's own volume paths correctly).

The container runs as `root` so the Docker CLI can use the mounted socket and `config.json`.

## Bot avatar
Set the bot's avatar in @BotFather (`/setuserpic`) using `src/Ressources/icons/ring-inner_512.png` (or `ring-inner_telegram_512.png`).

## Smoke tests
After both nodes are up, run the checklists in `src/DockerBosun.Host/README.md`:
- **Cluster/failover:** `/nodes`, `/cluster`, stop the RPi → the Mac takes over within ~15s → RPi back reclaims.
- **Actions:** `/list`, `/stop`/`/run`/`/restart` a container on either node, `/info`.
- **Updates:** `/update`, `/upgrade`, `/upgradeall`; the proactive monitor.
- **Events:** start/stop a container → a `🔔` message from the leader.
