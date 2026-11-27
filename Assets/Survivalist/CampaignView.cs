using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survivalist
{
    internal sealed class CampaignView
    {
        private static readonly Color Ink = CampaignArt.Hex("171714");
        private static readonly Color Panel = CampaignArt.Hex("37362D");
        private static readonly Color Dim = CampaignArt.Hex("C5BDAB");
        private static readonly Color White = CampaignArt.Hex("F0E6D3");
        private static readonly Color Teal = CampaignArt.Hex("9FCB9F");
        private static readonly Color Amber = CampaignArt.Hex("E7AF63");
        private static readonly Color Rust = CampaignArt.Hex("A6533C");
        private static readonly Color Edge = CampaignArt.Hex("544638");
        private static readonly Color Red = CampaignArt.Hex("FA8B75");
        private readonly CampaignGame game;
        private readonly Font font;
        private readonly RectTransform safe;
        private readonly RectTransform menu;
        private readonly RectTransform hud;
        private readonly RectTransform overlay;
        private readonly RectTransform mobileControls;
        private readonly List<RectTransform> buttonsOnScreen = new();
        private readonly Button[] missionButtons = new Button[10];
        private readonly Text[] missionNumbers = new Text[10];
        private readonly Text menuLocation;
        private readonly Text menuNote;
        private readonly Text menuMission;
        private readonly Text menuBrief;
        private readonly Text menuOrder;
        private readonly Text menuProgress;
        private readonly Button begin;
        private readonly Text beginLabel;
        private readonly Text hudRoute;
        private readonly Text hudObjective;
        private readonly Text hudHint;
        private readonly Text hudAmmo;
        private readonly Text hudHealth;
        private readonly Text hudScore;
        private readonly Text hitAward;
        private readonly Text status;
        private readonly Text interaction;
        private readonly Text tracker;
        private readonly Text overview;
        private readonly Text overlayTitle;
        private readonly Text overlaySummary;
        private readonly Button overlayPrimary;
        private readonly Text primaryLabel;
        private readonly Button overlayRetry;
        private readonly Button decoyButton;
        private readonly Image screenDamage;
        private readonly Image hitCrosshair;
        private int width;
        private int height;
        private Rect lastSafeArea;
        private Action primaryAction;
        internal bool FireHeld { get; private set; }
        internal bool UseHeld { get; private set; }

        internal CampaignView(CampaignGame game, Texture2D grain)
        {
            this.game = game;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasRoot = new GameObject("Survivalist interface", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(game.transform, false);
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.56f;
            if (!EventSystem.current)
            {
                var eventObject = new GameObject("Campaign input", typeof(EventSystem), typeof(StandaloneInputModule));
                eventObject.transform.SetParent(game.transform, false);
            }

            safe = Region(canvasRoot.transform, "Safe screen", new Vector4(0, 0, 1, 1));
            menu = Region(safe, "Campaign menu", new Vector4(0, 0, 1, 1));
            Fill(menu, new Color(0.071f, 0.062f, 0.05f, 0.25f));
            var title = Label(menu, "SURVIVALIST", new Vector4(0.041f, 0.788f, 0.57f, 0.945f), 78, White, true);
            var shade = title.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(0.068f, 0.064f, 0.055f, 0.95f);
            shade.effectDistance = new Vector2(2.5f, -3.5f);
            Paint(menu, "Title stripe", new Vector4(0.043f, 0.785f, 0.424f, 0.793f), Rust);

            var left = Region(menu, "Field orders", new Vector4(0.043f, 0.196f, 0.451f, 0.758f));
            Plate(left, grain);
            menuOrder = Label(left, "", new Vector4(0.058f, 0.82f, 0.944f, 0.967f), 18, Amber, true);
            menuMission = Label(left, "", new Vector4(0.055f, 0.638f, 0.944f, 0.846f), 42, White, true);
            Paint(left, "Briefing rule", new Vector4(0.057f, 0.622f, 0.944f, 0.627f), Edge);
            menuBrief = Label(left, "", new Vector4(0.058f, 0.28f, 0.921f, 0.577f), 24, Dim, false, TextAnchor.UpperLeft);
            begin = Click(left, "Deploy", new Vector4(0.057f, 0.079f, 0.944f, 0.233f), Amber, Ink,
                game.BeginSelected, out beginLabel, 24);

            var help = Region(menu, "Controls", new Vector4(0.043f, 0.059f, 0.451f, 0.167f));
            Fill(help, new Color(0.078f, 0.071f, 0.057f, 0.88f));
            Label(help, game.Mobile
                    ? "Left side moves  ·  Right side looks"
                    : "WASD move    Mouse aim    Click fire\nR reload    E interact    Q decoy    Esc pause",
                new Vector4(0.057f, 0.07f, 0.959f, 0.93f), 17, Dim);

            var right = Region(menu, "District board", new Vector4(0.647f, 0.059f, 0.967f, 0.758f));
            Plate(right, grain);
            menuProgress = Label(right, "", new Vector4(0.065f, 0.861f, 0.942f, 0.968f), 17, Amber, true);
            menuLocation = Label(right, "", new Vector4(0.061f, 0.738f, 0.941f, 0.874f), 37, White, true);
            menuNote = Label(right, "", new Vector4(0.066f, 0.636f, 0.934f, 0.746f), 19, Dim, false, TextAnchor.UpperLeft);
            Paint(right, "District rule", new Vector4(0.066f, 0.626f, 0.935f, 0.631f), Edge);

            for (int i = 0; i < 10; i++)
            {
                int slot = i;
                int column = i % 5;
                int row = i / 5;
                float x = 0.066f + column * 0.176f;
                float y = 0.431f - row * 0.166f;
                missionButtons[i] = Click(right, "", new Vector4(x, y, x + 0.161f, y + 0.141f),
                    Panel, White, () => game.SelectMissionSlot(slot), out missionNumbers[i], 27);
            }
            Click(right, "‹  Previous district", new Vector4(0.066f, 0.079f, 0.49f, 0.202f), Panel, Dim,
                () => game.SelectDistrict(-1), out _, 17);
            Click(right, "Next district  ›", new Vector4(0.505f, 0.079f, 0.935f, 0.202f), Panel, Dim,
                () => game.SelectDistrict(1), out _, 17);

            hud = Region(safe, "Field HUD", new Vector4(0, 0, 1, 1));
            screenDamage = Fill(Region(hud, "Damage feedback", new Vector4(0, 0, 1, 1)), Color.clear);
            var objective = Region(hud, "Objective", new Vector4(0.024f, 0.789f, 0.537f, 0.962f));
            Fill(objective, new Color(0.071f, 0.065f, 0.053f, 0.91f));
            Paint(objective, "Objective edge", new Vector4(0, 0, 0.011f, 1), Teal);
            hudRoute = Label(objective, "", new Vector4(0.038f, 0.64f, 0.97f, 0.95f), 15, Teal, true);
            hudObjective = Label(objective, "", new Vector4(0.035f, 0.27f, 0.97f, 0.66f), 25, White, true);
            hudHint = Label(objective, "", new Vector4(0.037f, 0.04f, 0.97f, 0.32f), 17, Dim);

            var loadout = Region(hud, "Loadout", new Vector4(0.747f, 0.789f, 0.927f, 0.962f));
            Fill(loadout, new Color(0.071f, 0.065f, 0.053f, 0.91f));
            hudHealth = Label(loadout, "", new Vector4(0.09f, 0.65f, 0.91f, 0.95f), 23, White, true);
            hudAmmo = Label(loadout, "", new Vector4(0.09f, 0.36f, 0.91f, 0.65f), 20, Amber, true);
            hudScore = Label(loadout, "", new Vector4(0.09f, 0.05f, 0.91f, 0.36f), 20, White, true);
            var pause = Click(hud, game.Mobile ? "Ⅱ" : "ESC", new Vector4(0.935f, 0.875f, 0.978f, 0.962f), Ink, White,
                game.Pause, out _, 25);
            buttonsOnScreen.Add((RectTransform)pause.transform);

            var cross = Region(hud, "Crosshair", new Vector4(0.5f, 0.5f, 0.5f, 0.5f), new Vector4(-12, -12, 12, 12));
            Paint(cross, "Horizontal", new Vector4(0.16f, 0.456f, 0.84f, 0.544f), White);
            Paint(cross, "Vertical", new Vector4(0.456f, 0.16f, 0.544f, 0.84f), White);
            hitCrosshair = Paint(cross, "Hit confirm", new Vector4(0.28f, 0.28f, 0.72f, 0.72f), Color.clear);
            hitCrosshair.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            tracker = Label(hud, "", new Vector4(0.5f, 0.5f, 0.5f, 0.5f), 18, Teal, true, TextAnchor.MiddleCenter);
            tracker.rectTransform.sizeDelta = new Vector2(240, 37);
            tracker.gameObject.AddComponent<Outline>().effectColor = Ink;
            hitAward = Label(hud, "", new Vector4(0.36f, 0.415f, 0.64f, 0.47f), 20, White, true, TextAnchor.MiddleCenter);
            hitAward.gameObject.AddComponent<Outline>().effectColor = Ink;
            status = Label(hud, "", new Vector4(0.24f, 0.65f, 0.76f, 0.71f), 23, Amber, true, TextAnchor.MiddleCenter);
            status.gameObject.AddComponent<Outline>().effectColor = Ink;
            interaction = Label(hud, "", new Vector4(0.24f, 0.258f, 0.76f, 0.337f), 20, White, true, TextAnchor.MiddleCenter);
            interaction.gameObject.AddComponent<Outline>().effectColor = Ink;
            overview = Label(hud, "", new Vector4(0.027f, 0.032f, 0.62f, 0.093f), 17, Dim, true);
            overview.gameObject.AddComponent<Outline>().effectColor = Ink;

            mobileControls = Region(hud, "Touch controls", new Vector4(0, 0, 1, 1));
            Label(mobileControls, "MOVE", new Vector4(0.032f, 0.123f, 0.161f, 0.179f), 16, White, true);
            Hold(mobileControls, "FIRE", new Vector4(0.852f, 0.129f, 0.969f, 0.267f), Amber,
                value => FireHeld = value);
            Hold(mobileControls, "USE", new Vector4(0.712f, 0.129f, 0.832f, 0.247f), Teal,
                value => UseHeld = value);
            TouchButton("RELOAD", new Vector4(0.829f, 0.035f, 0.969f, 0.111f), game.Reload);
            TouchButton("JUMP", new Vector4(0.711f, 0.035f, 0.815f, 0.111f), game.Jump);
            decoyButton = TouchButton("DECOY", new Vector4(0.852f, 0.285f, 0.969f, 0.36f), game.Decoy);

            overlay = Region(safe, "Pause or result", new Vector4(0, 0, 1, 1));
            Fill(overlay, new Color(0.067f, 0.061f, 0.051f, 0.88f)).raycastTarget = true;
            var choice = Region(overlay, "Mission panel", new Vector4(0.258f, 0.148f, 0.742f, 0.853f));
            Fill(choice, Ink);
            Paint(choice, "Panel edge", new Vector4(0, 0.98f, 1, 1), Rust);
            overlayTitle = Label(choice, "", new Vector4(0.08f, 0.708f, 0.92f, 0.94f), 46, White, true, TextAnchor.MiddleCenter);
            overlaySummary = Label(choice, "", new Vector4(0.1f, 0.465f, 0.9f, 0.744f), 23, Dim, false, TextAnchor.MiddleCenter);
            overlayPrimary = Click(choice, "Resume", new Vector4(0.12f, 0.327f, 0.88f, 0.461f), Amber, Ink,
                () => primaryAction?.Invoke(), out primaryLabel, 24);
            overlayRetry = Click(choice, "Restart mission", new Vector4(0.12f, 0.195f, 0.88f, 0.31f), Panel, White,
                game.Restart, out _, 21);
            Click(choice, "Mission select", new Vector4(0.12f, 0.064f, 0.88f, 0.179f), Panel, White,
                game.ReturnToMenu, out _, 21);
            Resize();
        }

        internal void Resize()
        {
            Rect bounds = Screen.safeArea;
            if (width == Screen.width && height == Screen.height && bounds == lastSafeArea) return;
            width = Screen.width;
            height = Screen.height;
            lastSafeArea = bounds;
            safe.anchorMin = new Vector2(bounds.xMin / Mathf.Max(1, width), bounds.yMin / Mathf.Max(1, height));
            safe.anchorMax = new Vector2(bounds.xMax / Mathf.Max(1, width), bounds.yMax / Mathf.Max(1, height));
        }

        internal void Menu(Mission mission, int unlocked, int completed)
        {
            menu.gameObject.SetActive(true);
            hud.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            menuLocation.text = mission.DistrictName;
            menuNote.text = CampaignCatalog.DistrictNotes[mission.District];
            menuOrder.text = $"MISSION {mission.Number:00}   /   {mission.Order.ToUpperInvariant()}";
            menuMission.text = mission.Name;
            menuBrief.text = mission.Brief;
            menuProgress.text = game.IsTestingMissions
                ? $"Testing  ·  All {CampaignCatalog.Count} missions unlocked"
                : $"{completed:00} / {CampaignCatalog.Count} missions cleared";
            begin.interactable = mission.Number <= unlocked;
            beginLabel.text = begin.interactable ? $"DEPLOY   {mission.Number:00}   ›" : "Clear the previous mission to unlock";
            for (int i = 0; i < 10; i++)
            {
                int number = mission.District * CampaignCatalog.DistrictSize + i + 1;
                bool selected = number == mission.Number;
                bool cleared = number <= completed;
                missionNumbers[i].text = $"{number:00}";
                missionNumbers[i].color = selected ? Ink : number <= unlocked ? White : Dim * 0.7f;
                missionButtons[i].targetGraphic.color = selected ? Amber : cleared ? CampaignArt.Hex("56614A") : Panel;
            }
        }

        internal void Field(Mission mission)
        {
            menu.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            mobileControls.gameObject.SetActive(game.Mobile);
            decoyButton.gameObject.SetActive(mission.Objective == ObjectiveKind.Extract);
            hudRoute.text = $"MISSION {mission.Number:00}   /   {mission.DistrictName.ToUpperInvariant()}";
            ClearTouches();
        }

        internal void ShowScore(int total, int awarded = 0, bool headshot = false)
        {
            hudScore.text = $"SCORE    {total}";
            hitAward.text = awarded == 0 ? "" : headshot ? $"HEADSHOT  +{awarded}" : $"+{awarded}";
            if (awarded == 0) return;
            hitAward.color = headshot ? Amber : White;
            hitAward.canvasRenderer.SetAlpha(1f);
            hitAward.CrossFadeAlpha(0f, 0.85f, false);
        }

        internal void UpdateField(string order, string hint, int health, int ammo, int reserve, bool reloading,
            string message, string use, string situation, float damageFlash, float hit)
        {
            hudObjective.text = order;
            hudHint.text = hint;
            hudHealth.text = $"VITALS    {health:000}";
            hudHealth.color = health <= 40 ? Red : White;
            hudAmmo.text = reloading ? "RELOADING" : $"AMMO    {ammo:00} / {reserve:00}";
            status.text = message;
            interaction.text = use;
            overview.text = situation;
            screenDamage.color = new Color(0.85f, 0.15f, 0.08f, damageFlash * 0.29f);
            hitCrosshair.color = new Color(Amber.r, Amber.g, Amber.b, hit);
        }

        internal void Track(Camera camera, Vector3 worldPosition, string label)
        {
            tracker.gameObject.SetActive(!string.IsNullOrEmpty(label));
            if (!tracker.gameObject.activeSelf) return;
            Vector3 viewport = camera.WorldToViewportPoint(worldPosition);
            if (viewport.z < 0) viewport.x = viewport.x < 0.5f ? 1f : 0f;
            Vector2 anchor = new(Mathf.Clamp(viewport.x, 0.145f, 0.86f), Mathf.Clamp(viewport.y, 0.36f, 0.73f));
            tracker.rectTransform.anchorMin = anchor;
            tracker.rectTransform.anchorMax = anchor;
            tracker.rectTransform.anchoredPosition = Vector2.zero;
            tracker.text = viewport.z < 0 ? "↶  " + label : label;
        }

        internal void Modal(string title, string summary, string primary, Action action, bool retry)
        {
            overlay.gameObject.SetActive(true);
            overlayTitle.text = title;
            overlaySummary.text = summary;
            primaryLabel.text = primary;
            primaryAction = action;
            overlayPrimary.gameObject.SetActive(action != null);
            overlayRetry.gameObject.SetActive(retry);
            ClearTouches();
        }

        internal bool IsAction(Vector2 position)
        {
            foreach (RectTransform control in buttonsOnScreen)
                if (control.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(control, position))
                    return true;
            return false;
        }

        internal void ClearTouches() => FireHeld = UseHeld = false;

        private Button TouchButton(string title, Vector4 rect, Action action)
        {
            var button = Click(mobileControls, title, rect, Ink, White, action, out _, 15);
            buttonsOnScreen.Add((RectTransform)button.transform);
            return button;
        }

        private void Hold(Transform parent, string title, Vector4 rect, Color color, Action<bool> action)
        {
            RectTransform target = Region(parent, title, rect);
            Fill(target, color).raycastTarget = true;
            Label(target, title, new Vector4(0.02f, 0.05f, 0.98f, 0.95f), 21, Ink, true, TextAnchor.MiddleCenter);
            target.gameObject.AddComponent<HoldControl>().Changed = action;
            buttonsOnScreen.Add(target);
        }

        private Button Click(Transform parent, string value, Vector4 rect, Color color, Color text,
            Action action, out Text label, int size)
        {
            var area = Region(parent, value == "" ? "Mission" : value, rect);
            var image = Fill(area, color);
            image.raycastTarget = true;
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => action());
            label = Label(area, value, new Vector4(0.05f, 0.07f, 0.95f, 0.93f), size, text, true, TextAnchor.MiddleCenter);
            return button;
        }

        private Text Label(Transform parent, string value, Vector4 rect, int size, Color color, bool strong = false,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Region(parent, string.IsNullOrEmpty(value) ? "Label" : value, rect).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size / 2);
            text.resizeTextMaxSize = size;
            text.fontStyle = strong ? FontStyle.Bold : FontStyle.Normal;
            text.supportRichText = false;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.color = color;
            text.text = value;
            return text;
        }

        private static RectTransform Region(Transform parent, string name, Vector4 anchors, Vector4 offsets = default)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(anchors.x, anchors.y);
            rect.anchorMax = new Vector2(anchors.z, anchors.w);
            rect.offsetMin = new Vector2(offsets.x, offsets.y);
            rect.offsetMax = new Vector2(offsets.z, offsets.w);
            return rect;
        }

        private static Image Paint(Transform parent, string name, Vector4 rect, Color color) =>
            Fill(Region(parent, name, rect), color);

        private static void Plate(RectTransform rect, Texture2D grain)
        {
            Fill(rect, new Color(0.104f, 0.09f, 0.07f, 0.91f));
            var weathering = Region(rect, "Weathered surface", new Vector4(0, 0, 1, 1)).gameObject.AddComponent<RawImage>();
            weathering.texture = grain;
            weathering.color = new Color(0.27f, 0.22f, 0.16f, 0.22f);
            weathering.uvRect = new Rect(0, 0, 1.48f, 1.2f);
            weathering.raycastTarget = false;
            Paint(rect, "Metal edge", new Vector4(0, 0.988f, 1, 1), Edge);
            Paint(rect, "Metal edge", new Vector4(0, 0, 1, 0.006f), Edge);
        }

        private static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }

    internal sealed class HoldControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        internal Action<bool> Changed;
        private int owner = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (owner != int.MinValue) return;
            owner = eventData.pointerId;
            Changed?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != owner) return;
            owner = int.MinValue;
            Changed?.Invoke(false);
        }

        private void OnDisable()
        {
            owner = int.MinValue;
            Changed?.Invoke(false);
        }
    }
}
