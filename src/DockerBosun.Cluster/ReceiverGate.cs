namespace DockerBosun.Cluster
{
    /// <summary>The outcome of reconciling the receiver against leadership.</summary>
    public enum ReceiverTransition
    {
        None,
        Started,
        Stopped
    }

    /// <summary>Pure decision: start the receiver when this node is leader, stop it otherwise.</summary>
    public static class ReceiverGate
    {
        public static ReceiverTransition Reconcile(bool isLeader, ITelegramReceiver receiver)
        {
            if (isLeader && !receiver.IsRunning)
            {
                receiver.Start();
                return ReceiverTransition.Started;
            }

            if (!isLeader && receiver.IsRunning)
            {
                receiver.Stop();
                return ReceiverTransition.Stopped;
            }

            return ReceiverTransition.None;
        }
    }
}
