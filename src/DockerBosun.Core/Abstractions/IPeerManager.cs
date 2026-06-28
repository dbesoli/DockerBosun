using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Configuration;

namespace DockerBosun.Core.Abstractions
{
    /// <summary>Manages the live peer list: add (with discovery), remove, and read.</summary>
    public interface IPeerManager
    {
        Task<string> AddPeerAsync(string host, int port, CancellationToken ct);

        Task RemovePeerAsync(string nodeId, CancellationToken ct);

        IReadOnlyList<PeerEntry> Peers();
    }
}
