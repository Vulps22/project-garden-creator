using System;
using System.Collections.Generic;
using System.Text;
using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A trigger box that tracks which players are inside it, counting each player once however many colliders they have.</summary>
    public class PlayerZone : MonoBehaviour
    {
        private readonly Dictionary<ISomniumPlayer, int> _inside = new Dictionary<ISomniumPlayer, int>();
        private readonly List<ISomniumPlayer> _leaving = new List<ISomniumPlayer>();
        private readonly HashSet<int> _strangers = new HashSet<int>();
        private string _owner;

        /// <summary>A player came in.</summary>
        public event Action<ISomniumPlayer> Entered;

        /// <summary>A player went out, left the session or the zone was cleared.</summary>
        public event Action<ISomniumPlayer> Exited;

        public BoxCollider Box { get; private set; }

        /// <summary>The players inside.</summary>
        public IEnumerable<ISomniumPlayer> Players => _inside.Keys;

        /// <summary>A new trigger box on the layer given, under a parent, its origin on the parent's; owner names it in the log.</summary>
        public static PlayerZone Create(string name, Transform parent, int layer, string owner)
        {
            GameObject zone = new GameObject(name) { layer = layer };
            zone.transform.SetParent(parent, false);
            zone.AddComponent<BoxCollider>().isTrigger = true;
            PlayerZone made = zone.AddComponent<PlayerZone>();
            made._owner = owner;
            return made;
        }

        public bool Contains(ISomniumPlayer player) => _inside.ContainsKey(player);

        /// <summary>Whether a world point is inside the box, by position alone, whatever the physics says.</summary>
        public bool HoldsPoint(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world) - Box.center;
            Vector3 half = Box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>One line on the box: on or off, where it is in the world, its layer, and which layers its trigger can meet.</summary>
        public string Describe()
        {
            int layer = gameObject.layer;
            StringBuilder meets = new StringBuilder();
            for (int other = 0; other < 32; other++)
            {
                if (Physics.GetIgnoreLayerCollision(layer, other) || string.IsNullOrEmpty(LayerMask.LayerToName(other))) continue;
                meets.Append(meets.Length == 0 ? "" : ", ").Append(other).Append(' ').Append(LayerMask.LayerToName(other));
            }
            Rigidbody body = GetComponentInParent<Rigidbody>();
            return $"'{_owner}/{name}' enabled {Box.enabled} active {gameObject.activeInHierarchy} layer {layer} ({LayerMask.LayerToName(layer)}) world bounds {Box.bounds.center:F2} size {Box.bounds.size:F2}, rigidbody above {(body == null ? "none" : body.name)}, {_inside.Count} players inside, meets layers [{meets}]";
        }

        /// <summary>Takes a player out without waiting for the physics, as when they leave the session.</summary>
        public void Forget(ISomniumPlayer player)
        {
            if (!_inside.Remove(player)) return;
            Logger.Info($"Forget() '{_owner}/{name}' — '{player.Properties.NickName}' out");
            Exited?.Invoke(player);
        }

        /// <summary>Takes every player out, as when the box is switched off and the physics will not say so.</summary>
        public void Clear()
        {
            _leaving.Clear();
            _leaving.AddRange(_inside.Keys);
            foreach (ISomniumPlayer player in _leaving) Forget(player);
        }

        private void Awake() => Box = GetComponent<BoxCollider>();

        private void OnDisable() => Clear();

        private void OnTriggerEnter(Collider other)
        {
            ISomniumPlayer player = PlayerOf(other);
            if (player == null)
            {
                if (_strangers.Add(other.GetInstanceID())) Logger.Log($"OnTriggerEnter() '{_owner}/{name}' — not a player: '{other.name}' layer {other.gameObject.layer} ({LayerMask.LayerToName(other.gameObject.layer)}) root '{other.transform.root.name}' (logged once per collider)");
                return;
            }
            _inside.TryGetValue(player, out int count);
            _inside[player] = count + 1;
            Logger.Info($"OnTriggerEnter() '{_owner}/{name}' — '{player.Properties.NickName}' local {player.Properties.IsLocal} by '{other.name}' layer {other.gameObject.layer} ({LayerMask.LayerToName(other.gameObject.layer)}), {count + 1} colliders in");
            if (count == 0) Entered?.Invoke(player);
        }

        private void OnTriggerExit(Collider other)
        {
            ISomniumPlayer player = PlayerOf(other);
            if (player == null || !_inside.TryGetValue(player, out int count)) return;
            Logger.Info($"OnTriggerExit() '{_owner}/{name}' — '{player.Properties.NickName}' by '{other.name}' layer {other.gameObject.layer} ({LayerMask.LayerToName(other.gameObject.layer)}), {count - 1} colliders left in");
            if (count > 1) _inside[player] = count - 1;
            else Forget(player);
        }

        private static ISomniumPlayer PlayerOf(Collider other) => other.GetComponent<ISomniumPlayerTrigger>()?.Player;
    }
}
