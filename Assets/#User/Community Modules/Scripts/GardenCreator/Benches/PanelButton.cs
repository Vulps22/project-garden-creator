using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A wooden button on a bench panel: touched or pointed at in VR, clicked on the desktop.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class PanelButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private XRSimpleInteractable _press;
        [SerializeField] private MeshRenderer _face;
        [SerializeField] private Material _normal;
        [SerializeField] private Material _lit;

        /// <summary>Raised on every press.</summary>
        public event Action Pressed;

        public void SetLit(bool lit) => _face.sharedMaterial = lit ? _lit : _normal;

        public void OnPointerClick(PointerEventData eventData) => Pressed?.Invoke();

        private void Awake() => _press.selectEntered.AddListener(OnPressed);

        private void OnDestroy() => _press.selectEntered.RemoveListener(OnPressed);

        private void OnPressed(SelectEnterEventArgs args) => Pressed?.Invoke();

        private void OnValidate()
        {
            if (_press == null) _press = GetComponent<XRSimpleInteractable>();
        }
    }
}
