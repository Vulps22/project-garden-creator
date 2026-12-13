using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The table's top: the scale model of the bench's island, its box drawn as a frame, and the pieces built in it.</summary>
    public class BuildZone : MonoBehaviour
    {
        /// <summary>The table's scale for every category: 1 m of model is 200 m of island, so a landmark stands 1.25 m wide and an outcrop 0.175 m.</summary>
        public const float TableScale = 1f / 200f;

        [SerializeField] private Transform _model;
        [SerializeField] private Transform[] _edges = new Transform[12];
        [SerializeField] private Vector2 _tableHalfSize = new Vector2(1f, 0.85f);
        [SerializeField] private float _edgeThickness = 0.008f;

        private Vector3 _boxSize;

        /// <summary>The model's origin: the island's centre, its axes the island's.</summary>
        public Transform Model => _model;

        /// <summary>How much smaller than the island the model is.</summary>
        public float ModelScale => _model.lossyScale.x;

        /// <summary>Half the table top's width and depth, in the zone's space.</summary>
        public Vector2 TableHalfSize => _tableHalfSize;

        /// <summary>Draws the category's box on the table at TableScale.</summary>
        public void Show(IslandCategory category)
        {
            _boxSize = IslandBoxes.Size(category);
            Vector3 box = _boxSize * TableScale;
            _model.localScale = Vector3.one * TableScale;
            _model.localPosition = Vector3.up * (box.y * 0.5f);
            LayOutEdges(box);
            foreach (Transform edge in _edges) edge.gameObject.SetActive(true);
        }

        /// <summary>Takes the box off the table.</summary>
        public void Hide()
        {
            foreach (Transform edge in _edges) edge.gameObject.SetActive(false);
        }

        /// <summary>Whether a point in the island's space is inside its box.</summary>
        public bool Contains(Vector3 islandPosition)
        {
            Vector3 half = _boxSize * 0.5f;
            return Mathf.Abs(islandPosition.x) <= half.x && Mathf.Abs(islandPosition.y) <= half.y && Mathf.Abs(islandPosition.z) <= half.z;
        }

        /// <summary>Maps a transform's own space into the island's.</summary>
        public Matrix4x4 ToIslandMatrix(Transform item) => _model.worldToLocalMatrix * item.localToWorldMatrix;

        /// <summary>Whether a world point is just above the table's top.</summary>
        public bool IsOverTable(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            return Mathf.Abs(local.x) <= _tableHalfSize.x && Mathf.Abs(local.z) <= _tableHalfSize.y && local.y >= -0.1f && local.y <= 0.6f;
        }

        /// <summary>Where a held or placed object is in the island's space: metres from the island's centre, at full size.</summary>
        public void ToIsland(Transform item, out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            position = _model.InverseTransformPoint(item.position);
            rotation = Quaternion.Inverse(_model.rotation) * item.rotation;
            scale = item.lossyScale / _model.lossyScale.x;
        }

        private void LayOutEdges(Vector3 box)
        {
            Vector3 centre = Vector3.up * (box.y * 0.5f);
            Vector3 half = box * 0.5f;
            float t = _edgeThickness;
            int i = 0;
            for (int a = -1; a <= 1; a += 2)
            {
                for (int b = -1; b <= 1; b += 2)
                {
                    Place(_edges[i++], centre + new Vector3(0f, a * half.y, b * half.z), new Vector3(box.x + t, t, t));
                    Place(_edges[i++], centre + new Vector3(a * half.x, 0f, b * half.z), new Vector3(t, box.y + t, t));
                    Place(_edges[i++], centre + new Vector3(a * half.x, b * half.y, 0f), new Vector3(t, t, box.z + t));
                }
            }
        }

        private static void Place(Transform edge, Vector3 position, Vector3 size)
        {
            edge.SetLocalPositionAndRotation(position, Quaternion.identity);
            edge.localScale = size;
        }

        private void OnValidate()
        {
            if (_model == null) _model = transform.Find("Model");
        }
    }
}
