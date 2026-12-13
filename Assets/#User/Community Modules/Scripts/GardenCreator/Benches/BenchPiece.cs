using System;
using Fusion;
using SomniumSpace.Network.Bridge;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A piece's pose in its island's own space: metres from the island's centre, as the definition stores it.</summary>
    public struct PieceState
    {
        public short Index;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    /// <summary>
    /// A piece on a bench's table, a network prefab (Grow a Garden's runtime spawn): Fusion syncs its pose, NetworkGrabbable
    /// hands authority to whoever grabs it. Its synced ints say which bench, which piece and its spawn order; every client
    /// builds its look from them and keeps its own full-size copy following it.
    /// </summary>
    public class BenchPiece : MonoBehaviour
    {
        private const int BenchSlot = 0;
        private const int IndexSlot = 1;
        private const int OrderSlot = 2;
        private const int SequenceSlot = 3;
        private const int PhysicalObjectLayer = 7;
        private const float GrabLineLength = 0.12f;
        private const float GrabLineWidth = 0.006f;
        private const float ModelMarkerSize = 0.06f;
        private const float FullSizeMarkerSize = 2f;

        [SerializeField] private NetworkObject _object;
        [SerializeField] private NetworkBridgeData _data;
        [SerializeField] private XRGrabInteractable _grab;
        [SerializeField] private XRGeneralGrabTransformer _transformer;

        private Bench _bench;
        private Transform _fullSize;
        private SocketMarker[] _markers;
        private bool _built;
        private bool _editing;
        private bool _removing;
        private GameObject _grabLine;
        private float _bottom;
        private float _top;
        private Vector3[] _points;
        private OutsideTint _tint;

        public short Index { get; private set; }

        /// <summary>When it was spawned, for the socket order every client agrees on.</summary>
        public int Order { get; private set; }

        /// <summary>Its place among pieces spawned in the same tick by the same player (a loaded island spawns many at once).</summary>
        public int Sequence { get; private set; }

        /// <summary>A tie-breaker for pieces spawned in the same tick.</summary>
        public uint NetworkId => _object != null && _object.IsValid ? _object.Id.Raw : 0;

        public XRGrabInteractable Grab => _grab;

        /// <summary>The click-only box that selects it for the handles.</summary>
        public ClickTarget Click { get; private set; }

        /// <summary>Whenever it moves, turns or scales.</summary>
        public event Action Moved;

        /// <summary>Whenever this player lets go of it or finishes a key or handle edit.</summary>
        public event Action Released;

        /// <summary>Whether it is inside the island's box: only then does it have a full-size copy and count for Publish.</summary>
        public bool InBox { get; private set; }

        /// <summary>Whether any part of its mesh or collider is outside the island's box while some part is inside: it shows red and Publish refuses the island.</summary>
        public bool CrossesBox { get; private set; }

        /// <summary>Its full-size copy in the sky, for measuring the island's rock.</summary>
        public Transform FullSizeCopy => _fullSize;

        /// <summary>Whether this player is holding it or editing it with keys or handles.</summary>
        public bool IsBeingEdited => _editing || _grab.isSelected;

        /// <summary>The underside of its model, in its own space, for Magnetise.</summary>
        public float Bottom => _bottom;

        /// <summary>Where it is now, in the island's space.</summary>
        public PieceState State
        {
            get
            {
                _bench.Zone.ToIsland(transform, out Vector3 position, out Quaternion rotation, out Vector3 scale);
                return new PieceState { Index = Index, Position = position, Rotation = rotation, Scale = scale };
            }
        }

        public Bench Bench => _bench;

        private bool Networked => SceneNetworking.IsConnected && _object.IsValid;

        private bool HasAuthority => !Networked || _object.HasStateAuthority;

        /// <summary>Writes which bench, piece and order a new spawn is, before Fusion sends it.</summary>
        public static void Describe(NetworkObject spawned, int bench, short index, int order, int sequence)
        {
            NetworkBridgeData data = spawned.GetComponent<NetworkBridgeData>();
            data.IntArray.Set(BenchSlot, bench);
            data.IntArray.Set(IndexSlot, index);
            data.IntArray.Set(OrderSlot, order);
            data.IntArray.Set(SequenceSlot, sequence);
        }

        /// <summary>Builds a piece that exists on this client only, when there is no network (the Editor).</summary>
        public void BuildLocal(Bench bench, short index, int order) => Build(bench, index, order, 0);

        /// <summary>Builds its look from its synced ints, once; the spawner calls it straight after spawning.</summary>
        public void EnsureBuilt()
        {
            if (_built || !_object.IsValid) return;
            Build(BenchRing.Current.Bench(_data.IntArray[BenchSlot]), (short)_data.IntArray[IndexSlot], _data.IntArray[OrderSlot], _data.IntArray[SequenceSlot]);
        }

        /// <summary>Whether this player can grab or select it; off for a player banned from creating.</summary>
        public void SetEditable(bool editable)
        {
            _grab.enabled = editable;
            if (Click != null) Click.SetClickable(editable);
        }

        /// <summary>Takes this client's authority over it, so its moves are the ones everyone sees.</summary>
        public void TakeControl()
        {
            if (HasAuthority) return;
            Logger.Log($"TakeControl() '{_bench.name}' — piece {Index} #{NetworkId}: asking for authority from {_object.StateAuthority}");
            _object.RequestStateAuthority();
        }

        /// <summary>Starts an edit by keys or handles.</summary>
        public void BeginEdit()
        {
            _editing = true;
            TakeControl();
        }

        /// <summary>Ends an edit by keys or handles.</summary>
        public void EndEdit()
        {
            _editing = false;
            if (!_grab.isSelected) Released?.Invoke();
        }

        /// <summary>Shows or hides the grab line out of a socket's top (Freeform), whatever the socket's scale.</summary>
        public void ShowGrabLine(bool shown)
        {
            if (_grabLine == null) return;
            _grabLine.SetActive(shown);
            if (!shown) return;
            float unit = 1f / transform.lossyScale.y;
            _grabLine.transform.localPosition = Vector3.up * (_top + GrabLineLength * 0.5f * unit);
            _grabLine.transform.localScale = new Vector3(GrabLineWidth, GrabLineLength, GrabLineWidth) * unit;
        }

        /// <summary>Takes it off the island for every player: despawned by its owner, taking authority first when needed.</summary>
        public void Remove()
        {
            if (!Networked)
            {
                OnDespawned(null, false);
                Destroy(gameObject);
                return;
            }
            _removing = true;
            Logger.Log($"Remove() '{_bench.name}' — piece {Index} #{NetworkId}: {(_object.HasStateAuthority ? "despawning" : "asking for authority first")}");
            if (_object.HasStateAuthority) SceneNetworking.NetworkRunnerRef.Despawn(_object);
            else _object.RequestStateAuthority();
        }

        /// <summary>Whether this client should take it away on Clear Table: its owner, or the master for an unowned piece.</summary>
        public bool ClearsHere => !Networked || _object.HasStateAuthority || (SceneNetworking.IsMasterClient && _object.StateAuthority.IsNone);

        /// <summary>Shows it as a buy point socket: its number and its front, on the model and the full-size copy.</summary>
        public void MarkSocket(SocketMarker onModel, SocketMarker onFullSize)
        {
            onModel.Attach(transform, ModelMarkerSize);
            onFullSize.Attach(_fullSize, FullSizeMarkerSize);
            _markers = new[] { onModel, onFullSize };
        }

        /// <summary>The socket's place in the island's order, from 1; 0 hides the marker (a socket outside the box).</summary>
        public void SetSocketNumber(int number)
        {
            foreach (SocketMarker marker in _markers)
            {
                marker.gameObject.SetActive(number > 0);
                if (number > 0) marker.SetNumber(number);
            }
        }

        /// <summary>Poses the full-size copy from the piece on the table.</summary>
        public void Follow()
        {
            if (!_built) return;
            PieceState state = State;
            _fullSize.SetLocalPositionAndRotation(state.Position, state.Rotation);
            _fullSize.localScale = state.Scale;
            bool inBox = _bench.Category != null && _bench.Zone.Contains(state.Position);
            if (inBox != InBox || !_fullSize.gameObject.activeSelf != !inBox)
            {
                InBox = inBox;
                _fullSize.gameObject.SetActive(inBox);
                _bench.BoxChanged(this);
            }
            bool crosses = _bench.Category != null && Crosses(inBox);
            if (crosses != CrossesBox)
            {
                CrossesBox = crosses;
                _tint.Set(crosses);
            }
            Moved?.Invoke();
        }

        private bool Crosses(bool centreInside)
        {
            Matrix4x4 toIsland = _bench.Zone.ToIslandMatrix(transform);
            bool inside = centreInside;
            bool outside = false;
            foreach (Vector3 point in _points)
            {
                if (_bench.Zone.Contains(toIsland.MultiplyPoint3x4(point))) inside = true;
                else outside = true;
                if (inside && outside) return true;
            }
            return false;
        }

        private void Awake()
        {
            _grab.enabled = false;
            _data.OnSpawned += EnsureBuilt;
            _data.OnDespawned += OnDespawned;
            _data.OnStateAuthorityChanged += OnStateAuthorityChanged;
            _grab.firstSelectEntered.AddListener(OnGrabbed);
            _grab.lastSelectExited.AddListener(OnReleased);
        }

        private void OnDestroy()
        {
            _data.OnSpawned -= EnsureBuilt;
            _data.OnDespawned -= OnDespawned;
            _data.OnStateAuthorityChanged -= OnStateAuthorityChanged;
            _grab.firstSelectEntered.RemoveListener(OnGrabbed);
            _grab.lastSelectExited.RemoveListener(OnReleased);
        }

        private void Build(Bench bench, short index, int order, int sequence)
        {
            _built = true;
            _bench = bench;
            Index = index;
            Order = order;
            Sequence = sequence;
            GameObject prefab = bench.Catalog.Prefab(index);
            GameObject look = Instantiate(prefab, transform, false);
            SetLayer(look.transform, PhysicalObjectLayer);
            Bounds lookBounds = Grabbables.LocalBounds(look);
            _bottom = lookBounds.min.y;
            _top = lookBounds.max.y;
            Collider[] colliders = look.GetComponentsInChildren<Collider>(true);
            if (colliders.Length == 0)
            {
                Bounds bounds = Grabbables.LocalBounds(gameObject);
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                colliders = new Collider[] { box };
            }
            _grab.colliders.AddRange(colliders);
            _points = Grabbables.Points(gameObject, transform);
            if (index == PieceCatalog.SocketIndex)
            {
                _grabLine = Instantiate(bench.GrabLine, transform, false);
                _grabLine.layer = PhysicalObjectLayer;
                _grab.colliders.Add(_grabLine.GetComponent<Collider>());
                _grabLine.SetActive(false);
            }
            _transformer.allowTwoHandedScaling = index != PieceCatalog.SocketIndex;
            _grab.enabled = true;
            Click = ClickTarget.Add(gameObject);
            BodyPassThrough.Apply(gameObject);
            Click.Clicked += () => _bench.Select(this);
            _fullSize = bench.FullSize.Spawn(prefab);
            _tint = new OutsideTint(look.transform, _fullSize);
            bench.Register(this);
            Follow();
        }

        private void LateUpdate()
        {
            if (!transform.hasChanged) return;
            transform.hasChanged = false;
            Follow();
        }

        private void OnGrabbed(SelectEnterEventArgs args) => _bench.Select(this);

        private void OnReleased(SelectExitEventArgs args)
        {
            if (!_editing) Released?.Invoke();
        }

        private void OnStateAuthorityChanged(bool hasAuthority)
        {
            Logger.Log($"OnStateAuthorityChanged() '{(_bench == null ? "unbuilt" : _bench.name)}' — piece {Index} #{NetworkId}: authority {hasAuthority}{(hasAuthority && _removing ? ", despawning" : "")}");
            if (hasAuthority && _removing) SceneNetworking.NetworkRunnerRef.Despawn(_object);
        }

        private void OnDespawned(NetworkRunner runner, bool hasState)
        {
            if (!_built) return;
            _built = false;
            _bench.Unregister(this);
            if (_fullSize != null) Destroy(_fullSize.gameObject);
        }

        private static void SetLayer(Transform item, int layer)
        {
            item.gameObject.layer = layer;
            foreach (Transform child in item) SetLayer(child, layer);
        }

        private void OnValidate()
        {
            if (_object == null) _object = GetComponent<NetworkObject>();
            if (_data == null) _data = GetComponent<NetworkBridgeData>();
            if (_grab == null) _grab = GetComponent<XRGrabInteractable>();
            if (_transformer == null) _transformer = GetComponent<XRGeneralGrabTransformer>();
        }
    }
}
