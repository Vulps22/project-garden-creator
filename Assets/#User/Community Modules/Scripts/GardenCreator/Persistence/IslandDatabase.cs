using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Newtonsoft.Json.Linq;
using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;

namespace Vulps22.Test.GardenCreator.Persistence
{
    /// <summary>An uploaded island, as View My Islands lists it.</summary>
    public readonly struct IslandRow
    {
        public readonly ulong Id;
        public readonly string Category;
        public readonly DateTime CreatedAt;
        public readonly int PieceCount;
        public readonly bool Published;
        public readonly string Definition;

        public IslandRow(ulong id, string category, DateTime createdAt, int pieceCount, bool published, string definition)
        {
            Id = id;
            Category = category;
            CreatedAt = createdAt;
            PieceCount = pieceCount;
            Published = published;
            Definition = definition;
        }
    }

    /// <summary>
    /// The world's one door to Grow a Garden's database (its persistence.md → Islands): joining as the Somnium player,
    /// whether they may create, their uploaded islands, publishing and deleting. Nothing outside this folder names
    /// SpaceTimeDbClient.
    /// </summary>
    public static class IslandDatabase
    {
        private const string CreatorStatus = "my_creator_status";
        private const string Islands = "island";
        private const int IslandIdColumn = 0;
        private const int CategoryColumn = 2;
        private const int DefinitionColumn = 3;
        private const int DeletedColumn = 4;
        private const int CreatedColumn = 5;
        private const int UploaderColumn = 8;
        private const int PublishedColumn = 9;

        private static readonly string[] Queries = { $"SELECT * FROM {CreatorStatus}", $"SELECT * FROM {Islands}" };

        private static SpaceTimeDbClient _client;
        private static string _joinedAs;

        /// <summary>Whether this player may build and publish; true until the database says otherwise.</summary>
        public static bool CanCreate { get; private set; } = true;

        /// <summary>Raised when CanCreate changes.</summary>
        public static event Action CanCreateChanged;

        /// <summary>Raised when any island row arrives, changes or goes.</summary>
        public static event Action IslandsChanged;

        public static bool IsConnected => _client != null && _client.IsReady;

        private static ISomniumPlayer LocalPlayer => SomniumBridge.PlayersContainer?.LocalPlayer;

        /// <summary>This player's live islands, drafts and published, newest first.</summary>
        public static List<IslandRow> MyIslands()
        {
            List<IslandRow> mine = new List<IslandRow>();
            string me = LocalPlayer?.Properties.Id;
            if (_client == null || me == null) return mine;
            foreach (JArray row in _client.Rows(Islands))
            {
                if (row.Count <= UploaderColumn || (string)row[UploaderColumn] != me || (long)row[DeletedColumn] != 0) continue;
                bool published = row.Count > PublishedColumn && (long)row[PublishedColumn] > 0;
                string definition = (string)row[DefinitionColumn];
                mine.Add(new IslandRow((ulong)row[IslandIdColumn], (string)row[CategoryColumn], Timestamp(row[CreatedColumn]), PieceCount(definition), published, definition));
            }
            return mine.OrderByDescending(island => island.Id).ToList();
        }

        /// <summary>The id of this player's newest live island with exactly this definition, or 0: how a save finds the row it made.</summary>
        public static ulong FindSaved(string definition)
        {
            foreach (IslandRow island in MyIslands()) if (island.Definition == definition) return island.Id;
            return 0;
        }

        /// <summary>Saves a draft: new for id 0, over this player's draft, or a new draft from their published island. done: stored, and the database's reason if not.</summary>
        public static void Save(ulong islandId, string category, string definition, Action<bool, string> done)
        {
            if (_client == null) { done?.Invoke(false, "not connected"); return; }
            _client.Call("save_island", done, islandId, category, definition);
        }

        /// <summary>Saves as Save does for a held island, then publishes the result. done: published, and the database's reason if not.</summary>
        public static void PublishDraft(ulong islandId, string category, string definition, Action<bool, string> done)
        {
            if (_client == null) { done?.Invoke(false, "not connected"); return; }
            _client.Call("publish_draft", done, islandId, category, definition);
        }

