using NUnit.Framework;

namespace EscapeThe90s.WorldGen.Tests
{
    public sealed class LevelStateMementoTests
    {
        [Test]
        public void CheckpointRoundTripPreservesBacktrackedPositionAndProgress()
        {
            var before = new LevelStateMemento(long.MinValue + 11, -16.6f, 35.25f, 215f, 3.75f, -12, true);
            Assert.That(LevelStateMemento.TryDecode(before.Encode(), out var after), Is.True);
            Assert.That(after.Seed, Is.EqualTo(before.Seed));
            Assert.That(after.X, Is.EqualTo(before.X));
            Assert.That(after.Y, Is.EqualTo(before.Y));
            Assert.That(after.Chunk, Is.EqualTo(new WorldChunkCoord(-2, 2)));
            Assert.That(after.Distance, Is.EqualTo(before.Distance));
            Assert.That(after.Difficulty, Is.EqualTo(before.Difficulty));
            Assert.That(after.SafeColumn, Is.EqualTo(-12));
            Assert.That(after.GateOpen, Is.True);
        }

        [TestCase("")]
        [TestCase("not-a-checkpoint")]
        public void InvalidSlotDoesNotRestore(string data)
        {
            Assert.That(LevelStateMemento.TryDecode(data, out var restored), Is.False);
            Assert.That(restored, Is.Null);
        }
    }
}
