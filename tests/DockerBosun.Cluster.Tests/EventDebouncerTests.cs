using System;
using DockerBosun.Cluster;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class EventDebouncerTests
    {
        private static readonly TimeSpan Window = TimeSpan.FromSeconds(30);

        [Fact]
        public void Allow_FirstCall_True()
        {
            EventDebouncer debouncer = new EventDebouncer();
            DateTimeOffset now = new DateTimeOffset(2026, 6, 28, 12, 0, 0, TimeSpan.Zero);

            Assert.True(debouncer.Allow("web|die", now, Window));
        }

        [Fact]
        public void Allow_ImmediateSecond_False()
        {
            EventDebouncer debouncer = new EventDebouncer();
            DateTimeOffset now = new DateTimeOffset(2026, 6, 28, 12, 0, 0, TimeSpan.Zero);
            debouncer.Allow("web|die", now, Window);

            Assert.False(debouncer.Allow("web|die", now.AddSeconds(5), Window));
        }

        [Fact]
        public void Allow_AfterWindow_True()
        {
            EventDebouncer debouncer = new EventDebouncer();
            DateTimeOffset now = new DateTimeOffset(2026, 6, 28, 12, 0, 0, TimeSpan.Zero);
            debouncer.Allow("web|die", now, Window);

            Assert.True(debouncer.Allow("web|die", now.AddSeconds(31), Window));
        }

        [Fact]
        public void Allow_DifferentKey_Independent()
        {
            EventDebouncer debouncer = new EventDebouncer();
            DateTimeOffset now = new DateTimeOffset(2026, 6, 28, 12, 0, 0, TimeSpan.Zero);
            debouncer.Allow("web|die", now, Window);

            Assert.True(debouncer.Allow("db|die", now.AddSeconds(1), Window));
        }
    }
}
