using System.Collections.Generic;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>The panel beside the shelf: a button per catalog category, the shown one lit.</summary>
    public class CategoryPanel : MonoBehaviour
    {
        [SerializeField] private Bench _bench;
        [SerializeField] private CategoryButton _button;
        [SerializeField] private PanelButton _previous;
        [SerializeField] private PanelButton _next;
        [SerializeField] private int _columns = 2;
        [SerializeField] private Vector2 _spacing = new Vector2(0.24f, 0.085f);

        private readonly List<CategoryButton> _buttons = new List<CategoryButton>();
        private int _category;
        private int _page;

        /// <summary>Lights the shown category's button, and shows the page arrows a category with more than one page needs.</summary>
        public void Select(int category, int page, int pages)
        {
            _category = category;
            _page = page;
            for (int i = 0; i < _buttons.Count; i++) _buttons[i].SetLit(i == category);
            _previous.gameObject.SetActive(page > 0);
            _next.gameObject.SetActive(page < pages - 1);
        }

        /// <summary>Asks the bench to show a category's first page, for every player.</summary>
        public void Press(int category) => _bench.ShowCategory(category, 0);

        private void Awake()
        {
            _previous.Pressed += () => _bench.ShowCategory(_category, _page - 1);
            _next.Pressed += () => _bench.ShowCategory(_category, _page + 1);
            Vector3 origin = _button.transform.localPosition;
            for (int i = 0; i < _bench.Catalog.GroupCount; i++)
            {
                CategoryButton button = Instantiate(_button, _button.transform.parent);
                button.transform.localPosition = origin + new Vector3(_spacing.x * (i % _columns), 0f, -_spacing.y * (i / _columns));
                button.Init(this, i, _bench.Catalog.Group(i).Name);
                button.gameObject.SetActive(true);
                _buttons.Add(button);
            }
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
