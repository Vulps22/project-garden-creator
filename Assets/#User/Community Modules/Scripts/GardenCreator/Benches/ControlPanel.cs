using System;
using TMPro;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;
using Vulps22.Test.GardenCreator.Persistence;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// The bench's control panel: Publish, Save, View My Islands and Clear Table, and a status line. A destructive step
    /// (clearing, or loading over pieces) asks first and waits for the answer. It never drives building.
    /// </summary>
    public class ControlPanel : MonoBehaviour
    {
        [SerializeField] private Bench _bench;
        [SerializeField] private PanelButton _publish;
        [SerializeField] private PanelButton _save;
        [SerializeField] private PanelButton _myIslands;
        [SerializeField] private PanelButton _clearTable;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private MyIslandsBoard _board;
        [SerializeField] private PanelButton _confirm;
        [SerializeField] private TMP_Text _confirmLabel;
        [SerializeField] private PanelButton _cancel;

        private bool _busy;
        private Action _onConfirm;

        /// <summary>Loads one of this player's islands onto the table, asking first when the table has something on it.</summary>
        public void Load(IslandRow island)
        {
            if (!Enum.TryParse(island.Category, true, out IslandCategory category))
            {
                _status.text = $"Cannot load #{island.Id}: unknown category '{island.Category}'";
                return;
            }
            void load()
            {
                _bench.LoadIsland(island.Id, category, island.Definition);
                _status.text = $"Loaded #{island.Id} ({(island.Published ? "published" : "draft")})";
            }
            if (_bench.Category == null && _bench.Pieces.Count == 0) load();
            else Ask("Replace what's on the table?", "Yes, replace it", load);
        }

        private void Awake()
        {
            _publish.Pressed += Publish;
            _save.Pressed += Save;
            _myIslands.Pressed += _board.Toggle;
            _clearTable.Pressed += () => Ask("Clear the table?", "Yes, clear the table", _bench.ClearTable);
            _confirm.Pressed += () =>
            {
                Action confirmed = _onConfirm;
                Answer();
                confirmed?.Invoke();
            };
            _cancel.Pressed += Answer;
            Answer();
        }

        /// <summary>Swaps the panel's buttons for a yes and a Cancel; it waits for an answer.</summary>
        private void Ask(string question, string yes, Action onConfirm)
        {
            _onConfirm = onConfirm;
            SetAsking(true);
            _confirmLabel.text = yes;
            _status.text = question;
        }

        private void Answer()
        {
            _onConfirm = null;
            SetAsking(false);
            _status.text = string.Empty;
        }

        private void SetAsking(bool asking)
        {
            _publish.gameObject.SetActive(!asking);
            _save.gameObject.SetActive(!asking);
            _myIslands.gameObject.SetActive(!asking);
            _clearTable.gameObject.SetActive(!asking);
            _confirm.gameObject.SetActive(asking);
            _cancel.gameObject.SetActive(asking);
        }

        private bool TryDefinition(out IslandCategory category, out string definition)
        {
            definition = null;
            category = default;
            if (_bench.Category is not IslandCategory chosen || (_bench.PieceCount == 0 && _bench.Sockets.Count == 0))
            {
                _status.text = "Nothing to save";
                return false;
            }
            category = chosen;
            definition = IslandDefinition.Write(_bench.Catalog, _bench.Pieces, _bench.Sockets);
            return true;
        }

        private void Save()
        {
            if (_busy || !TryDefinition(out IslandCategory category, out string definition)) return;
            ulong held = _bench.HeldIslandId;
            _busy = true;
            _status.text = "Saving…";
            IslandDatabase.Save(held, IslandDefinition.CategoryName(category), definition, (saved, why) =>
            {
                _busy = false;
                ulong id = saved ? IslandDatabase.FindSaved(definition) : 0;
                if (id != 0) _bench.Hold(id);
                _status.text = saved ? $"Saved as draft #{id}" : $"Not saved: {why}";
                Logger.Info($"Save() '{_bench.name}' — {(saved ? $"saved as #{id}" : "refused: " + why)} (held #{held}), {category}, {definition.Length} chars");
            });
        }

        private void Publish()
        {
            if (_busy) return;
            ulong held = _bench.HeldIslandId;
            if (held == 0)
            {
                _status.text = "Load an island first";
                return;
            }
            if (!TryDefinition(out IslandCategory category, out string definition)) return;
            int crossing = 0;
            foreach (BenchPiece piece in _bench.Pieces) if (piece.CrossesBox) crossing++;
            if (crossing > 0)
            {
                _status.text = crossing == 1 ? "Not published: a piece sticks out of the box (red)" : $"Not published: {crossing} pieces stick out of the box (red)";
                Logger.Info($"Publish() '{_bench.name}' — refused: {crossing} pieces cross the box (held #{held}), {category}");
                return;
            }
            _busy = true;
            _status.text = "Checking the rock…";
            StartCoroutine(RockVolume.Measure(_bench, volume =>
            {
                long required = RockVolume.Required(category);
                if (volume < required)
                {
                    _busy = false;
                    _status.text = $"Not published: {volume:N0} of {required:N0} m³ rock ({RockVolume.RequiredShare:P0} of the box)";
                    Logger.Info($"Publish() '{_bench.name}' — refused: {volume} of {required} m3 rock (held #{held}), {category}");
                    return;
                }
                SendPublish(held, category, definition, volume);
            }));
        }

        private void SendPublish(ulong held, IslandCategory category, string definition, long volume)
        {
            _status.text = "Publishing…";
            IslandDatabase.PublishDraft(held, IslandDefinition.CategoryName(category), definition, (published, why) =>
            {
                _busy = false;
                ulong id = published ? IslandDatabase.FindSaved(definition) : 0;
                if (id != 0) _bench.Hold(id);
                _status.text = published ? $"Published #{id}: in the next new Grow a Garden instance" : $"Not published: {why}";
                Logger.Info($"Publish() '{_bench.name}' — {(published ? $"published #{id}" : "refused: " + why)} (held #{held}), {category}, {definition.Length} chars, {volume} m3 rock");
            });
        }

        private void OnValidate()
        {
            if (_bench == null) _bench = GetComponentInParent<Bench>();
        }
    }
}
