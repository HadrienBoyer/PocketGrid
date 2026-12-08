#if UNITY_EDITOR
using System;
using PocketGrid.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Built-in clickable Interactive Guide window for PocketGrid Lite.
    /// Junior devs can jump straight to any 30-second recipe from a tooltip or '?' button.
    /// </summary>
    public sealed class PocketGridGuideWindow : EditorWindow
    {
        private string activeGuideId = "first-room";
        private VisualElement guideListHost;
        private VisualElement guideContentHost;

        [MenuItem("Tools/PocketGrid/Interactive Guide", false, 50)]
        public static void Open() => OpenTopic("first-room");

        public static void OpenTopic(string guideId)
        {
            var win = GetWindow<PocketGridGuideWindow>();
            win.titleContent = new GUIContent("PocketGrid Guide", StudioBrand.Mark);
            win.minSize = new Vector2(560, 420);
            win.activeGuideId = string.IsNullOrEmpty(guideId) ? "first-room" : guideId;
            win.RebuildContent();
            win.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            var header = StudioBrand.Header("PocketGrid Interactive Guide", "LEARN BY DOING  ·  30-SECOND RECIPES");
            root.Add(header);

            var split = new TwoPaneSplitView(0, 210f, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1;

            guideListHost = new ScrollView();
            guideListHost.style.paddingTop = 10;
            guideListHost.style.paddingLeft = 10;
            guideListHost.style.paddingRight = 10;
            guideListHost.style.backgroundColor = new Color(0.09f, 0.125f, 0.11f);

            guideContentHost = new ScrollView();
            guideContentHost.style.paddingTop = 14;
            guideContentHost.style.paddingLeft = 18;
            guideContentHost.style.paddingRight = 18;

            split.Add(guideListHost);
            split.Add(guideContentHost);
            root.Add(split);

            RebuildContent();
        }

        private void RebuildContent()
        {
            if (guideListHost == null || guideContentHost == null) return;
            guideListHost.Clear();
            guideContentHost.Clear();

            guideListHost.Add(StudioBrand.Label("QUICK GUIDES", "pg-palette-group-title", StudioBrand.Mono));
            foreach (var g in BlockHelpCatalog.Guides)
            {
                var captured = g;
                var btn = StudioBrand.Button(captured.Title, () =>
                {
                    activeGuideId = captured.Id;
                    RebuildContent();
                }, primary: captured.Id == activeGuideId);
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                btn.style.marginBottom = 6;
                guideListHost.Add(btn);
            }

            guideListHost.Add(StudioBrand.Label("BLOCK REFERENCE", "pg-palette-group-title", StudioBrand.Mono));
            foreach (HotspotKind kind in Enum.GetValues(typeof(HotspotKind)))
            {
                var tip = BlockHelpCatalog.ForKind(kind);
                string key = "kind:" + kind;
                var btn = StudioBrand.Button(PocketGridVocabulary.KindLabel(kind) + " Block", () =>
                {
                    activeGuideId = key;
                    RebuildContent();
                }, primary: activeGuideId == key);
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                btn.style.marginBottom = 4;
                guideListHost.Add(btn);
            }

            if (activeGuideId.StartsWith("kind:") && Enum.TryParse(activeGuideId.Substring(5), out HotspotKind parsedKind))
            {
                RenderBlockTip(BlockHelpCatalog.ForKind(parsedKind));
            }
            else
            {
                RenderMicroGuide(BlockHelpCatalog.FindGuide(activeGuideId));
            }
        }

        private void RenderMicroGuide(BlockHelpCatalog.MicroGuide guide)
        {
            guideContentHost.Add(StudioBrand.Label(guide.Title, "pg-hub-heading", StudioBrand.Heading));
            guideContentHost.Add(StudioBrand.Label(guide.Subtitle, "pg-hub-sub"));

            for (int i = 0; i < guide.Steps.Length; i++)
            {
                var card = new VisualElement();
                card.AddToClassList("pg-card");
                card.Add(StudioBrand.Label($"STEP {i + 1}", "pg-tooltip-badge", StudioBrand.Mono));
                card.Add(StudioBrand.Label(guide.Steps[i], "pg-help-body"));
                guideContentHost.Add(card);
            }

            var actions = new VisualElement();
            actions.AddToClassList("ttgs-row");
            actions.style.marginTop = 8;
            actions.Add(StudioBrand.Button("Open Cartridge Hub", PocketGridStudioWindow.OpenHub, true));
            actions.Add(StudioBrand.Button("Open Map Blockout", PocketGridStudioWindow.OpenMap));
            guideContentHost.Add(actions);
        }

        private void RenderBlockTip(BlockHelpCatalog.BlockTip tip)
        {
            guideContentHost.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            guideContentHost.Add(StudioBrand.Label(tip.Title, "pg-hub-heading", StudioBrand.Heading));
            guideContentHost.Add(StudioBrand.Label(tip.ShortSummary, "pg-hub-sub"));

            var howCard = new VisualElement();
            howCard.AddToClassList("pg-card");
            howCard.Add(StudioBrand.Label("How to use it", "pg-card-title", StudioBrand.Heading));
            howCard.Add(StudioBrand.Label(tip.HowToUse, "pg-help-body"));
            guideContentHost.Add(howCard);

            var proCard = new VisualElement();
            proCard.AddToClassList("pg-card");
            proCard.Add(StudioBrand.Label("PocketGrid Tip", "pg-card-title", StudioBrand.Heading));
            proCard.Add(StudioBrand.Label(tip.ProTip, "pg-help-body"));
            guideContentHost.Add(proCard);
        }
    }

    /// <summary>
    /// Floating rich tooltip popover for PocketGrid Block tiles.
    /// </summary>
    public sealed class RichTooltipOverlay : VisualElement
    {
        private readonly Label badge;
        private readonly Label title;
        private readonly Label body;
        private readonly Label hint;

        public RichTooltipOverlay()
        {
            AddToClassList("pg-rich-tooltip");
            pickingMode = PickingMode.Ignore;
            style.display = DisplayStyle.None;

            badge = StudioBrand.Label("", "pg-tooltip-badge", StudioBrand.Mono);
            badge.pickingMode = PickingMode.Ignore;
            Add(badge);

            title = StudioBrand.Label("", "pg-tooltip-title", StudioBrand.Heading);
            title.pickingMode = PickingMode.Ignore;
            Add(title);

            body = StudioBrand.Label("", "pg-tooltip-body");
            body.pickingMode = PickingMode.Ignore;
            Add(body);

            hint = StudioBrand.Label("Click to paint  ·  Right-click for 30s guide", "pg-tooltip-hint", StudioBrand.Mono);
            hint.pickingMode = PickingMode.Ignore;
            Add(hint);
        }

        public void Show(HotspotDefinition def, Vector2 rootPosition, Rect rootBounds)
        {
            if (def == null) { Hide(); return; }
            var tip = BlockHelpCatalog.ForDefinition(def);
            badge.text = tip.RoleBadge;
            title.text = tip.Title;
            body.text = tip.ShortSummary;

            float x = Mathf.Clamp(rootPosition.x + 18f, 8f, Mathf.Max(8f, rootBounds.width - 285f));
            float y = Mathf.Clamp(rootPosition.y - 20f, 54f, Mathf.Max(54f, rootBounds.height - 150f));
            style.left = x;
            style.top = y;
            style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            style.display = DisplayStyle.None;
        }
    }

    internal static class PocketGridStyleUtility
    {
        internal static void Apply(VisualElement root)
        {
            StudioBrand.Apply(root);
            root.AddToClassList("pg-window");
            string sheetPath = (StudioBrand.Package?.assetPath ?? "Packages/com.tappytale.pocketgrid")
                + "/Editor/PocketGrid/PocketGridBrand.uss";
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(sheetPath);
            if (sheet != null && !root.styleSheets.Contains(sheet))
                root.styleSheets.Add(sheet);
        }
    }
}
#endif
