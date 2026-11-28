using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Vulps.GardenCreator.Islands;

namespace Vulps.GardenCreator.Benches
{
    /// <summary>The three island cores standing on an empty table, each labelled with its name and size: grabbed or clicked, it starts the island in its category and they all go until the table is cleared.</summary>
    public class CoreChoice : MonoBehaviour
    {
        [SerializeField] private Bench _bench;
        [Tooltip("The three core blocks, in IslandCategory order: outcrop, island, landmark.")]
        [SerializeField] private GameObject[] _blocks;

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private void Awake()
        {
            for (int i = 0; i < _blocks.Length; i++)
            {
                IslandCategory category = (IslandCategory)i;
                GameObject block = _blocks[i];
                XRGrabInteractable grab = Grabbables.Make(block, false, false);
                grab.selectEntered.AddListener(args => OnGrabbed(args, grab, category));
                ClickTarget.Add(block).Clicked += () => _bench.PlaceCore(category);
            }
        }

        private void OnGrabbed(SelectEnterEventArgs args, XRGrabInteractable grab, IslandCategory category)
        {
            args.manager.SelectExit(args.interactorObject, grab);
            _bench.PlaceCore(category);
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
