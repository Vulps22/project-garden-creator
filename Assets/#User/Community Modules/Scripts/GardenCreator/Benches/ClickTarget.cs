using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A click-only box around a grabbable model: clicked on the desktop or selected with the VR ray, apart from the grab's own colliders.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class ClickTarget : MonoBehaviour, IPointerClickHandler
    {
        private const int XRInteractableInteractionLayer = 1 << 4;

        private XRSimpleInteractable _press;

        /// <summary>Raised on every click or ray select.</summary>
        public event Action Clicked;

        /// <summary>Adds the box to an inactive model, after its grab, on Default so the desktop pointer and the VR ray reach it.</summary>
        public static ClickTarget Add(GameObject model)
        {
            Bounds bounds = Grabbables.LocalBounds(model);
            GameObject target = new GameObject("Click");
            target.transform.SetParent(model.transform, false);
            BoxCollider box = target.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            XRSimpleInteractable press = target.AddComponent<XRSimpleInteractable>();
            press.interactionLayers = XRInteractableInteractionLayer;
            ClickTarget click = target.AddComponent<ClickTarget>();
            click._press = press;
            BodyPassThrough.Apply(target);
            press.selectEntered.AddListener(click.OnPressed);
            return click;
        }

        /// <summary>Whether clicks and the VR ray reach it; off while its piece has the handles, so they are never behind it.</summary>
        public void SetClickable(bool clickable) => GetComponent<Collider>().enabled = clickable;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();

        private void OnPressed(SelectEnterEventArgs args) => Clicked?.Invoke();

        private void OnDestroy()
        {
            if (_press != null) _press.selectEntered.RemoveListener(OnPressed);
        }
    }
}
