using System;
using System.Threading;
using Docker.DotNet;
using DockerBosun.Core.Models;
using DockerBosun.Docker;

// Connects to the local Docker engine and prints grouped containers.
// On Linux the default socket is unix:///var/run/docker.sock; Docker.DotNet
// picks the local default when no URI is supplied.
using (DockerClient client = new DockerClientConfiguration().CreateClient())
{
    DockerService service = new DockerService(client);
    GroupedContainers grouped = await service.ListGroupedAsync(CancellationToken.None);

    Console.WriteLine($"Stacks: {grouped.Stacks.Count}, Standalone: {grouped.Standalone.Count}");
    foreach (StackInfo stack in grouped.Stacks)
    {
        Console.WriteLine($"[stack] {stack.Name}  ({stack.WorkingDir})");
        foreach (ContainerInfo c in stack.Containers)
        {
            Console.WriteLine($"    - {c.Name}  {c.State}  {c.Image}");
        }
    }

    foreach (ContainerInfo c in grouped.Standalone)
    {
        Console.WriteLine($"[standalone] {c.Name}  {c.State}  {c.Image}");
    }
}
