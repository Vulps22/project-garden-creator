using System;
using System.Collections.Generic;
using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>A trigger box that tracks which players are inside it, counting each player once however many colliders they have.</summary>
    public class PlayerZone : MonoBehaviour
    {
        private readonly Dictionary<ISomniumPlayer, int> _inside = new Dictionary<ISomniumPlayer, int>();
        private readonly List<ISomniumPlayer> _leaving = new List<ISomniumPlayer>();

        /// <summary>A player came in.</summary>
        public event Action<ISomniumPlayer> Entered;

        /// <summary>A player went out, left the session or the zone was cleared.</summary>
        public event Action<ISomniumPlayer> Exited;

        public BoxCollider Box { get; private set; }

        /// <summary>The players inside.</summary>
        public IEnumerable<ISomniumPlayer> Players => _inside.Keys;

        /// <summary>A new trigger box on the layer given, under a parent, its origin on the parent's.</summary>
        public static PlayerZone Create(string name, Transform parent, int layer)
        {
            GameObject zone = new GameObject(name) { layer = layer };
            zone.transform.SetParent(parent, false);
            zone.AddComponent<BoxCollider>().isTrigger = true;
            return zone.AddComponent<PlayerZone>();
        }

        public bool Contains(ISomniumPlayer player) => _inside.ContainsKey(player);

        /// <summary>Takes a player out without waiting for the physics, as when they leave the session.</summary>
        public void Forget(ISomniumPlayer player)
        {
            if (_inside.Remove(player)) Exited?.Invoke(player);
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
            if (player == null) return;
            _inside.TryGetValue(player, out int count);
            _inside[player] = count + 1;
            if (count == 0) Entered?.Invoke(player);
        }

        private void OnTriggerExit(Collider other)
        {
            ISomniumPlayer player = PlayerOf(other);
            if (player == null || !_inside.TryGetValue(player, out int count)) return;
            if (count > 1) _inside[player] = count - 1;
            else Forget(player);
        }

        private static ISomniumPlayer PlayerOf(Collider other) => other.GetComponent<ISomniumPlayerTrigger>()?.Player;
    }
}
