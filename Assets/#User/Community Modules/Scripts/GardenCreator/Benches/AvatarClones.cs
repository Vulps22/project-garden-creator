using System.Collections;
using System.Collections.Generic;
using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using UnityEngine;
using Vulps.GardenCreator.Islands;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>Copies of the players at this bench, for everyone: a player within 1 m of the table also stands as a giant in the void around the island, legs fading out below the hips; a player on the island also stands as a miniature on the table.</summary>
    public class AvatarClones : MonoBehaviour
    {
        private const float TableMargin = 1f;
        private const float ReachBelow = 3.5f;
        private const float ReachAbove = 2.5f;

        [SerializeField] private Bench _bench;
        [Tooltip("The AvatarCopy shader's material; every avatar material is copied from it.")]
        [SerializeField] private Material _material;
        [Tooltip("A giant's legs start fading this far above the hips, in the player's metres.")]
        [SerializeField] private float _fadeTop = 0.1f;
        [Tooltip("A giant's legs are gone this far above the hips, in the player's metres; negative is below.")]
        [SerializeField] private float _fadeBottom = -0.35f;

        private readonly Dictionary<ISomniumPlayer, AvatarCopy> _giants = new Dictionary<ISomniumPlayer, AvatarCopy>();
        private readonly Dictionary<ISomniumPlayer, AvatarCopy> _miniatures = new Dictionary<ISomniumPlayer, AvatarCopy>();
        private readonly HashSet<ISomniumPlayer> _present = new HashSet<ISomniumPlayer>();
        private PlayerZone _table;
        private PlayerZone _island;
        private ISomniumPlayersContainer _players;

        private Matrix4x4 TableToIsland => _bench.FullSize.transform.localToWorldMatrix * _bench.Zone.Model.worldToLocalMatrix;

        private void Awake()
        {
            Transform top = _bench.Zone.transform;
            Vector2 half = _bench.Zone.TableHalfSize;
            Vector3 scale = top.lossyScale;
            _table = PlayerZone.Create("Giant Reach", top, gameObject.layer);
            _table.Box.size = new Vector3(2f * (half.x + TableMargin / scale.x), (ReachBelow + ReachAbove) / scale.y, 2f * (half.y + TableMargin / scale.z));
            _table.Box.center = Vector3.up * ((ReachAbove - ReachBelow) * 0.5f / scale.y);
            _island = PlayerZone.Create("Miniature Reach", _bench.FullSize.transform, gameObject.layer);
            _table.Entered += Sync;
            _table.Exited += Sync;
            _island.Entered += Sync;
            _island.Exited += Sync;
            _bench.CategoryChanged += OnCategoryChanged;
            OnCategoryChanged();
        }

        private void Start()
        {
            _players = SomniumBridge.PlayersContainer;
            if (_players == null)
            {
                Logger.Warn($"Start() '{_bench.name}' — no players container, avatar copies will not follow avatar changes");
                return;
            }
            _players.OnPlayerRemoved += OnPlayerRemoved;
            _players.OnPlayerAvatarChanged += OnAvatarChanged;
            _players.OnPlayerOutfitPutOn += OnAvatarChanged;
            _players.OnPlayerOutfitTakeOff += OnAvatarChanged;
        }

        private void OnDestroy()
        {
            if (_bench != null) _bench.CategoryChanged -= OnCategoryChanged;
            if (_players != null)
            {
                _players.OnPlayerRemoved -= OnPlayerRemoved;
                _players.OnPlayerAvatarChanged -= OnAvatarChanged;
                _players.OnPlayerOutfitPutOn -= OnAvatarChanged;
                _players.OnPlayerOutfitTakeOff -= OnAvatarChanged;
            }
            DropAll();
        }

        private void OnCategoryChanged()
        {
            bool placed = _bench.Category != null;
            if (placed) _island.Box.size = IslandBoxes.Size(_bench.Category.Value);
            _island.Box.enabled = placed;
            if (!placed) _island.Clear();
            DropAll();
            _present.Clear();
            _present.UnionWith(_table.Players);
            _present.UnionWith(_island.Players);
            foreach (ISomniumPlayer player in _present) Sync(player);
        }

        private void OnPlayerRemoved(ISomniumPlayer player)
        {
            _table.Forget(player);
            _island.Forget(player);
            Drop(player);
        }

        private void OnAvatarChanged(ISomniumPlayer player)
        {
            if (!_giants.ContainsKey(player) && !_miniatures.ContainsKey(player)) return;
            Drop(player);
            StartCoroutine(SyncNextFrame(player));
        }

        private IEnumerator SyncNextFrame(ISomniumPlayer player)
        {
            yield return null;
            Sync(player);
        }

        private void Sync(ISomniumPlayer player)
        {
            bool placed = _bench.Category != null;
            Matrix4x4 toIsland = TableToIsland;
            Set(_giants, player, placed && _table.Contains(player), toIsland, true);
            Set(_miniatures, player, placed && _island.Contains(player), toIsland.inverse, false);
        }

        private void Set(Dictionary<ISomniumPlayer, AvatarCopy> copies, ISomniumPlayer player, bool wanted, Matrix4x4 placement, bool fade)
        {
            if (!wanted)
            {
                if (copies.Remove(player, out AvatarCopy gone)) gone.Destroy();
                return;
            }
            if (copies.ContainsKey(player)) return;
            AvatarCopy copy = AvatarCopy.Make(player, _material, placement, fade, _fadeTop, _fadeBottom);
            if (copy == null) Logger.Warn($"Set() '{_bench.name}' — no avatar in the scene for '{player.Properties.NickName}'");
            else copies[player] = copy;
        }

        private void Drop(ISomniumPlayer player)
        {
            if (_giants.Remove(player, out AvatarCopy giant)) giant.Destroy();
            if (_miniatures.Remove(player, out AvatarCopy miniature)) miniature.Destroy();
        }

        private void DropAll()
        {
            foreach (AvatarCopy copy in _giants.Values) copy.Destroy();
            foreach (AvatarCopy copy in _miniatures.Values) copy.Destroy();
            _giants.Clear();
            _miniatures.Clear();
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
