using System.Threading;
using System.Threading.Tasks;

namespace DockerBosun.Core.Abstractions
{
    /// <summary>Returns the image digest from some source (local engine or remote registry).</summary>
    public interface IImageDigestSource
    {
        Task<string?> GetDigestAsync(string image, CancellationToken ct);
    }
}
