using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;

namespace DockerBosun.Telegram.Tests.Fakes
{
    public sealed class FakePeerManager : IPeerManager
    {
        public List<PeerEntry> PeerList { get; set; } = new List<PeerEntry>();
        public List<(string Host, int Port)> Added { get; } = new List<(string, int)>();
        public List<string> Removed { get; } = new List<string>();
        public string AddResultNodeId { get; set; } = "newnode";
        public System.Exception? AddException { get; set; }
        public System.Exception? RemoveException { get; set; }

        public Task<string> AddPeerAsync(string host, int port, CancellationToken ct)
        {
            if (AddException is not null)
            {
                throw AddException;
            }
            Added.Add((host, port));
            return Task.FromResult(AddResultNodeId);
        }

        public Task RemovePeerAsync(string nodeId, CancellationToken ct)
        {
            if (RemoveException is not null)
            {
                throw RemoveException;
            }
            Removed.Add(nodeId);
            return Task.CompletedTask;
        }

        public IReadOnlyList<PeerEntry> Peers()
        {
            return PeerList;
        }
    }
}
