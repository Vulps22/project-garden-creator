using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// Lets player bodies pass through something that stays solid for hands and clicks: each collider excludes the layer
    /// Somnium puts the body capsule on (Ignore Raycast). Set once; Spacescape's IgnoresPlayerBody, proven there.
    /// </summary>
    public static class BodyPassThrough
    {
        private const string BodyLayer = "Ignore Raycast";

        public static void Apply(GameObject target)
        {
            int layer = LayerMask.NameToLayer(BodyLayer);
            if (layer < 0) return;
            foreach (Collider collider in target.GetComponentsInChildren<Collider>(true))
            {
                LayerMask mask = collider.excludeLayers;
                mask.value |= 1 << layer;
                collider.excludeLayers = mask;
            }
        }
    }
}
