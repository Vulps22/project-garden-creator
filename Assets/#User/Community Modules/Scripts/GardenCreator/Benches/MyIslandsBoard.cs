using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Vulps22.Test.GardenCreator.Persistence;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>View My Islands: a board above the control panel, shown only to the player who opened it, listing their newest islands, draft or published, with Load and Delete.</summary>
    public class MyIslandsBoard : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] _lines;
        [SerializeField] private PanelButton[] _deletes;
        [SerializeField] private PanelButton[] _loads;
        [SerializeField] private ControlPanel _panel;
        [SerializeField] private TMP_Text _empty;

        private readonly List<IslandRow> _shown = new List<IslandRow>();

        /// <summary>Opens or closes the board for this player.</summary>
        public void Toggle()
        {
            bool open = !gameObject.activeSelf;
            gameObject.SetActive(open);
            if (open) Refresh();
        }

        private void Awake()
        {
            for (int i = 0; i < _deletes.Length; i++)
            {
                int row = i;
                _deletes[i].Pressed += () => Delete(row);
                _loads[i].Pressed += () => Load(row);
            }
            gameObject.SetActive(false);
        }

        private void OnEnable() => IslandDatabase.IslandsChanged += Refresh;

        private void OnDisable() => IslandDatabase.IslandsChanged -= Refresh;

        private void Refresh()
        {
            _shown.Clear();
            List<IslandRow> mine = IslandDatabase.MyIslands();
            for (int i = 0; i < _lines.Length && i < mine.Count; i++) _shown.Add(mine[i]);
            for (int i = 0; i < _lines.Length; i++)
            {
                bool used = i < _shown.Count;
                _lines[i].gameObject.SetActive(used);
                _deletes[i].gameObject.SetActive(used);
                _loads[i].gameObject.SetActive(used);
                if (used) _lines[i].text = $"#{_shown[i].Id}  {(_shown[i].Published ? "Published" : "Draft")}  {_shown[i].Category}  {_shown[i].PieceCount} pieces  {_shown[i].CreatedAt:d MMM}";
            }
            _empty.text = !IslandDatabase.IsConnected ? "Not connected to the database" : _shown.Count == 0 ? "No islands yet" : mine.Count > _shown.Count ? $"Newest {_shown.Count} of {mine.Count}" : string.Empty;
        }

        private void Load(int row)
        {
            if (row >= _shown.Count) return;
            _panel.Load(_shown[row]);
            gameObject.SetActive(false);
        }

        private void Delete(int row)
        {
            if (row >= _shown.Count) return;
            ulong id = _shown[row].Id;
            _lines[row].text = $"#{id}  deleting…";
            IslandDatabase.Delete(id, (deleted, why) =>
            {
                Logger.Info($"Delete() '{name}' — island #{id} {(deleted ? "deleted" : "not deleted: " + why)}");
                if (!deleted && row < _lines.Length) _lines[row].text = $"#{id}  not deleted: {why}";
            });
        }
    }
}
