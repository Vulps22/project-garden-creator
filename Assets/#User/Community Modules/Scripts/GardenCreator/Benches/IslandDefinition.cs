using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A bench's island as Grow a Garden's definition JSON: pieces by id with position, Euler rotation and scale, and sockets in their numbered order, all from the island's centre.</summary>
    public static class IslandDefinition
    {
        /// <summary>One piece or socket of a definition, in the island's own space.</summary>
        public struct Entry
        {
            public bool IsSocket;
            public string Id;
            public Vector3 Position;
            public Vector3 Rotation;
            public Vector3 Scale;
        }

        /// <summary>Every piece, then every socket in its order; empty for a definition that does not parse.</summary>
        public static List<Entry> Read(string definition)
        {
            List<Entry> entries = new List<Entry>();
            JObject root;
            try { root = JObject.Parse(definition); }
            catch (JsonException) { return entries; }
            if (root["pieces"] is JArray pieces)
                foreach (JToken piece in pieces)
                    entries.Add(new Entry { Id = (string)piece["id"], Position = Vector(piece["p"]), Rotation = Vector(piece["r"]), Scale = piece["s"] is JArray ? Vector(piece["s"]) : Vector3.one });
            if (root["sockets"] is JArray sockets)
                foreach (JToken socket in sockets)
                    entries.Add(new Entry { IsSocket = true, Position = Vector(socket["p"]), Rotation = Vector(socket["r"]), Scale = Vector3.one });
            return entries;
        }

        private static Vector3 Vector(JToken token) => token is JArray a && a.Count == 3 ? new Vector3((float)a[0], (float)a[1], (float)a[2]) : Vector3.zero;

        /// <summary>The category as the island table stores it.</summary>
        public static string CategoryName(IslandCategory category) => category.ToString().ToLowerInvariant();

        public static string Write(PieceCatalog catalog, IEnumerable<BenchPiece> pieces, IEnumerable<BenchPiece> sockets)
        {
            JArray pieceArray = new JArray();
            foreach (BenchPiece piece in pieces)
            {
                if (piece.Index == PieceCatalog.SocketIndex || !piece.InBox) continue;
                PieceState state = piece.State;
                pieceArray.Add(new JObject
                {
                    ["id"] = catalog.Prefab(piece.Index).name,
                    ["p"] = Vector(state.Position),
                    ["r"] = Vector(state.Rotation.eulerAngles),
                    ["s"] = Vector(state.Scale),
                });
            }

            JArray socketArray = new JArray();
            foreach (BenchPiece socket in sockets)
            {
                PieceState state = socket.State;
                socketArray.Add(new JObject { ["p"] = Vector(state.Position), ["r"] = Vector(state.Rotation.eulerAngles) });
            }

            return new JObject { ["pieces"] = pieceArray, ["sockets"] = socketArray }.ToString(Formatting.None);
        }

        private static JArray Vector(Vector3 v) => new JArray(Round(v.x), Round(v.y), Round(v.z));

        private static double Round(float value) => double.Parse(value.ToString("0.###", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }
}
