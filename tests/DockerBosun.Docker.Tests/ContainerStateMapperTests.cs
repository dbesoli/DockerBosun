using DockerBosun.Core.Models;
using DockerBosun.Docker;
using Xunit;

namespace DockerBosun.Docker.Tests
{
    public class ContainerStateMapperTests
    {
        [Theory]
        [InlineData("running", ContainerState.Running)]
        [InlineData("exited", ContainerState.Exited)]
        [InlineData("created", ContainerState.Created)]
        [InlineData("restarting", ContainerState.Restarting)]
        [InlineData("paused", ContainerState.Paused)]
        [InlineData("dead", ContainerState.Dead)]
        [InlineData("RUNNING", ContainerState.Running)]
        [InlineData("something-new", ContainerState.Unknown)]
        [InlineData(null, ContainerState.Unknown)]
        public void FromDockerState_MapsKnownAndUnknownStates(string? input, ContainerState expected)
        {
            ContainerState result = ContainerStateMapper.FromDockerState(input);
            Assert.Equal(expected, result);
        }
    }
}
