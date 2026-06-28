namespace DockerBosun.Cluster
{
    /// <summary>Starts/stops the Telegram update receiver. Implemented by the Host.</summary>
    public interface ITelegramReceiver
    {
        bool IsRunning { get; }

        void Start();

        void Stop();
    }
}
