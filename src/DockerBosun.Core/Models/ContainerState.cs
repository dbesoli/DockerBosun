namespace DockerBosun.Core.Models
{
    /// <summary>High-level lifecycle state of a container.</summary>
    public enum ContainerState
    {
        Running,
        Exited,
        Created,
        Restarting,
        Paused,
        Dead,
        Unknown
    }
}
