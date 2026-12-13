using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The bench's shelf: holds one category's pieces at a time, one per slot.</summary>
    public class PieceShelf : MonoBehaviour
    {
        [SerializeField] private Bench _bench;
        [SerializeField] private Transform[] _slots;
        [SerializeField] private float _itemSize = 0.16f;

        private readonly List<GameObject> _items = new List<GameObject>();

        /// <summary>Shows or hides everything on the shelf.</summary>
        public void SetVisible(bool visible)
        {
            foreach (Transform slot in _slots) slot.gameObject.SetActive(visible);
        }

        /// <summary>How many pages a category fills, at least one.</summary>
        public int PageCount(int category)
        {
            if (category >= _bench.Catalog.GroupCount) return 1;
            int count = Count(_bench.Catalog.Group(category));
            return Mathf.Max(1, (count + _slots.Length - 1) / _slots.Length);
        }

        /// <summary>Empties the shelf and fills it with a page of a category.</summary>
        public void Show(int category, int page)
        {
            foreach (GameObject item in _items) Destroy(item);
            _items.Clear();
            if (category >= _bench.Catalog.GroupCount) return;

            PieceGroup group = _bench.Catalog.Group(category);
            int count = Count(group);
            for (int slot = 0; slot < _slots.Length; slot++)
            {
                int entry = page * _slots.Length + slot;
                if (entry >= count) break;
                _items.Add(PieceItem(group.Pieces[entry], _slots[slot]));
            }
        }

        private static int Count(in PieceGroup group) => group.Pieces.Length;

        private GameObject PieceItem(short index, Transform slot)
        {
            GameObject item = Instantiate(_bench.Catalog.Prefab(index), slot);
            item.SetActive(false);
            Bounds bounds = Grabbables.LocalBounds(item);
            float scale = _itemSize / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            item.transform.SetLocalPositionAndRotation(new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale, Quaternion.identity);
            item.transform.localScale = Vector3.one * scale;
            XRGrabInteractable grab = Grabbables.Make(item, false, false);
            PieceShelfItem shelfItem = item.AddComponent<PieceShelfItem>();
            shelfItem.Init(_bench, grab, index);
            ClickTarget.Add(item).Clicked += shelfItem.Place;
            item.SetActive(true);
            return item;
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
