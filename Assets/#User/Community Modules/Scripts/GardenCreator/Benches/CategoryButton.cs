using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A category's button on the panel: grabbed in VR or clicked on the desktop, lit while its category is shown.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class CategoryButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private XRSimpleInteractable _press;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private MeshRenderer _face;
        [SerializeField] private Material _normal;
        [SerializeField] private Material _lit;

        private CategoryPanel _panel;
        private int _category;

        public void Init(CategoryPanel panel, int category, string label)
        {
            _panel = panel;
            _category = category;
            _label.text = label;
        }

        public void SetLit(bool lit) => _face.sharedMaterial = lit ? _lit : _normal;

        public void OnPointerClick(PointerEventData eventData) => _panel.Press(_category);

        private void OnEnable() => _press.selectEntered.AddListener(OnPressed);

        private void OnDisable() => _press.selectEntered.RemoveListener(OnPressed);

        private void OnPressed(SelectEnterEventArgs args) => _panel.Press(_category);

        private void OnValidate()
        {
            if (_press == null) _press = GetComponent<XRSimpleInteractable>();
        }
    }
}