        /// <summary>Deletes one of this player's islands. done: whether it was deleted, and the database's reason if not.</summary>
        public static void Delete(ulong islandId, Action<bool, string> done)
        {
            if (_client == null) { done?.Invoke(false, "not connected"); return; }
            _client.Call("delete_island", done, islandId);
        }

        internal static void Attach(SpaceTimeDbClient client)
        {
            if (_client == client) return;
            if (_client != null) Detach(_client);
            _client = client;
            client.Subscribe(Queries);
            client.Ready += OnReady;
            client.Lost += OnLost;
            client.TableChanged += OnTableChanged;
            SceneNetworking.OnLocalPlayerJoined -= Join;
            SceneNetworking.OnLocalPlayerJoined += Join;
            if (SomniumBridge.PlayersContainer != null)
            {
                SomniumBridge.PlayersContainer.OnLocalPlayerAdded -= OnLocalPlayerAdded;
                SomniumBridge.PlayersContainer.OnLocalPlayerAdded += OnLocalPlayerAdded;
            }
        }

        internal static void Detach(SpaceTimeDbClient client)
        {
            if (_client != client) return;
            client.Ready -= OnReady;
            client.Lost -= OnLost;
            client.TableChanged -= OnTableChanged;
            SceneNetworking.OnLocalPlayerJoined -= Join;
            if (SomniumBridge.PlayersContainer != null) SomniumBridge.PlayersContainer.OnLocalPlayerAdded -= OnLocalPlayerAdded;
            _client = null;
            _joinedAs = null;
        }

        private static void OnReady()
        {
            _joinedAs = null;
            Join();
            ReadCreatorStatus();
            IslandsChanged?.Invoke();
        }

        private static void OnLost() => _joinedAs = null;

        private static void OnLocalPlayerAdded(ISomniumPlayer player) => Join();

        /// <summary>Tells the database which Somnium player this connection is and which room it is in; again when the room becomes known.</summary>
        private static void Join()
        {
            ISomniumPlayer player = LocalPlayer;
            if (!IsConnected || player == null) return;
            SessionInfo session = SceneNetworking.NetworkRunnerRef == null ? null : SceneNetworking.NetworkRunnerRef.SessionInfo;
            string room = session != null && session.IsValid ? session.Name : string.Empty;
            string joinedAs = player.Properties.Id + "|" + room;
            if (_joinedAs == joinedAs) return;
            if (_client.Call("join", player.Properties.Id, player.Properties.NickName, room) == 0) return;
            _joinedAs = joinedAs;
            Logger.Info($"Join() 'IslandDatabase' — joining as '{player.Properties.NickName}' ({player.Properties.Id}), room '{room}'");
        }

        private static void OnTableChanged(string table)
        {
            if (table == CreatorStatus) ReadCreatorStatus();
            else if (table == Islands) IslandsChanged?.Invoke();
        }

        private static void ReadCreatorStatus()
        {
            JArray row = _client.Rows(CreatorStatus).FirstOrDefault();
            JToken flag = row?.FirstOrDefault(column => column.Type == JTokenType.Boolean);
            bool canCreate = flag == null || (bool)flag;
            if (canCreate == CanCreate) return;
            CanCreate = canCreate;
            Logger.Info($"ReadCreatorStatus() 'IslandDatabase' — may create: {canCreate}");
            CanCreateChanged?.Invoke();
        }

        private static DateTime Timestamp(JToken column)
        {
            JToken micros = column;
            while (micros is JObject || micros is JArray) micros = micros is JObject wrapped ? wrapped.Properties().First().Value : micros.First;
            return DateTimeOffset.FromUnixTimeMilliseconds((long)micros / 1000).UtcDateTime;
        }

        private static int PieceCount(string definition)
        {
            try { return (JObject.Parse(definition)["pieces"] as JArray)?.Count ?? 0; }
            catch (Newtonsoft.Json.JsonException) { return 0; }
        }
    }
}
