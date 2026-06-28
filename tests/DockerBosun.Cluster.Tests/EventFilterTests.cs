using System.Collections.Generic;
using DockerBosun.Cluster;
using DockerBosun.Core.Configuration;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class EventFilterTests
    {
        private static EventsConfig Config()
        {
            return new EventsConfig
            {
                Enabled = true,
                Monitored = new List<string> { "start", "stop", "die", "create" },
                Ignored = new List<string>()
            };
        }

        [Fact]
        public void ShouldNotify_MonitoredAndNotIgnored_True()
        {
            Assert.True(EventFilter.ShouldNotify("die", "web", Config()));
        }

        [Fact]
        public void ShouldNotify_UnmonitoredAction_False()
        {
            Assert.False(EventFilter.ShouldNotify("pause", "web", Config()));
        }

        [Fact]
        public void ShouldNotify_IgnoredContainer_False()
        {
            EventsConfig config = Config();
            config.Ignored.Add("noisy");
            Assert.False(EventFilter.ShouldNotify("die", "noisy", config));
        }

        [Fact]
        public void ShouldNotify_Disabled_False()
        {
            EventsConfig config = Config();
            config.Enabled = false;
            Assert.False(EventFilter.ShouldNotify("die", "web", config));
        }
    }
}
