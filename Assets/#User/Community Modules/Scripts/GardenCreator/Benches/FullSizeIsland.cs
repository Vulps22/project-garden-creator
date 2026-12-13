using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The bench's island at full size, out in the sky, copying the model on the table.</summary>
    public class FullSizeIsland : MonoBehaviour
    {
        /// <summary>Moves the island to its box's centre, facing the platform as the bench does.</summary>
        public void Place(Vector3 centre, Quaternion facing)
        {
            transform.SetPositionAndRotation(centre, facing);
            Logger.Info($"Place() '{transform.parent?.name}/{name}' — at {centre:F1}, facing {facing.eulerAngles.y:F0}°");
        }

        /// <summary>A full-size copy of a piece, to be posed by its model.</summary>
        public Transform Spawn(GameObject prefab) => Instantiate(prefab, transform).transform;
    }
}
