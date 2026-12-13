using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The three island cores standing on an empty table, each labelled with its name and size: grabbed or clicked, it starts the island in its category and they all go until the table is cleared.</summary>
    public class CoreChoice : MonoBehaviour
    {
        /// <summary>The blocks' scale for every category: 1 m of block is 800 m of island, so they compare as the islands do.</summary>
        public const float BlockScale = 1f / 800f;

        private const float LabelGap = 0.07f;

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
                Fit(block.transform, category);
                XRGrabInteractable grab = Grabbables.Make(block, false, false);
                grab.selectEntered.AddListener(args => OnGrabbed(args, grab, category));
                ClickTarget.Add(block).Clicked += () => _bench.PlaceCore(category);
            }
        }

        private static void Fit(Transform block, IslandCategory category)
        {
            Vector3 size = IslandBoxes.Size(category) * BlockScale;
            block.localScale = size;
            block.localPosition = Vector3.up * (size.y * 0.5f);
            if (block.parent.GetComponentInChildren<TMP_Text>() is TMP_Text label) label.rectTransform.anchoredPosition = new Vector2(0f, size.y + LabelGap);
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
