using System.Collections.Generic;
using Fusion;
using SomniumSpace.Network.Bridge;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>One building place on the platform's edge, facing outwards: its island's category and pieces, shared with every player.</summary>
    public class Bench : MonoBehaviour
    {
        [SerializeField] private BenchRing _ring;
        [SerializeField] private NetworkBridgeEvents _network;
        [SerializeField] private BuildZone _zone;
        [SerializeField] private FullSizeIsland _fullSize;
        [SerializeField] private PieceShelf _shelf;
        [SerializeField] private CategoryPanel _categories;
        [SerializeField] private ControlPanel _controlPanel;
        [SerializeField] private CoreChoice _cores;
        [SerializeField] private PieceGizmo _gizmo;
        [SerializeField] private SocketMarker _socketMarker;
        [Tooltip("The network prefab every piece is spawned from; registered on Scene Networking.")]
        [SerializeField] private NetworkObject _piecePrefab;
        [SerializeField] private LayerMask _pieceLayers = 1;
        [Tooltip("A new rock's longest side on the table, in metres; sockets come at true scale.")]
        [SerializeField] private float _spawnSize = 0.16f;
        [Tooltip("The glowing line a socket is grabbed by in Freeform.")]
        [SerializeField] private GameObject _grabLine;

        private readonly List<BenchPiece> _pieces = new List<BenchPiece>();
        private int _localOrder;
        private int _sequence;
        private readonly List<BenchPiece> _sockets = new List<BenchPiece>();
        private int _shownCategory;
        private int _shownPage;
        private readonly Dictionary<short, float> _spawnScales = new Dictionary<short, float>();

        /// <summary>The category of the island on this bench; none until a core is placed on the table.</summary>
        public IslandCategory? Category { get; private set; }

        public BuildZone Zone => _zone;

        /// <summary>The island's category was set or cleared, and the model and full-size island moved with it.</summary>
        public event System.Action CategoryChanged;

        public FullSizeIsland FullSize => _fullSize;

        public GameObject GrabLine => _grabLine;

        /// <summary>The saved island the table holds (loaded or saved here), for every player; 0 for none.</summary>
        public ulong HeldIslandId { get; private set; }

        /// <summary>Every piece and socket on the table, as this client has them.</summary>
        public IReadOnlyList<BenchPiece> Pieces => _pieces;

        /// <summary>The sockets in their numbered order.</summary>
        public IReadOnlyList<BenchPiece> Sockets => _sockets;

        /// <summary>How many rock pieces (not sockets) are on the table.</summary>
        public int PieceCount
        {
            get
            {
                int count = 0;
                foreach (BenchPiece piece in _pieces) if (piece.InBox && piece.Index != PieceCatalog.SocketIndex) count++;
                return count;
            }
        }

        /// <summary>Takes this player's selection away.</summary>
        public void Deselect() => _gizmo.Deselect();

        /// <summary>A copy of a piece, same rotation and scale, just to its side, selected.</summary>
        public void Clone(BenchPiece source)
        {
            Bounds bounds = new Bounds(source.transform.position, Vector3.zero);
            foreach (Renderer renderer in source.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
            Vector3 side = _zone.Model.right * (bounds.size.x + 0.01f);
            BenchPiece copy = CreatePiece(source.Index, source.transform.position + side, source.transform.rotation, source.transform.localScale);
            Logger.Info($"Clone() '{name}' — piece {source.Index} {(copy != null ? "cloned" : "not cloned")}");
            if (copy != null) Select(copy);
        }

        /// <summary>Whether this player may use the bench's controls; off for a player banned from creating.</summary>
        public bool ControlsAllowed { get; private set; } = true;

        /// <summary>Turns this bench's controls on or off for this player: shelf items, panels and pieces.</summary>
        public void SetControls(bool allowed)
        {
            ControlsAllowed = allowed;
            if (!allowed) _gizmo.Deselect();
            _shelf.SetVisible(allowed);
            _categories.gameObject.SetActive(allowed);
            _controlPanel.gameObject.SetActive(allowed);
            _cores.SetVisible(allowed && Category == null);
            foreach (BenchPiece piece in _pieces) piece.SetEditable(allowed);
            Logger.Info($"SetControls() '{name}' — allowed {allowed}, {_pieces.Count} pieces");
        }

        /// <summary>This bench's place on the platform, as pieces name it.</summary>
        public int Number => transform.GetSiblingIndex();

        /// <summary>The world's one piece catalog, on the platform's Benches object.</summary>
        public PieceCatalog Catalog => _ring.Catalog;

        /// <summary>1 m above the highest piece in this bench's box, found by sweeping the box's footprint down from its top; false when the box holds no piece.</summary>
        public bool TryGetLaunchPoint(out Vector3 point)
        {
            point = default;
            if (Category is not IslandCategory category) return false;
            Vector3 size = IslandBoxes.Size(category);
            Vector3 start = _ring.SpotCentre(transform, category) + Vector3.up * (size.y * 0.5f + 1f);
            Vector3 halfFootprint = new Vector3(size.x * 0.5f, 0.01f, size.z * 0.5f);
            Quaternion facing = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (!Physics.BoxCast(start, halfFootprint, Vector3.down, out RaycastHit hit, facing, size.y + 1f, _pieceLayers, QueryTriggerInteraction.Ignore)) return false;
            point = hit.point + Vector3.up;
            return true;
        }

        /// <summary>Starts this bench's island with a core, for every player; ignored while the table already has one.</summary>
        public void PlaceCore(IslandCategory category)
        {
            if (Category != null) return;
            Broadcast(BenchPacket.CorePlaced(category));
        }

        /// <summary>Takes the core and every piece off the table, for every player.</summary>
        public void ClearTable() => Broadcast(BenchPacket.TableCleared());

        /// <summary>Fills the shelf with a page of a category, for every player.</summary>
        public void ShowCategory(int category, int page) => Broadcast(BenchPacket.CategoryShown(category, page));

        /// <summary>Puts the handles on a piece for this player, taking control of it.</summary>
        public void Select(BenchPiece piece)
        {
            if (!ControlsAllowed)
            {
                Logger.Info($"Select() '{name}' — piece {piece.Index} ignored: controls off");
                return;
            }
            piece.TakeControl();
            _gizmo.Select(piece);
            Logger.Log($"Select() '{name}' — piece {piece.Index} #{piece.NetworkId}");
        }

        /// <summary>A new piece at a pose at the model's scale, spawned for every player and owned by this one; null while the table has no core.</summary>
        public BenchPiece CreatePiece(short index, Vector3 position, Quaternion rotation, Vector3? size = null)
        {
            if (Category == null)
            {
                Logger.Warn($"CreatePiece() '{name}' — piece {index} not made: no core on the table");
                return null;
            }
            Vector3 scale = size ?? Vector3.one * SpawnScale(index);
            if (!SceneNetworking.IsConnected)
            {
                NetworkObject local = Instantiate(_piecePrefab, position, rotation);
                local.transform.localScale = scale;
                BenchPiece offline = local.GetComponent<BenchPiece>();
                offline.BuildLocal(this, index, ++_localOrder);
                Logger.Info($"CreatePiece() '{name}' — piece {index} made offline, order {_localOrder}");
                return offline;
            }

            NetworkRunner runner = SceneNetworking.NetworkRunnerRef;
            if (!runner.IsRunning || !runner.LocalPlayer.IsRealPlayer)
            {
                Logger.Warn($"CreatePiece() '{name}' — piece {index} not made: runner running {runner.IsRunning}, real player {runner.LocalPlayer.IsRealPlayer}");
                return null;
            }
            if (!SceneNetworking.Instance.NetworkPrefabs.TryGetValue(_piecePrefab, out NetworkPrefabId prefabId))
            {
                Logger.Error($"CreatePiece() '{name}' — '{_piecePrefab.name}' is not registered on SceneNetworking");
                return null;
            }

            int order = runner.Tick.Raw;
            int sequence = ++_sequence;
            NetworkObject spawned;
            try
            {
                spawned = runner.Spawn(prefabId, position, rotation, null, (_, created) =>
                {
                    created.transform.localScale = scale;
                    BenchPiece.Describe(created, Number, index, order, sequence);
                }, NetworkSpawnFlags.SharedModeStateAuthLocalPlayer);
            }
            catch (System.Exception e)
            {
                Logger.Error($"CreatePiece() '{name}' — Fusion threw spawning piece {index}: {e.Message}");
                return null;
            }
            if (spawned == null)
            {
                Logger.Warn($"CreatePiece() '{name}' — piece {index}: Fusion spawned nothing");
                return null;
            }
            spawned.GetComponent<NetworkTransform>().Teleport(position, rotation);
            BenchPiece piece = spawned.GetComponent<BenchPiece>();
            piece.EnsureBuilt();
            Logger.Info($"CreatePiece() '{name}' — piece {index} spawned #{spawned.Id}, order {order}, sequence {sequence}");
            return piece;
        }

        /// <summary>Marks the table as holding a saved island, for every player.</summary>
        public void Hold(ulong islandId) => Broadcast(BenchPacket.IslandHeld(islandId));

        /// <summary>Clears the table and rebuilds a saved island on it, owned by this player; the table then holds it.</summary>
        public void LoadIsland(ulong islandId, IslandCategory category, string definition)
        {
            Broadcast(BenchPacket.TableCleared());
            Broadcast(BenchPacket.CorePlaced(category));
            _zone.Show(category);
            Transform model = _zone.Model;
            float modelScale = _zone.ModelScale;
            int skipped = 0;
            foreach (IslandDefinition.Entry entry in IslandDefinition.Read(definition))
            {
                short index = PieceCatalog.SocketIndex;
                if (!entry.IsSocket && !Catalog.TryIndexOf(entry.Id, out index))
                {
                    skipped++;
                    continue;
                }
                CreatePiece(index, model.TransformPoint(entry.Position), model.rotation * Quaternion.Euler(entry.Rotation), entry.Scale * modelScale);
            }
            Hold(islandId);
            Logger.Info($"LoadIsland() '{name}' — island #{islandId}, {category}{(skipped > 0 ? $", {skipped} pieces this world does not ship left out" : "")}");
        }

        /// <summary>A new piece in the middle of the box, selected for the handles; ignored while the table has no core.</summary>
        public void PlacePiece(short index)
        {
            BenchPiece piece = CreatePiece(index, _zone.Model.position, _zone.Model.rotation);
            if (piece != null) Select(piece);
        }

        /// <summary>Counts a piece that has arrived on this client as part of this bench's island.</summary>
        public void Register(BenchPiece piece)
        {
            _pieces.Add(piece);
            piece.SetEditable(ControlsAllowed);
            if (piece.Index == PieceCatalog.SocketIndex) piece.MarkSocket(Instantiate(_socketMarker), Instantiate(_socketMarker));
            Logger.Log($"Register() '{name}' — piece {piece.Index} #{piece.NetworkId}, {_pieces.Count} on the table");
        }

        /// <summary>A piece went into or out of the box: sockets outside it lose their number.</summary>
        public void BoxChanged(BenchPiece piece)
        {
            if (piece.Index != PieceCatalog.SocketIndex) return;
            if (piece.InBox && !_sockets.Contains(piece)) _sockets.Add(piece);
            else if (!piece.InBox && _sockets.Remove(piece)) piece.SetSocketNumber(0);
            NumberSockets();
        }

        private float SpawnScale(short index)
        {
            if (index == PieceCatalog.SocketIndex) return _zone.ModelScale;
            if (_spawnScales.TryGetValue(index, out float scale)) return scale;
            Bounds bounds = Grabbables.LocalBounds(Catalog.Prefab(index));
            scale = _spawnSize / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            _spawnScales[index] = scale;
            return scale;
        }

        /// <summary>Forgets a piece that has left the island.</summary>
        public void Unregister(BenchPiece piece)
        {
            _pieces.Remove(piece);
            _gizmo.Forget(piece);
            if (_sockets.Remove(piece)) NumberSockets();
            Logger.Log($"Unregister() '{name}' — piece {piece.Index} #{piece.NetworkId}, {_pieces.Count} on the table");
        }

        private void Broadcast(byte[] message)
        {
            bool networked = SceneNetworking.IsConnected && _network.Object != null && _network.Object.IsValid;
            Logger.Log($"Broadcast() '{name}' — {(BenchMessage)message[0]} {(networked ? "to all by RPC" : "handled here only (not networked)")}");
            if (networked) _network.RPC_SendMessageToAll(message);
            else OnMessage(message);
        }

        private void Start() => OnCategoryShown(_shownCategory, _shownPage);

        private void OnEnable()
        {
            _network.OnSpawned += OnSpawned;
            _network.OnMessageToAll += OnMessage;
            _network.OnMessageToPlayer += OnMessage;
            _network.OnMessageToController += OnControllerMessage;
        }

        private void OnDisable()
        {
            _network.OnSpawned -= OnSpawned;
            _network.OnMessageToAll -= OnMessage;
            _network.OnMessageToPlayer -= OnMessage;
            _network.OnMessageToController -= OnControllerMessage;
        }

        private void OnSpawned()
        {
            Logger.Info($"OnSpawned() '{name}' — state authority {_network.HasStateAuthority}{(_network.HasStateAuthority ? "" : ", asking the controller for the table")}");
            if (_network.HasStateAuthority) return;
            _network.RPC_SendMessageToController(BenchPacket.StateRequested(_network.Runner.LocalPlayer.PlayerId));
        }

        private void OnControllerMessage(byte[] message)
        {
            if ((BenchMessage)message[0] != BenchMessage.StateRequested) return;
            PlayerRef player = PlayerRef.FromIndex(BenchPacket.ReadInt(message));
            _network.RPC_SendMessageToPlayer(player, BenchPacket.CategoryShown(_shownCategory, _shownPage));
            if (Category is not IslandCategory category) return;
            _network.RPC_SendMessageToPlayer(player, BenchPacket.CorePlaced(category));
            if (HeldIslandId != 0) _network.RPC_SendMessageToPlayer(player, BenchPacket.IslandHeld(HeldIslandId));
            Logger.Info($"OnControllerMessage() '{name}' — sent the island to player {player.PlayerId}: {category}");
        }

        private void OnMessage(byte[] message)
        {
            switch ((BenchMessage)message[0])
            {
                case BenchMessage.CorePlaced:
                    OnCorePlaced(BenchPacket.ReadCategory(message));
                    break;
                case BenchMessage.TableCleared:
                    OnTableCleared();
                    break;
                case BenchMessage.CategoryShown:
                    OnCategoryShown(message[1], message[2]);
                    break;
                case BenchMessage.IslandHeld:
                    HeldIslandId = BenchPacket.ReadUlong(message);
                    Logger.Info($"OnMessage() '{name}' — holds island #{HeldIslandId}");
                    break;
                default:
                    Logger.Warn($"OnMessage() '{name}' — unknown message {message[0]}, {message.Length} bytes");
                    break;
            }
        }

        private void OnCorePlaced(IslandCategory category)
        {
            if (Category != null)
            {
                Logger.Info($"OnCorePlaced() '{name}' — {category} ignored: the table already has {Category}");
                return;
            }
            Category = category;
            _cores.SetVisible(false);
            _zone.Show(category);
            _fullSize.Place(_ring.SpotCentre(transform, category), Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            foreach (BenchPiece piece in _pieces) piece.Follow();
            CategoryChanged?.Invoke();
            Logger.Info($"OnCorePlaced() '{name}' — {category}");
        }

        private void OnTableCleared()
        {
            _gizmo.Deselect();
            foreach (BenchPiece piece in _pieces.ToArray()) if (piece.ClearsHere) piece.Remove();
            Category = null;
            HeldIslandId = 0;
            _cores.SetVisible(ControlsAllowed);
            _zone.Hide();
            CategoryChanged?.Invoke();
            Logger.Info($"OnTableCleared() '{name}'");
        }

        private void OnCategoryShown(int category, int page)
        {
            int pages = _shelf.PageCount(category);
            _shownCategory = category;
            _shownPage = Mathf.Clamp(page, 0, pages - 1);
            _shelf.Show(category, _shownPage);
            _categories.Select(category, _shownPage, pages);
            Logger.Log($"OnCategoryShown() '{name}' — shelf category {category} page {_shownPage + 1} of {pages}");
        }

        private void NumberSockets()
        {
            _sockets.Sort((a, c) => a.Order != c.Order ? a.Order.CompareTo(c.Order) : a.Sequence != c.Sequence ? a.Sequence.CompareTo(c.Sequence) : a.NetworkId.CompareTo(c.NetworkId));
            for (int i = 0; i < _sockets.Count; i++) _sockets[i].SetSocketNumber(i + 1);
        }

        private void OnValidate()
        {
            if (_ring == null) _ring = GetComponentInParent<BenchRing>();
            if (_network == null) _network = GetComponent<NetworkBridgeEvents>();
        }
    }
}
