namespace DockerBosun.Telegram.Models
{
    /// <summary>A decoded inline-button payload: either a bare command or a node-scoped action.</summary>
    public sealed record CallbackTarget
    {
        public required string Action { get; init; }
        public string? NodeId { get; init; }
        public string? ContainerId { get; init; }

        public bool IsCommand
        {
            get { return NodeId is null; }
        }
    }
}
