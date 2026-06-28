using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Models;

namespace DockerBosun.Docker
{
    /// <summary>Groups containers into compose stacks (by <see cref="ContainerInfo.StackName"/>)
    /// and a standalone bucket. Pure function — no I/O.</summary>
    public static class StackGrouper
    {
        public static GroupedContainers Group(IEnumerable<ContainerInfo> containers)
        {
            List<ContainerInfo> all = containers.ToList();

            List<StackInfo> stacks = all
                .Where(c => c.StackName is not null)
                .GroupBy(c => c.StackName!)
                .OrderBy(g => g.Key)
                .Select(g => new StackInfo
                {
                    Name = g.Key,
                    WorkingDir = g.Select(c => c.WorkingDir).FirstOrDefault(w => w is not null),
                    Containers = g.ToList()
                })
                .ToList();

            List<ContainerInfo> standalone = all
                .Where(c => c.StackName is null)
                .ToList();

            return new GroupedContainers
            {
                Stacks = stacks,
                Standalone = standalone
            };
        }
    }
}
