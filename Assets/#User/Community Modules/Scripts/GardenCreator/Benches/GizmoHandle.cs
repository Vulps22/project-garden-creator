using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>One axis of the handles: held with the VR ray and steered by the hand. The desktop uses the arrow keys (PieceKeys).</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class GizmoHandle : MonoBehaviour
    {
        [SerializeField] private PieceGizmo _gizmo;
        [SerializeField] private int _axis;
        [SerializeField] private XRSimpleInteractable _press;

        private Transform _hand;

        private Ray HandRay() => new Ray(_hand.position, _hand.forward);

        private void Awake()
        {
            enabled = false;
            _press.selectEntered.AddListener(OnSelected);
            _press.selectExited.AddListener(OnDeselected);
        }

        private void OnDestroy()
        {
            _press.selectEntered.RemoveListener(OnSelected);
            _press.selectExited.RemoveListener(OnDeselected);
        }

        private void OnSelected(SelectEnterEventArgs args)
        {
            _hand = args.interactorObject.transform;
            enabled = _gizmo.Begin(_axis, HandRay());
        }

        private void OnDeselected(SelectExitEventArgs args)
        {
            if (!enabled) return;
            enabled = false;
            _gizmo.End();
        }

        private void LateUpdate() => _gizmo.Drag(HandRay());

        private void OnValidate()
        {
            if (_press == null) _press = GetComponent<XRSimpleInteractable>();
            if (_gizmo == null) _gizmo = GetComponentInParent<PieceGizmo>(true);
        }
    }
}
