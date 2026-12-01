using System;
using System.IO;

namespace EscapeThe90s.WorldGen
{
    /// <summary>Immutable checkpoint for a coordinate-world run.</summary>
    public sealed class LevelStateMemento
    {
        private const byte Version = 1;
        private const int EncodedBytes = 38;

        public long Seed { get; }
        public float X { get; }
        public float Y { get; }
        public float Distance { get; }
        public float Difficulty { get; }
        public int SafeColumn { get; }
        public bool GateOpen { get; }
        public WorldChunkCoord Chunk => WorldChunkCoord.AtCell(
            (int)Math.Floor(X + 0.5f), (int)Math.Floor(Y + 0.5f));

        public LevelStateMemento(long seed, float x, float y, float distance, float difficulty,
            int safeColumn, bool gateOpen)
        {
            Seed = seed;
            X = x;
            Y = y;
            Distance = distance;
            Difficulty = difficulty;
            SafeColumn = safeColumn;
            GateOpen = gateOpen;
        }

        public string Encode()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(Version);
            writer.Write(Seed);
            writer.Write(X);
            writer.Write(Y);
            writer.Write(Distance);
            writer.Write(Difficulty);
            writer.Write(SafeColumn);
            writer.Write(GateOpen);
            writer.Write(Chunk.X);
            writer.Write(Chunk.Y);
            return Convert.ToBase64String(stream.ToArray());
        }

        public static bool TryDecode(string data, out LevelStateMemento state)
        {
            state = null;
            if (string.IsNullOrEmpty(data) || data.Length != ((EncodedBytes + 2) / 3) * 4) return false;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(data); }
            catch (FormatException) { return false; }
            if (bytes.Length != EncodedBytes) return false;
            using var reader = new BinaryReader(new MemoryStream(bytes));
            if (reader.ReadByte() != Version) return false;
            long seed = reader.ReadInt64();
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            float distance = reader.ReadSingle();
            float difficulty = reader.ReadSingle();
            int safeColumn = reader.ReadInt32();
            byte gate = reader.ReadByte();
            var chunk = new WorldChunkCoord(reader.ReadInt32(), reader.ReadInt32());
            if (!(x > int.MinValue && x < int.MaxValue && y > int.MinValue && y < int.MaxValue) ||
                !(distance >= 0f && distance <= float.MaxValue) ||
                !(difficulty >= 0f && difficulty <= DifficultyProgression.DefaultMaxDifficulty) || gate > 1)
                return false;
            var decoded = new LevelStateMemento(seed, x, y, distance, difficulty, safeColumn, gate == 1);
            if (chunk != decoded.Chunk) return false;
            state = decoded;
            return true;
        }
    }
}
