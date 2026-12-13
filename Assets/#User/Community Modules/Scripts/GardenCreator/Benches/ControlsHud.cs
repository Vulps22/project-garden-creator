using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// A desktop player's key guide for the selected piece: a dark box at the middle of the screen's left edge, listing
    /// what the keys do in the panel's mode. Built like Grow a Garden's desktop HUD; never shown in VR.
    /// </summary>
    public class ControlsHud : MonoBehaviour
    {
        private const float Width = 430f;
        private const float Margin = 28f;

        [SerializeField] private TMP_FontAsset _font;

        private GameObject _hud;
        private RectTransform _box;
        private TMP_Text _text;

        /// <summary>Shows the keys for a mode; a socket has no Scale.</summary>
        public void Show(GizmoMode mode, bool scalable)
        {
            if (!IsDesktop()) return;
            if (_hud == null) Build();
            string text = Describe(mode, scalable);
            _text.text = text;
            float height = _text.GetPreferredValues(text, Width - 2f * Margin, 0f).y;
            _box.sizeDelta = new Vector2(Width, height + 2f * Margin);
            _hud.SetActive(true);
        }

        public void Hide()
        {
            if (_hud != null) _hud.SetActive(false);
        }

        private static bool IsDesktop()
        {
            ISomniumPlayer player = SomniumBridge.PlayersContainer?.LocalPlayer;
            return player == null || player.References.Body.LeftHand == null;
        }

        private static string Describe(GizmoMode mode, bool scalable)
        {
            string axes = mode == GizmoMode.Rotate ? "turn about" : mode == GizmoMode.Scale ? "stretch along" : "move along";
            string name = mode == GizmoMode.Magnetise ? "Magnetise" : mode.ToString();
            string text = $"<b><size=125%>{name}</size></b>\n\nLeft / Right  {axes} X\nUp / Down  {axes} Y\nShift + Up / Down  {axes} Z\n";
            if (mode == GizmoMode.Scale) text += "Ctrl + arrows  all sides evenly\n";
            if (mode == GizmoMode.Magnetise) text += "Let go: snaps onto the rock below\n";
            text += "\nTap: a small step\nHold: faster and faster\n\nBackspace  delete the piece\nClone  copy it beside itself\nDone  deselect";
            if (!scalable) text += "\n\nSockets keep their size";
            return text;
        }

        private void Build()
        {
            _hud = new GameObject("GardenCreator_ControlsHud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _hud.transform.SetParent(transform, false);
            Canvas canvas = _hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = _hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(_hud.transform, false);
            box.color = new Color(0.07f, 0.1f, 0.14f, 0.75f);
            box.raycastTarget = false;
            _box = box.rectTransform;
            _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0f, 0.5f);
            _box.anchoredPosition = new Vector2(Margin, 0f);

            TextMeshProUGUI label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(_box, false);
            if (_font != null) label.font = _font;
            label.fontSize = 26f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(Margin, Margin);
            rect.offsetMax = new Vector2(-Margin, -Margin);
            _text = label;
        }
    }
}
