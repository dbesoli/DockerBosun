# DockerBosun Smoke Test Tool

This is a manual verification tool that tests the Docker layer integration. It connects to the local Docker engine and prints grouped containers.

## Running the Tool

The tool is designed to run on a machine with Docker installed and running.

```bash
dotnet run --project tools/smoke
```

**Note:** This requires a Docker daemon running locally. On Linux, Docker.DotNet will connect to the default socket (`/var/run/docker.sock`). On macOS and Windows, ensure Docker Desktop is running.

## Expected Output

The tool prints containers grouped by Docker Compose project (stacks) and standalone containers:

```
Stacks: 2, Standalone: 1
[stack] myproject  (/path/to/docker-compose)
    - myproject_web_1  running  myimage:latest
    - myproject_db_1  running  postgres:15
[stack] another  (/path/to/another/compose)
    - another_app_1  running  app:1.0
[standalone] single_container  running  nginx:latest
```

Each container line includes:
- Name: The container's name
- State: Current state (running, exited, paused, etc.)
- Image: The image name and tag

## Verification

To verify the Docker layer is working correctly:
1. Ensure at least one Docker container or compose stack is running
2. Run the tool and confirm containers appear with correct names, states, and image information
3. Verify that containers from the same compose project are grouped together under a `[stack]` entry with the compose project name
4. Confirm standalone containers (not part of a compose project) appear under `[standalone]`
