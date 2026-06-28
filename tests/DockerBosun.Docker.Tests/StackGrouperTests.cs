using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Models;
using DockerBosun.Docker;
using Xunit;

namespace DockerBosun.Docker.Tests
{
    public class StackGrouperTests
    {
        private static ContainerInfo Make(string name, string? stack, string? workingDir)
        {
            return new ContainerInfo
            {
                Id = name + "-id",
                Name = name,
                Image = "img:latest",
                State = ContainerState.Running,
                StatusText = "Up",
                StackName = stack,
                ServiceName = stack is null ? null : name,
                WorkingDir = workingDir,
                Labels = new Dictionary<string, string>()
            };
        }

        [Fact]
        public void Group_PutsLabelledContainersInStacks_AndOthersInStandalone()
        {
            List<ContainerInfo> input = new List<ContainerInfo>
            {
                Make("web", "blog", "/home/user/docker/blog"),
                Make("db", "blog", "/home/user/docker/blog"),
                Make("portainer", null, null)
            };

            GroupedContainers result = StackGrouper.Group(input);

            Assert.Single(result.Stacks);
            Assert.Equal("blog", result.Stacks[0].Name);
            Assert.Equal("/home/user/docker/blog", result.Stacks[0].WorkingDir);
            Assert.Equal(2, result.Stacks[0].Containers.Count);
            Assert.Single(result.Standalone);
            Assert.Equal("portainer", result.Standalone[0].Name);
        }

        [Fact]
        public void Group_OrdersStacksAlphabetically()
        {
            List<ContainerInfo> input = new List<ContainerInfo>
            {
                Make("z", "zeta", "/x/zeta"),
                Make("a", "alpha", "/x/alpha")
            };

            GroupedContainers result = StackGrouper.Group(input);

            Assert.Equal(new[] { "alpha", "zeta" }, result.Stacks.Select(s => s.Name).ToArray());
        }

        [Fact]
        public void Group_UsesFirstNonNullWorkingDirForStack()
        {
            List<ContainerInfo> input = new List<ContainerInfo>
            {
                Make("a", "s", null),
                Make("b", "s", "/real/dir")
            };

            GroupedContainers result = StackGrouper.Group(input);

            Assert.Equal("/real/dir", result.Stacks[0].WorkingDir);
        }

        [Fact]
        public void Group_EmptyInput_ReturnsEmptyResult()
        {
            GroupedContainers result = StackGrouper.Group(new List<ContainerInfo>());

            Assert.Empty(result.Stacks);
            Assert.Empty(result.Standalone);
        }
    }
}
