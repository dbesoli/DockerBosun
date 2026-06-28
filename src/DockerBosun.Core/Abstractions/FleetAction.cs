namespace DockerBosun.Core.Abstractions
{
    /// <summary>A container lifecycle action that can be dispatched to a node.</summary>
    public enum FleetAction
    {
        Start,
        Stop,
        Restart
    }
}
