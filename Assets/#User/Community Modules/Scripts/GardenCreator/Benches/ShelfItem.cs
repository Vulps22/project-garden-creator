using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>Something on a bench's shelf: grabbing it puts a new one in the hand, clicking it puts one on the table; it stays on the shelf.</summary>
    public abstract class ShelfItem : MonoBehaviour
    {
        protected Bench _bench;
        private XRGrabInteractable _grab;
        private Transform _home;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        /// <summary>The new thing for the hand, at the item's pose; null when there is nothing to give.</summary>
        protected abstract IXRSelectInteractable Dispense(Vector3 position, Quaternion rotation);

        /// <summary>Puts one on the table without a hand: the desktop's click and the VR ray's select.</summary>
        public abstract void Place();

        protected void Init(Bench bench, XRGrabInteractable grab)
        {
            _bench = bench;
            _grab = grab;
        }

        private void Awake()
        {
            _home = transform.parent;
            transform.GetLocalPositionAndRotation(out _homePosition, out _homeRotation);
        }

        private void OnEnable() => _grab.selectEntered.AddListener(OnSelected);

        private void OnDisable() => _grab.selectEntered.RemoveListener(OnSelected);

        private void OnSelected(SelectEnterEventArgs args)
        {
            IXRSelectInteractor hand = args.interactorObject;
            XRInteractionManager manager = args.manager;
            manager.SelectExit(hand, _grab);
            transform.SetParent(_home, false);
            transform.SetLocalPositionAndRotation(_homePosition, _homeRotation);
            IXRSelectInteractable item = Dispense(transform.position, transform.rotation);
            Logger.Info($"OnSelected() '{_bench.name}/{name}' — grabbed by '{hand.transform.name}', {(item != null ? "new one in the hand" : "nothing to give")}");
            if (item != null) manager.SelectEnter(hand, item);
        }
    }
}
