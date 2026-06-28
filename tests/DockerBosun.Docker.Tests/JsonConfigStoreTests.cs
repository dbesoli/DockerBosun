using System;
using System.IO;
using DockerBosun.Core.Configuration;
using DockerBosun.Docker;
using Xunit;

namespace DockerBosun.Docker.Tests
{
    public class JsonConfigStoreTests : IDisposable
    {
        private readonly string _path;

        public JsonConfigStoreTests()
        {
            _path = Path.Combine(Path.GetTempPath(), "dockerbosun-test-" + Guid.NewGuid().ToString("N") + ".json");
        }

        public void Dispose()
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }

        [Fact]
        public void Load_MissingFile_ReturnsDefaults()
        {
            JsonConfigStore store = new JsonConfigStore(_path);

            ClusterFile file = store.Load();

            Assert.Empty(file.Peers);
            Assert.True(file.UpdateCheck.Enabled);
            Assert.Equal(72, file.UpdateCheck.IntervalHours);
            Assert.Contains("die", file.Events.Monitored);
        }

        [Fact]
        public void SaveThenLoad_RoundTripsPeers()
        {
            JsonConfigStore store = new JsonConfigStore(_path);
            ClusterFile file = new ClusterFile();
            file.Peers.Add(new PeerEntry { NodeId = "rpi5", Host = "192.168.1.10", Port = 9100, Priority = 100 });

            store.Save(file);
            ClusterFile reloaded = store.Load();

            Assert.Single(reloaded.Peers);
            Assert.Equal("rpi5", reloaded.Peers[0].NodeId);
            Assert.Equal("192.168.1.10", reloaded.Peers[0].Host);
            Assert.Equal(9100, reloaded.Peers[0].Port);
            Assert.Equal(100, reloaded.Peers[0].Priority);
        }

        [Fact]
        public void SaveThenLoad_RoundTripsUpdateCheckAndEvents()
        {
            JsonConfigStore store = new JsonConfigStore(_path);
            ClusterFile file = new ClusterFile();
            file.UpdateCheck.Enabled = false;
            file.UpdateCheck.IntervalHours = 24;
            file.UpdateCheck.Ignored.Add("watchtower");
            file.UpdateCheck.Ignored.Add("portainer");
            file.Events.Enabled = false;
            file.Events.Monitored.Clear();
            file.Events.Monitored.Add("start");
            file.Events.Monitored.Add("die");
            file.Events.Ignored.Add("noisy");

            store.Save(file);
            ClusterFile reloaded = store.Load();

            Assert.False(reloaded.UpdateCheck.Enabled);
            Assert.Equal(24, reloaded.UpdateCheck.IntervalHours);
            Assert.Contains("watchtower", reloaded.UpdateCheck.Ignored);
            Assert.Contains("portainer", reloaded.UpdateCheck.Ignored);
            Assert.False(reloaded.Events.Enabled);
            Assert.Contains("start", reloaded.Events.Monitored);
            Assert.Contains("die", reloaded.Events.Monitored);
            Assert.DoesNotContain("stop", reloaded.Events.Monitored);
            Assert.DoesNotContain("create", reloaded.Events.Monitored);
            Assert.Contains("noisy", reloaded.Events.Ignored);
        }
    }
}
