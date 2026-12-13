using SomniumSpace.Bridge.Player;
using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The platform's edge beyond a bench: the local player passing into it is teleported above the bench's island.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class LaunchTrigger : MonoBehaviour
    {
        [SerializeField] private Bench _bench;

        private bool _launching;

        private void OnTriggerEnter(Collider other)
        {
            if (_launching) return;
            ISomniumPlayerTrigger playerTrigger = other.GetComponent<ISomniumPlayerTrigger>();
            if (playerTrigger == null) return;
            ISomniumPlayer player = playerTrigger.Player;
            if (player == null || !player.Properties.IsLocal) return;
            if (!_bench.TryGetLaunchPoint(out Vector3 point))
            {
                Logger.Info($"OnTriggerEnter() '{_bench.name}' — not launched: {(_bench.Category == null ? "no core on the table" : "no piece in the box")}");
                return;
            }

            _launching = true;
            player.Features.Motion.DoTeleportToPoint(point, new Vector3(0f, _bench.transform.eulerAngles.y, 0f), OnLaunched);
            Logger.Info($"OnTriggerEnter() '{_bench.name}' — launched to {point}");
        }

        private void OnLaunched()
        {
            _launching = false;
            Logger.Info($"OnLaunched() '{_bench.name}' — teleport done");
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
