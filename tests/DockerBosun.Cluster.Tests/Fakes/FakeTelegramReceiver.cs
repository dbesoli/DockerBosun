using DockerBosun.Cluster;

namespace DockerBosun.Cluster.Tests.Fakes
{
    public sealed class FakeTelegramReceiver : ITelegramReceiver
    {
        public bool IsRunning { get; private set; }
        public int StartCount { get; private set; }
        public int StopCount { get; private set; }

        public void Start()
        {
            IsRunning = true;
            StartCount = StartCount + 1;
        }

        public void Stop()
        {
            IsRunning = false;
            StopCount = StopCount + 1;
        }
    }
}
