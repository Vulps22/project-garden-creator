using System;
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
        private const float ProbeEvery = 2f;
        private const float ReportAfter = 3f;
        private const string ShaderName = "Vulps/GardenCreator/AvatarCopy";
        private const float WatchEvery = 5f;
        private const float FarDistance = 100f;

        private static readonly HashSet<string> RigsLogged = new HashSet<string>();
        private static readonly HashSet<string> BandsDumped = new HashSet<string>();

        /// <summary>One copy under watch: how often its source avatar and the player's head really move, near the viewer and far.</summary>
        private sealed class Watch
        {
            public ISomniumPlayer Player;
            public AvatarCopy Copy;
            public Dictionary<ISomniumPlayer, AvatarCopy> Copies;
            public string Kind;
            public Vector3 Hips;
            public Vector3 Hand;
            public Vector3 Head;
            public int Frames;
            public int HipsMoves;
            public int HandMoves;
            public int HeadMoves;
            public float Since;
            public int Band = -1;
        }

        private readonly List<Watch> _watches = new List<Watch>();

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
        private readonly Dictionary<(ISomniumPlayer, PlayerZone), (bool ByPosition, bool ByTrigger)> _probed = new Dictionary<(ISomniumPlayer, PlayerZone), (bool, bool)>();
        private PlayerZone _table;
        private PlayerZone _island;
        private ISomniumPlayersContainer _players;

        private Matrix4x4 TableToIsland => _bench.FullSize.transform.localToWorldMatrix * _bench.Zone.Model.worldToLocalMatrix;

        private void Awake()
        {
            Transform top = _bench.Zone.transform;
            Vector2 half = _bench.Zone.TableHalfSize;
            Vector3 scale = top.lossyScale;
            _table = PlayerZone.Create("Giant Reach", top, gameObject.layer, _bench.name);
            _table.Box.size = new Vector3(2f * (half.x + TableMargin / scale.x), (ReachBelow + ReachAbove) / scale.y, 2f * (half.y + TableMargin / scale.z));
            _table.Box.center = Vector3.up * ((ReachAbove - ReachBelow) * 0.5f / scale.y);
            _island = PlayerZone.Create("Miniature Reach", _bench.FullSize.transform, gameObject.layer, _bench.name);
            _table.Entered += Sync;
            _table.Exited += Sync;
            _island.Entered += Sync;
            _island.Exited += Sync;
            _bench.CategoryChanged += OnCategoryChanged;
            Shader shader = _material == null ? null : _material.shader;
            Shader found = Shader.Find(ShaderName);
            Logger.Info($"Awake() '{_bench.name}' — material '{(_material == null ? "none" : _material.name)}' shader '{(shader == null ? "none" : shader.name)}' supported {(shader != null && shader.isSupported)}, Shader.Find('{ShaderName}') {(found == null ? "null" : "found")} supported {(found != null && found.isSupported)}, table half {half:F3} top scale {scale:F4}");
            Logger.Info($"Awake() '{_bench.name}' — zone {_table.Describe()}");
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
            ISomniumPlayer local = _players.LocalPlayer;
            Logger.Info($"Start() '{_bench.name}' — {_players.PlayersCount} players, local '{(local == null ? "none" : local.Properties.NickName)}'");
            _players.OnPlayerAdded += OnPlayerAdded;
            _players.OnPlayerRemoved += OnPlayerRemoved;
            _players.OnPlayerAvatarChanged += OnAvatarChanged;
            _players.OnPlayerOutfitPutOn += OnAvatarChanged;
            _players.OnPlayerOutfitTakeOff += OnAvatarChanged;
            if (_players.AllPlayers != null) foreach (ISomniumPlayer player in _players.AllPlayers) if (player != null) LogRig(player, "present at start");
            StartCoroutine(Probe());
        }

        private void OnDestroy()
        {
            if (_bench != null) _bench.CategoryChanged -= OnCategoryChanged;
            if (_players != null)
            {
                _players.OnPlayerAdded -= OnPlayerAdded;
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
            Logger.Info($"OnCategoryChanged() '{_bench.name}' — {(placed ? _bench.Category.Value.ToString() : "none")}, {_present.Count} players present, zone {_island.Describe()}");
            foreach (ISomniumPlayer player in _present) Sync(player);
        }

        private void OnPlayerAdded(ISomniumPlayer player) => LogRig(player, "added");

        private void OnPlayerRemoved(ISomniumPlayer player)
        {
            Logger.Info($"OnPlayerRemoved() '{_bench.name}' — '{player.Properties.NickName}', giant {_giants.ContainsKey(player)}, miniature {_miniatures.ContainsKey(player)}");
            _table.Forget(player);
            _island.Forget(player);
            Drop(player);
        }

        private void OnAvatarChanged(ISomniumPlayer player)
        {
            bool copied = _giants.ContainsKey(player) || _miniatures.ContainsKey(player);
            Logger.Info($"OnAvatarChanged() '{_bench.name}' — '{player.Properties.NickName}', copied {copied}");
            if (!copied) return;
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
            bool atTable = _table.Contains(player);
            bool onIsland = _island.Contains(player);
            Logger.Info($"Sync() '{_bench.name}' — '{player.Properties.NickName}' local {player.Properties.IsLocal}, placed {placed}, at table {atTable}, on island {onIsland}, giant {_giants.ContainsKey(player)} wanted {placed && atTable}, miniature {_miniatures.ContainsKey(player)} wanted {placed && onIsland}");
            Matrix4x4 toIsland = TableToIsland;
            Set(_giants, player, placed && atTable, toIsland, true, "giant");
            Set(_miniatures, player, placed && onIsland, toIsland.inverse, false, "miniature");
        }

        private void Set(Dictionary<ISomniumPlayer, AvatarCopy> copies, ISomniumPlayer player, bool wanted, Matrix4x4 placement, bool fade, string kind)
        {
            if (!wanted)
            {
                if (copies.Remove(player, out AvatarCopy gone))
                {
                    gone.Destroy();
                    Logger.Info($"Set() '{_bench.name}' — {kind} of '{player.Properties.NickName}' removed");
                }
                return;
            }
            if (copies.ContainsKey(player)) return;
            LogRig(player, "copied");
            AvatarCopy copy;
            try
            {
                copy = AvatarCopy.Make(player, _material, placement, fade, _fadeTop, _fadeBottom);
            }
            catch (Exception e)
            {
                Logger.Error($"Set() '{_bench.name}' — {kind} of '{player.Properties.NickName}' failed: {e.GetType().Name}: {e.Message}");
                throw;
            }
            if (copy == null)
            {
                Logger.Warn($"Set() '{_bench.name}' — no avatar in the scene for '{player.Properties.NickName}'");
                return;
            }
            copies[player] = copy;
            _watches.Add(new Watch { Player = player, Copy = copy, Copies = copies, Kind = kind, Since = Time.unscaledTime });
            Logger.Info($"Set() '{_bench.name}' — {kind} of '{player.Properties.NickName}' made");
            StartCoroutine(Report(copies, player, copy, kind));
        }

        private IEnumerator Report(Dictionary<ISomniumPlayer, AvatarCopy> copies, ISomniumPlayer player, AvatarCopy copy, string kind)
        {
            yield return new WaitForSeconds(ReportAfter);
            if (!copies.TryGetValue(player, out AvatarCopy now) || now != copy) yield break;
            Logger.Info($"Report() '{_bench.name}' — {kind} of '{player.Properties.NickName}' after {ReportAfter} s: {copy.Describe()}");
        }

        private void Update()
        {
            if (_watches.Count == 0) return;
            Vector3 viewer = Viewer();
            for (int i = _watches.Count - 1; i >= 0; i--)
            {
                Watch watch = _watches[i];
                if (!watch.Copies.TryGetValue(watch.Player, out AvatarCopy now) || now != watch.Copy)
                {
                    _watches.RemoveAt(i);
                    continue;
                }
                Sample(watch, viewer);
            }
        }

        /// <summary>Counts the frames in which the source hips, the source right hand and Somnium's head anchor moved; every WatchEvery seconds logs the counts with the viewer's distance, and dumps the avatar's and the rig's components the first time a player is seen in each band, near or far.</summary>
        private void Sample(Watch watch, Vector3 viewer)
        {
            Transform hips = watch.Copy.Hips;
            Transform hand = watch.Copy.Hand;
            Transform head = watch.Player.References?.Body?.Head;
            watch.Frames++;
            if (hips != null && Moved(ref watch.Hips, hips.position)) watch.HipsMoves++;
            if (hand != null && Moved(ref watch.Hand, hand.position)) watch.HandMoves++;
            if (head != null && Moved(ref watch.Head, head.position)) watch.HeadMoves++;
            float elapsed = Time.unscaledTime - watch.Since;
            if (elapsed < WatchEvery) return;
            string nick = watch.Player.Properties.NickName;
            float distance = hips != null ? Vector3.Distance(viewer, hips.position) : head != null ? Vector3.Distance(viewer, head.position) : -1f;
            int band = distance > FarDistance ? 1 : 0;
            Logger.Info($"Watch() '{_bench.name}' — {watch.Kind} of '{nick}', viewer {distance:F0} m from the source ({(band == 1 ? "far" : "near")}), over {elapsed:F1} s and {watch.Frames} frames moved: hips {watch.HipsMoves}, hand {watch.HandMoves}, head anchor {watch.HeadMoves} ({watch.HeadMoves / elapsed:F1}/s); {watch.Copy.Describe()}");
            if (band != watch.Band && BandsDumped.Add($"{nick}|{band}"))
            {
                Transform rig = watch.Player.References?.Body?.Root;
                Logger.Info($"Watch() '{_bench.name}' — '{nick}' {(band == 1 ? "far" : "near")} ({distance:F0} m), avatar components: {AvatarCopy.Components(watch.Copy.Root)}");
                Logger.Info($"Watch() '{_bench.name}' — '{nick}' {(band == 1 ? "far" : "near")} ({distance:F0} m), rig components: {AvatarCopy.Components(rig == null ? null : rig.root.gameObject)}");
            }
            watch.Band = band;
            watch.Frames = watch.HipsMoves = watch.HandMoves = watch.HeadMoves = 0;
            watch.Since = Time.unscaledTime;
        }

        private static bool Moved(ref Vector3 last, Vector3 now)
        {
            bool moved = (now - last).sqrMagnitude > 1e-8f;
            last = now;
            return moved;
        }

        private Vector3 Viewer()
        {
            Camera camera = Camera.main;
            if (camera != null) return camera.transform.position;
            Transform head = _players?.LocalPlayer?.References?.Body?.Head;
            return head != null ? head.position : Vector3.zero;
        }

        private IEnumerator Probe()
        {
            WaitForSeconds wait = new WaitForSeconds(ProbeEvery);
            while (true)
            {
                yield return wait;
                if (_players.AllPlayers == null) continue;
                foreach (ISomniumPlayer player in _players.AllPlayers)
                {
                    if (player == null) continue;
                    Transform body = player.References?.Body?.Head;
                    if (body == null) body = player.References?.Body?.Root;
                    if (body == null) continue;
                    Probe(player, _table, body);
                    Probe(player, _island, body);
                }
            }
        }

        /// <summary>Logs when a player's head moves in or out of a zone by position, or the trigger's view changes, so a log shows where the two disagree.</summary>
        private void Probe(ISomniumPlayer player, PlayerZone zone, Transform body)
        {
            bool byPosition = zone.Box.enabled && zone.HoldsPoint(body.position);
            bool byTrigger = zone.Contains(player);
            (ISomniumPlayer, PlayerZone) key = (player, zone);
            if (_probed.TryGetValue(key, out var last) && last.ByPosition == byPosition && last.ByTrigger == byTrigger) return;
            _probed[key] = (byPosition, byTrigger);
            string tone = byPosition == byTrigger ? "agree" : "DISAGREE";
            Logger.Info($"Probe() '{_bench.name}/{zone.name}' — '{player.Properties.NickName}' local {player.Properties.IsLocal} '{body.name}' at {body.position:F2}: by position {byPosition}, by trigger {byTrigger} ({tone})");
        }

        private void LogRig(ISomniumPlayer player, string why)
        {
            string id = player.Properties.Id ?? player.Properties.NickName;
            if (!RigsLogged.Add(id)) return;
            Logger.Info($"LogRig() '{player.Properties.NickName}' id {id} local {player.Properties.IsLocal} ({why}, once per player) — {AvatarCopy.Rig(player)}");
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
