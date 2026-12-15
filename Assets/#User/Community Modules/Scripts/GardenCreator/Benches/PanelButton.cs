using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A wooden button on a bench panel: touched or pointed at in VR, clicked on the desktop. It counts at most one press a second.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class PanelButton : MonoBehaviour, IPointerClickHandler
    {
        private const float Cooldown = 1f;

        [SerializeField] private XRSimpleInteractable _press;
        [SerializeField] private MeshRenderer _face;
        [SerializeField] private Material _normal;
        [SerializeField] private Material _lit;

        private float _nextPress;

        /// <summary>Raised on a press, at most once a second.</summary>
        public event Action Pressed;

        public void SetLit(bool lit) => _face.sharedMaterial = lit ? _lit : _normal;

        public void OnPointerClick(PointerEventData eventData) => Press();

        private void Awake() => _press.selectEntered.AddListener(OnPressed);

        private void OnDestroy() => _press.selectEntered.RemoveListener(OnPressed);

        private void OnPressed(SelectEnterEventArgs args) => Press();

        private void Press()
        {
            if (Time.unscaledTime < _nextPress) return;
            _nextPress = Time.unscaledTime + Cooldown;
            Pressed?.Invoke();
        }

        private void OnValidate()
        {
            if (_press == null) _press = GetComponent<XRSimpleInteractable>();
        }
    }
}
