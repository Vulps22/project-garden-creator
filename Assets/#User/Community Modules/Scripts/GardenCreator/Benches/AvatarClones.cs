using System.Collections.Generic;
using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>Scaled copies of remote players across the bench: players at the table stand as giants over the island for anyone on it, players on the island stand as miniatures on the table for anyone at it.</summary>
    [DefaultExecutionOrder(32000)]
    [RequireComponent(typeof(BoxCollider))]
    public class AvatarClones : MonoBehaviour
    {
        private enum Side { None, Table, Island }

        [SerializeField] private Bench _bench;
        [SerializeField] private BoxCollider _reach;

        private readonly Dictionary<ISomniumPlayer, AvatarClone> _clones = new Dictionary<ISomniumPlayer, AvatarClone>();
        private readonly List<ISomniumPlayer> _gone = new List<ISomniumPlayer>();

        private void LateUpdate()
        {
            ISomniumPlayersContainer players = SomniumBridge.PlayersContainer;
            ISomniumPlayer local = players?.LocalPlayer;
            Side mine = local == null ? Side.None : SideOf(local);
            Side shown = mine == Side.Table ? Side.Island : mine == Side.Island ? Side.Table : Side.None;
            _gone.Clear();
            _gone.AddRange(_clones.Keys);
            if (shown != Side.None)
            {
                Transform from = shown == Side.Table ? _bench.Zone.Model : _bench.FullSize.transform;
                Transform to = shown == Side.Table ? _bench.FullSize.transform : _bench.Zone.Model;
                foreach (ISomniumPlayer player in players.AllPlayers)
                {
                    if (player == null || player.Properties.IsLocal || SideOf(player) != shown) continue;
                    _gone.Remove(player);
                    if (!_clones.TryGetValue(player, out AvatarClone clone))
                    {
                        clone = new AvatarClone(player);
                        _clones[player] = clone;
                    }
                    clone.Follow(from, to);
                }
            }
            foreach (ISomniumPlayer player in _gone)
            {
                _clones[player].Destroy();
                _clones.Remove(player);
            }
        }

        private Side SideOf(ISomniumPlayer player)
        {
            Transform head = player.References?.Body?.Head;
            Transform root = player.References?.Body?.Root;
            if (head == null || root == null) return Side.None;
            if ((_reach.ClosestPoint(head.position) - head.position).sqrMagnitude < 0.0001f) return Side.Table;
            if (_bench.Category != null && _bench.Zone.Contains(_bench.FullSize.transform.InverseTransformPoint(root.position))) return Side.Island;
            return Side.None;
        }

        private void OnDisable()
        {
            foreach (AvatarClone clone in _clones.Values) clone.Destroy();
            _clones.Clear();
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
            if (_reach == null) _reach = GetComponent<BoxCollider>();
        }

        /// <summary>A bare copy of one player's avatar: its transforms and meshes only, posed from the original every frame.</summary>
        private class AvatarClone
        {
            private const float LookupInterval = 1f;

            private readonly ISomniumPlayer _player;
            private readonly List<Transform> _sources = new List<Transform>();
            private readonly List<Transform> _copies = new List<Transform>();
            private readonly List<Renderer> _sourceRenderers = new List<Renderer>();
            private readonly List<Renderer> _copyRenderers = new List<Renderer>();
            private Transform _source;
            private Transform _root;
            private float _nextLookup;

            public AvatarClone(ISomniumPlayer player) => _player = player;

            public void Follow(Transform from, Transform to)
            {
                if (_source == null && !Rebuild()) return;
                bool shown = _source.gameObject.activeInHierarchy;
                _root.gameObject.SetActive(shown);
                if (!shown) return;
                _root.SetPositionAndRotation(to.TransformPoint(from.InverseTransformPoint(_source.position)), to.rotation * Quaternion.Inverse(from.rotation) * _source.rotation);
                _root.localScale = _source.lossyScale * (to.lossyScale.x / from.lossyScale.x);
                for (int i = 1; i < _sources.Count; i++)
                {
                    Transform source = _sources[i];
                    _copies[i].SetLocalPositionAndRotation(source.localPosition, source.localRotation);
                    _copies[i].localScale = source.localScale;
                }
                for (int i = 0; i < _sourceRenderers.Count; i++)
                {
                    Renderer source = _sourceRenderers[i];
                    _copyRenderers[i].enabled = source.enabled && source.gameObject.activeInHierarchy;
                    if (source is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                    {
                        SkinnedMeshRenderer copy = (SkinnedMeshRenderer)_copyRenderers[i];
                        for (int b = 0; b < skinned.sharedMesh.blendShapeCount; b++) copy.SetBlendShapeWeight(b, skinned.GetBlendShapeWeight(b));
                    }
                }
            }

            public void Destroy()
            {
                if (_root != null) Object.Destroy(_root.gameObject);
                _root = null;
            }

            private bool Rebuild()
            {
                Destroy();
                if (Time.time < _nextLookup) return false;
                _nextLookup = Time.time + LookupInterval;
                string name = $"Avatar for Player [{_player.Properties.NickName}] [{_player.Properties.PhotonId}]";
                GameObject found = GameObject.Find(name);
                if (found == null) return false;
                _source = found.transform;
                _sources.Clear();
                _copies.Clear();
                _sourceRenderers.Clear();
                _copyRenderers.Clear();
                Dictionary<Transform, Transform> map = new Dictionary<Transform, Transform>();
                _root = Copy(_source, null, map);
                foreach (SkinnedMeshRenderer skinned in _source.GetComponentsInChildren<SkinnedMeshRenderer>(true)) CopySkinned(skinned, map);
                foreach (MeshRenderer rigid in _source.GetComponentsInChildren<MeshRenderer>(true)) CopyRigid(rigid, map);
                Logger.Info($"Rebuild() '{name}' — cloned {_copies.Count} transforms, {_copyRenderers.Count} renderers");
                return true;
            }

            private Transform Copy(Transform source, Transform parent, Dictionary<Transform, Transform> map)
            {
                GameObject copy = new GameObject(source.name) { layer = source.gameObject.layer };
                copy.transform.SetParent(parent, false);
                copy.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
                copy.transform.localScale = source.localScale;
                map[source] = copy.transform;
                _sources.Add(source);
                _copies.Add(copy.transform);
                foreach (Transform child in source) Copy(child, copy.transform, map);
                return copy.transform;
            }

            private void CopySkinned(SkinnedMeshRenderer source, Dictionary<Transform, Transform> map)
            {
                SkinnedMeshRenderer copy = map[source.transform].gameObject.AddComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = source.sharedMesh;
                copy.sharedMaterials = source.sharedMaterials;
                Transform[] bones = source.bones;
                for (int i = 0; i < bones.Length; i++) bones[i] = bones[i] != null && map.TryGetValue(bones[i], out Transform bone) ? bone : null;
                copy.bones = bones;
                copy.rootBone = source.rootBone != null && map.TryGetValue(source.rootBone, out Transform root) ? root : null;
                copy.updateWhenOffscreen = true;
                Track(source, copy);
            }

            private void CopyRigid(MeshRenderer source, Dictionary<Transform, Transform> map)
            {
                MeshFilter filter = source.GetComponent<MeshFilter>();
                if (filter == null) return;
                GameObject target = map[source.transform].gameObject;
                target.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer copy = target.AddComponent<MeshRenderer>();
                copy.sharedMaterials = source.sharedMaterials;
                Track(source, copy);
            }

            private void Track(Renderer source, Renderer copy)
            {
                copy.shadowCastingMode = source.shadowCastingMode;
                _sourceRenderers.Add(source);
                _copyRenderers.Add(copy);
            }
        }
    }
}
