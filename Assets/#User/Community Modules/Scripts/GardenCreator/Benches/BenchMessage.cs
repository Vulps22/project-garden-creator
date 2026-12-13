using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A bench's network messages, by their first byte. Values are appended, never reused.</summary>
    public enum BenchMessage : byte
    {
        CorePlaced = 0,
        TableCleared = 1,
        StateRequested = 4,
        CategoryShown = 5,
        IslandHeld = 6,
    }

    /// <summary>Writes and reads a bench's messages as byte arrays.</summary>
    public static class BenchPacket
    {
        public static byte[] CorePlaced(IslandCategory category) => new[] { (byte)BenchMessage.CorePlaced, (byte)category };

        public static byte[] TableCleared() => new[] { (byte)BenchMessage.TableCleared };

        public static byte[] CategoryShown(int category, int page) => new[] { (byte)BenchMessage.CategoryShown, (byte)category, (byte)page };

        public static byte[] StateRequested(int playerId)
        {
            byte[] b = new byte[5];
            b[0] = (byte)BenchMessage.StateRequested;
            for (int i = 0; i < 4; i++) b[1 + i] = (byte)(playerId >> (8 * i));
            return b;
        }

        /// <summary>The saved island the table now holds; 0 for none.</summary>
        public static byte[] IslandHeld(ulong islandId)
        {
            byte[] b = new byte[9];
            b[0] = (byte)BenchMessage.IslandHeld;
            for (int i = 0; i < 8; i++) b[1 + i] = (byte)(islandId >> (8 * i));
            return b;
        }

        public static IslandCategory ReadCategory(byte[] b) => (IslandCategory)b[1];

        public static int ReadInt(byte[] b) => b[1] | (b[2] << 8) | (b[3] << 16) | (b[4] << 24);

        public static ulong ReadUlong(byte[] b)
        {
            ulong v = 0;
            for (int i = 0; i < 8; i++) v |= (ulong)b[1 + i] << (8 * i);
            return v;
        }
    }
}
