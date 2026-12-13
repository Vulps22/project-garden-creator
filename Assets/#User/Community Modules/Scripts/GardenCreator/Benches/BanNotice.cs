using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vulps22.Test.GardenCreator.Persistence;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// What a player banned from creating sees: every bench's controls off, and a note at the bottom of their view that
    /// stays: on the screen in desktop mode, in front of the eyes in VR.
    /// </summary>
    public class BanNotice : MonoBehaviour
    {
        private const string Message = "You have been banned from Island Creator for publishing Offensive Creations. Table Controls are disabled";

        [SerializeField] private BenchRing _ring;
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private float _vrDistance = 0.8f;
        [SerializeField] private float _vrBelow = 0.22f;

        private GameObject _note;

        private void OnEnable()
        {
            IslandDatabase.CanCreateChanged += Apply;
            Apply();
        }

        private void OnDisable() => IslandDatabase.CanCreateChanged -= Apply;

        private void Apply()
        {
            bool allowed = IslandDatabase.CanCreate;
            for (int i = 0; i < BenchRing.BenchCount; i++) _ring.Bench(i).SetControls(allowed);
            if (allowed)
            {
                if (_note != null) Destroy(_note);
                _note = null;
                return;
            }
            if (_note != null) return;
            ISomniumPlayer player = SomniumBridge.PlayersContainer?.LocalPlayer;
            _note = player != null && player.References.Body.LeftHand != null ? BuildVr() : BuildScreen();
            Logger.Info($"Apply() '{name}' — banned from creating: table controls off");
        }

        private GameObject BuildScreen()
        {
            GameObject hud = new GameObject("GardenCreator_BanNotice", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            hud.transform.SetParent(transform, false);
            Canvas canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 501;
            CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(hud.transform, false);
            box.color = new Color(0.07f, 0.1f, 0.14f, 0.82f);
            box.raycastTarget = false;
            RectTransform rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 40f);
            rect.sizeDelta = new Vector2(1100f, 90f);

            TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(rect, false);
            Style(text, 28f);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(24f, 12f);
            textRect.offsetMax = new Vector2(-24f, -12f);
            return hud;
        }

        private GameObject BuildVr()
        {
            Camera eyes = Camera.main;
            if (eyes == null)
            {
                Logger.Warn($"BuildVr() '{name}' — no main camera; the ban note is not shown");
                return null;
            }
            GameObject note = new GameObject("GardenCreator_BanNotice");
            note.transform.SetParent(eyes.transform, false);
            note.transform.localPosition = new Vector3(0f, -_vrBelow, _vrDistance);
            TextMeshPro text = note.AddComponent<TextMeshPro>();
            Style(text, 0.35f);
            text.rectTransform.sizeDelta = new Vector2(0.7f, 0.12f);
            return note;
        }

        private void Style(TMP_Text text, float size)
        {
            if (_font != null) text.font = _font;
            text.text = Message;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
        }

        private void OnValidate()
        {
            if (_ring == null) _ring = GetComponent<BenchRing>();
        }
    }
}
