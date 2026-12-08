#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Beginner-first quality-of-life & safety preferences for PocketGrid Studio.
    /// Persisted in EditorPrefs so settings survive Unity restarts.
    /// </summary>
    public static class PocketGridPreferences
    {
        private const string Prefix = "PocketGrid.Lite.Prefs.";

        private const string KeyHideAdvancedInspector = Prefix + "HideAdvancedInspector";
        private const string KeyShowPlainEnglishHints = Prefix + "ShowPlainEnglishHints";
        private const string KeyShowRichHoverTooltips = Prefix + "ShowRichHoverTooltips";
        private const string KeyConfirmDestructive = Prefix + "ConfirmDestructiveActions";
        private const string KeyAutoStartTutorial = Prefix + "AutoStartTutorial";
        private const string KeyTutorialCompleted = Prefix + "TutorialCompleted.v1";

        /// <summary>
        /// YES (true) by default! Hides Unity's raw Advanced Inspector so beginners
        /// cannot accidentally break their game by changing an unknown internal parameter.
        /// </summary>
        public static bool HideAdvancedInspector
        {
            get => EditorPrefs.GetBool(KeyHideAdvancedInspector, true);
            set => EditorPrefs.SetBool(KeyHideAdvancedInspector, value);
        }

        /// <summary>
        /// Shows plain-English explanations under game-engine terms (Prefab, Key ID, Juice, etc.).
        /// </summary>
        public static bool ShowPlainEnglishHints
        {
            get => EditorPrefs.GetBool(KeyShowPlainEnglishHints, true);
            set => EditorPrefs.SetBool(KeyShowPlainEnglishHints, value);
        }

        /// <summary>
        /// Shows the big floating tooltip card when hovering Block tiles in 1. Map.
        /// </summary>
        public static bool ShowRichHoverTooltips
        {
            get => EditorPrefs.GetBool(KeyShowRichHoverTooltips, true);
            set => EditorPrefs.SetBool(KeyShowRichHoverTooltips, value);
        }

        /// <summary>
        /// Asks for confirmation before resetting/rebuilding starter demos or destructive actions.
        /// </summary>
        public static bool ConfirmDestructiveActions
        {
            get => EditorPrefs.GetBool(KeyConfirmDestructive, true);
            set => EditorPrefs.SetBool(KeyConfirmDestructive, value);
        }

        /// <summary>
        /// Automatically starts the big-arrow beginner walkthrough on first arrival.
        /// </summary>
        public static bool AutoStartTutorialOnFirstOpen
        {
            get => EditorPrefs.GetBool(KeyAutoStartTutorial, true);
            set => EditorPrefs.SetBool(KeyAutoStartTutorial, value);
        }

        /// <summary>
        /// Tracks whether the user has finished or skipped the first-time walkthrough.
        /// </summary>
        public static bool TutorialCompleted
        {
            get => EditorPrefs.GetBool(KeyTutorialCompleted, false);
            set => EditorPrefs.SetBool(KeyTutorialCompleted, value);
        }

        public static void ResetAllToBeginnerDefaults()
        {
            HideAdvancedInspector = true;
            ShowPlainEnglishHints = true;
            ShowRichHoverTooltips = true;
            ConfirmDestructiveActions = true;
            AutoStartTutorialOnFirstOpen = true;
        }

        /// <summary>
        /// Builds the reusable Beginner Settings & Safety UI panel.
        /// </summary>
        public static VisualElement BuildSettingsContent(Action onSettingsChanged, Action onReplayTour)
        {
            var container = new VisualElement();

            container.Add(StudioBrand.Label("Beginner Safety & Quality of Life", "pg-hub-heading", StudioBrand.Heading));
            container.Add(StudioBrand.Label(
                "New to Unity or game engines? Keep these safety rails ON — they protect your game from accidental breaks and translate Unity jargon into plain English.",
                "pg-hub-sub"));

            // Safety Lock Card (highlighted)
            var safetyCard = new VisualElement();
            safetyCard.AddToClassList("pg-card");
            safetyCard.AddToClassList("pg-safety-card");

            safetyCard.Add(StudioBrand.Label("BEGINNER SAFETY LOCK  ·  RECOMMENDED", "pg-tooltip-badge", StudioBrand.Mono));
            safetyCard.Add(StudioBrand.Label("Protect My Game From Raw Unity Parameters", "pg-card-title", StudioBrand.Heading));

            var hideAdvToggle = new Toggle("DO NOT let me look for Advanced Inspector (YES by default)")
            {
                value = HideAdvancedInspector,
                tooltip = "Keeps Unity's raw ScriptableObject Inspector hidden in 2. Blocks & Rules."
            };
            hideAdvToggle.AddToClassList("pg-setting-toggle");
            hideAdvToggle.RegisterValueChangedCallback(evt =>
            {
                if (!evt.newValue && ConfirmDestructiveActions)
                {
                    bool allow = EditorUtility.DisplayDialog(
                        "Unlock Advanced Unity Inspector?",
                        "Heads up! The Advanced Inspector exposes internal Unity parameters that CAN BREAK YOUR GAME if you do not know the exact parameter you are updating.\n\n" +
                        "You can always turn this safety lock back ON anytime. Unlock it anyway?",
                        "Yes, I know what I'm doing",
                        "Keep it safely hidden");
                    if (!allow)
                    {
                        hideAdvToggle.SetValueWithoutNotify(true);
                        return;
                    }
                }
                HideAdvancedInspector = evt.newValue;
                onSettingsChanged?.Invoke();
            });
            safetyCard.Add(hideAdvToggle);

            safetyCard.Add(StudioBrand.Label(
                "Why YES by default? Unity's raw Advanced Inspector shows low-level engine IDs and asset links. " +
                "IT CAN BREAK THE GAME if you do not know what exact parameter you are updating! " +
                "Everything you need for fun games is already safely exposed in 2. Blocks & Rules.",
                "pg-safety-note"));

            container.Add(safetyCard);

            // Quality of Life Card
            var qolCard = new VisualElement();
            qolCard.AddToClassList("pg-card");
            qolCard.Add(StudioBrand.Label("Comfort & Learning Aids", "pg-card-title", StudioBrand.Heading));

            AddToggleRow(
                qolCard,
                "Show plain-English hints under technical terms",
                "Adds friendly mini-explanations under words like Prefab, Key ID, Juice, and Grid Size.",
                ShowPlainEnglishHints,
                v => { ShowPlainEnglishHints = v; onSettingsChanged?.Invoke(); });

            AddToggleRow(
                qolCard,
                "Show big hover tooltips on Block tiles",
                "Displays the rich info card whenever your mouse hovers a Block in 1. Map.",
                ShowRichHoverTooltips,
                v => { ShowRichHoverTooltips = v; onSettingsChanged?.Invoke(); });

            AddToggleRow(
                qolCard,
                "Ask before resetting demos or unlocking safety locks",
                "Shows a confirmation popup before actions that could overwrite your changes.",
                ConfirmDestructiveActions,
                v => { ConfirmDestructiveActions = v; onSettingsChanged?.Invoke(); });

            AddToggleRow(
                qolCard,
                "Auto-launch the Beginner Walkthrough on first arrival",
                "Starts the big arrows & tooltips tour the first time you open PocketGrid Studio.",
                AutoStartTutorialOnFirstOpen,
                v => { AutoStartTutorialOnFirstOpen = v; onSettingsChanged?.Invoke(); });

            container.Add(qolCard);

            // Quick actions card
            var actionsCard = new VisualElement();
            actionsCard.AddToClassList("pg-card");
            actionsCard.Add(StudioBrand.Label("Walkthrough & Reset", "pg-card-title", StudioBrand.Heading));

            var btnRow = new VisualElement();
            btnRow.AddToClassList("ttgs-row");

            var tourBtn = StudioBrand.Button("Replay Big-Arrow Beginner Tour", () =>
            {
                TutorialCompleted = false;
                onReplayTour?.Invoke();
            }, true, "Start the step-by-step interactive arrow tutorial from Step 1");
            btnRow.Add(tourBtn);

            var resetBtn = StudioBrand.Button("Reset to Safe Beginner Defaults", () =>
            {
                ResetAllToBeginnerDefaults();
                onSettingsChanged?.Invoke();
            }, false, "Restores all safety locks and beginner hints back to ON");
            btnRow.Add(resetBtn);

            actionsCard.Add(btnRow);
            container.Add(actionsCard);

            // Always show Support & Contacts right inside Settings too!
            container.Add(PocketGridSupport.BuildSupportBannerCard());

            return container;
        }

        private static void AddToggleRow(
            VisualElement parent,
            string label,
            string description,
            bool initial,
            Action<bool> onChanged)
        {
            var wrap = new VisualElement();
            wrap.style.marginBottom = 8;

            var toggle = new Toggle(label) { value = initial };
            toggle.AddToClassList("pg-setting-toggle");
            toggle.RegisterValueChangedCallback(evt => onChanged?.Invoke(evt.newValue));
            wrap.Add(toggle);

            if (!string.IsNullOrEmpty(description))
            {
                wrap.Add(StudioBrand.Label(description, "pg-beginner-hint"));
            }

            parent.Add(wrap);
        }
    }

    /// <summary>
    /// Standalone window for Beginner Settings & Safety (also embedded inside PocketGrid Studio).
    /// </summary>
    public sealed class PocketGridSettingsWindow : EditorWindow
    {
        [MenuItem("Tools/PocketGrid/Beginner Settings & Safety", false, 40)]
        public static void Open()
        {
            var win = GetWindow<PocketGridSettingsWindow>();
            win.titleContent = new GUIContent("PocketGrid Settings", StudioBrand.Mark);
            win.minSize = new Vector2(540, 480);
            win.Rebuild();
            win.Show();
        }

        public void CreateGUI() => Rebuild();

        private void Rebuild()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(StudioBrand.Header("Beginner Settings & Safety", "POCKETGRID LITE  ·  SAFE BY DEFAULT"));

            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            scroll.Add(PocketGridPreferences.BuildSettingsContent(
                onSettingsChanged: () =>
                {
                    Rebuild();
                    PocketGridStudioWindow.NotifyPreferencesChanged();
                },
                onReplayTour: () =>
                {
                    PocketGridStudioWindow.StartBeginnerTour();
                }));
            root.Add(scroll);
        }
    }
}
#endif
