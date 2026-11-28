using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>The space within about 2 m of the table: the local player's head leaving it takes their selection away.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TableReach : MonoBehaviour
    {
        [SerializeField] private Bench _bench;

        private void OnTriggerExit(Collider other)
        {
            ISomniumPlayerTrigger trigger = other.GetComponent<ISomniumPlayerTrigger>();
            if (trigger == null || trigger.Player == null || !trigger.Player.Properties.IsLocal) return;
            _bench.Deselect();
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
