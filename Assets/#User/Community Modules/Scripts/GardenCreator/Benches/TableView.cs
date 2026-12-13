using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>An invisible box around the table: whether this player's camera can see the table, from Unity's own visibility events.</summary>
    [RequireComponent(typeof(Renderer))]
    public class TableView : MonoBehaviour
    {
        public bool Visible { get; private set; }

        private void OnBecameVisible() => Visible = true;

        private void OnBecameInvisible() => Visible = false;
    }
}
