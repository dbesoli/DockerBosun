using DockerBosun.Cluster;
using DockerBosun.Cluster.Tests.Fakes;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class ReceiverGateTests
    {
        [Fact]
        public void Reconcile_BecomesLeader_StartsAndReturnsStarted()
        {
            FakeTelegramReceiver receiver = new FakeTelegramReceiver();

            ReceiverTransition transition = ReceiverGate.Reconcile(true, receiver);

            Assert.Equal(ReceiverTransition.Started, transition);
            Assert.True(receiver.IsRunning);
            Assert.Equal(1, receiver.StartCount);
        }

        [Fact]
        public void Reconcile_LosesLeadership_StopsAndReturnsStopped()
        {
            FakeTelegramReceiver receiver = new FakeTelegramReceiver();
            receiver.Start();

            ReceiverTransition transition = ReceiverGate.Reconcile(false, receiver);

            Assert.Equal(ReceiverTransition.Stopped, transition);
            Assert.False(receiver.IsRunning);
            Assert.Equal(1, receiver.StopCount);
        }

        [Fact]
        public void Reconcile_StaysLeader_NoChange()
        {
            FakeTelegramReceiver receiver = new FakeTelegramReceiver();
            receiver.Start();

            ReceiverTransition transition = ReceiverGate.Reconcile(true, receiver);

            Assert.Equal(ReceiverTransition.None, transition);
            Assert.True(receiver.IsRunning);
            Assert.Equal(1, receiver.StartCount);
        }

        [Fact]
        public void Reconcile_StaysFollower_NoChange()
        {
            FakeTelegramReceiver receiver = new FakeTelegramReceiver();

            ReceiverTransition transition = ReceiverGate.Reconcile(false, receiver);

            Assert.Equal(ReceiverTransition.None, transition);
            Assert.False(receiver.IsRunning);
            Assert.Equal(0, receiver.StopCount);
        }
    }
}
