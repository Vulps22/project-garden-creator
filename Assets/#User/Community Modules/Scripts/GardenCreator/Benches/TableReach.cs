using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The space within about 2 m of the table: the local player's head leaving it takes their selection away.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TableReach : MonoBehaviour
    {
        [SerializeField] private Bench _bench;

        private void Start() => Logger.Info($"Start() '{_bench.name}/{name}' — layer {gameObject.layer} ({LayerMask.LayerToName(gameObject.layer)}), bounds {GetComponent<BoxCollider>().bounds.center:F2} size {GetComponent<BoxCollider>().bounds.size:F2}");

        private void OnTriggerEnter(Collider other)
        {
            ISomniumPlayerTrigger trigger = other.GetComponent<ISomniumPlayerTrigger>();
            if (trigger == null || trigger.Player == null) return;
            Logger.Info($"OnTriggerEnter() '{_bench.name}/{name}' — '{trigger.Player.Properties.NickName}' local {trigger.Player.Properties.IsLocal} by '{other.name}' layer {other.gameObject.layer} ({LayerMask.LayerToName(other.gameObject.layer)})");
        }

        private void OnTriggerExit(Collider other)
        {
            ISomniumPlayerTrigger trigger = other.GetComponent<ISomniumPlayerTrigger>();
            if (trigger == null || trigger.Player == null) return;
            Logger.Info($"OnTriggerExit() '{_bench.name}/{name}' — '{trigger.Player.Properties.NickName}' local {trigger.Player.Properties.IsLocal} by '{other.name}' layer {other.gameObject.layer} ({LayerMask.LayerToName(other.gameObject.layer)})");
            if (!trigger.Player.Properties.IsLocal) return;
            _bench.Deselect();
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
