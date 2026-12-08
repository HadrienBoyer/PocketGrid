#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using PocketGrid.Data;
using PocketGrid.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Shared colorful UI Toolkit building blocks for PocketGrid's beginner-friendly Unity Inspectors:
    /// colored category banners, foldout cards with hover tooltips, advice panels, styled tables,
    /// and direct 3D/2D/Audio visual previews!
    /// </summary>
    internal static class PocketGridInspectorUI
    {
        public static readonly Color AccentMandarin = new Color(0.95f, 0.42f, 0.25f);
        public static readonly Color AccentEmerald = new Color(0.24f, 0.80f, 0.48f);
        public static readonly Color AccentSky = new Color(0.26f, 0.68f, 0.98f);
        public static readonly Color AccentGold = new Color(0.98f, 0.78f, 0.24f);
        public static readonly Color AccentPurple = new Color(0.72f, 0.42f, 0.96f);
        public static readonly Color AccentCyan = new Color(0.22f, 0.86f, 0.92f);

        public static VisualElement CreateRoot()
        {
            var root = new VisualElement();
            PocketGridStyleUtility.Apply(root);
            root.AddToClassList("pg-insp-root");
            return root;
        }

        public static VisualElement HeaderBanner(string badge, string title, string subtitle, Color accent, Texture icon = null)
        {
            var banner = new VisualElement();
            banner.AddToClassList("pg-insp-banner");
            banner.style.borderLeftColor = accent;

            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.alignItems = Align.Center;
            topRow.style.marginBottom = 4;

            if (icon != null)
            {
                var img = new Image { image = icon, scaleMode = ScaleMode.ScaleToFit };
                img.style.width = 24;
                img.style.height = 24;
                img.style.marginRight = 8;
                topRow.Add(img);
            }

            var badgeLbl = StudioBrand.Label(badge, "pg-insp-badge", StudioBrand.Mono);
            badgeLbl.style.backgroundColor = new Color(accent.r * 0.35f, accent.g * 0.35f, accent.b * 0.35f, 1f);
            badgeLbl.style.color = Color.Lerp(accent, Color.white, 0.65f);
            topRow.Add(badgeLbl);
            banner.Add(topRow);

            banner.Add(StudioBrand.Label(title, "pg-insp-title", StudioBrand.Heading));
            if (!string.IsNullOrEmpty(subtitle))
                banner.Add(StudioBrand.Label(subtitle, "pg-insp-sub"));

            return banner;
        }

        public static Foldout ColoredFoldout(string title, string hoverTooltip, Color accent, bool openByDefault = true)
        {
            var card = new Foldout
            {
                text = title,
                value = openByDefault,
                tooltip = hoverTooltip
            };
            card.AddToClassList("pg-insp-foldout");
            card.style.borderLeftColor = accent;

            // Ensure hovering the toggle header shows the plain-English explanation tooltip!
            var toggle = card.Q<Toggle>();
            if (toggle != null && !string.IsNullOrEmpty(hoverTooltip))
            {
                toggle.tooltip = hoverTooltip;
            }
            return card;
        }

        public static VisualElement TipPanel(string title, string body, Color accent)
        {
            var box = new VisualElement();
            box.AddToClassList("pg-insp-tip");
            box.style.borderLeftColor = accent;
            box.Add(StudioBrand.Label(title, "pg-insp-tip-title", StudioBrand.Mono));
            box.Add(StudioBrand.Label(body, "pg-insp-tip-body"));
            return box;
        }

        public static VisualElement BuildTable(string[] headers, IReadOnlyList<string[]> rows, Color accent)
        {
            var table = new VisualElement();
            table.AddToClassList("pg-insp-table");

            var headRow = new VisualElement();
            headRow.AddToClassList("pg-insp-table-head");
            headRow.style.borderBottomColor = accent;

            for (int c = 0; c < headers.Length; c++)
            {
                var cell = StudioBrand.Label(headers[c], "pg-insp-table-head-cell", StudioBrand.Mono);
                cell.style.flexBasis = Length.Percent(100f / headers.Length);
                headRow.Add(cell);
            }
            table.Add(headRow);

            if (rows == null || rows.Count == 0)
            {
                var empty = StudioBrand.Label("No entries yet.", "pg-insp-table-cell");
                empty.style.paddingLeft = 8;
                empty.style.paddingTop = 6;
                empty.style.paddingBottom = 6;
                table.Add(empty);
                return table;
            }

            for (int r = 0; r < rows.Count; r++)
            {
                var rowEl = new VisualElement();
                rowEl.AddToClassList("pg-insp-table-row");
                if (r % 2 == 1) rowEl.AddToClassList("pg-insp-table-row-alt");

                string[] cols = rows[r];
                for (int c = 0; c < headers.Length; c++)
                {
                    string val = c < cols.Length ? cols[c] : "—";
                    var cell = StudioBrand.Label(val, "pg-insp-table-cell");
                    cell.style.flexBasis = Length.Percent(100f / headers.Length);
                    if (val.StartsWith("✓")) cell.style.color = new Color(0.55f, 0.96f, 0.68f);
                    else if (val.StartsWith("!")) cell.style.color = new Color(1f, 0.72f, 0.36f);
                    rowEl.Add(cell);
                }
                table.Add(rowEl);
            }

            return table;
        }

        public static PropertyField BindProp(SerializedObject so, string propName, string label = null, string tooltip = null)
        {
            var prop = so.FindProperty(propName);
            if (prop == null) return null;
            var field = string.IsNullOrEmpty(label) ? new PropertyField(prop) : new PropertyField(prop, label);
            if (!string.IsNullOrEmpty(tooltip)) field.tooltip = tooltip;
            field.Bind(so);
            return field;
        }

        public static VisualElement FooterHelpBar(Action openInStudio = null, string studioLabel = "Open PocketGrid Studio")
        {
            var bar = new VisualElement();
            bar.AddToClassList("pg-insp-footer");

            if (openInStudio != null)
                bar.Add(StudioBrand.Button(studioLabel, openInStudio, true, "Jump directly into the visual PocketGrid Studio workspace"));

            var glossBtn = StudioBrand.Button("Glossary", () => PocketGridGuideWindow.OpenTopic("glossary"), false, "Plain-English explanations of Unity terms");
            glossBtn.AddToClassList("pg-link-btn");
            bar.Add(glossBtn);

            var helpBtn = StudioBrand.Button("Discord / Email Help", PocketGridSupportWindow.Open, false, "PocketGrid Lite is free forever <3 — reach out anytime!");
            helpBtn.AddToClassList("pg-discord-btn");
            bar.Add(helpBtn);

            return bar;
        }
    }

    // =========================================================================
    // 1. GAME MANAGER INSPECTOR
    // =========================================================================

    [CustomEditor(typeof(GameManager))]
    public sealed class GameManagerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var gm = (GameManager)target;
            var root = PocketGridInspectorUI.CreateRoot();

            bool is3D = gm.PresentationMode == PresentationMode.Default3D;
            root.Add(PocketGridInspectorUI.HeaderBanner(
                is3D ? "GAME MANAGER  ·  3D MODE" : "GAME MANAGER  ·  2D MODE",
                gm.gameObject.name,
                "The brain of your PocketGrid scene! Spawns your painted grid, manages Keys/HP/Coins, and fires Audio & VFX.",
                is3D ? PocketGridInspectorUI.AccentMandarin : PocketGridInspectorUI.AccentEmerald,
                StudioBrand.Mark));

            // Live Health & Components Table
            bool hasCoins = gm.CoinsVariable != null;
            bool hasHp = gm.HealthVariable != null;
            bool hasKeys = gm.KeysVariable != null;
            bool hasHud = gm.GetComponent<PocketGridHud>() != null;
            bool hasPresenter = gm.GetComponent<PocketGridFeedbackPresenter>() != null;
            int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gm.gameObject);

            var statusRows = new List<string[]>
            {
                new[] { "Cartridge (DB)", gm.Database != null ? "✓ " + gm.Database.gameTitle : "! Missing" },
                new[] { "Shared Runtime State", (hasCoins && hasHp && hasKeys) ? "✓ Coins, HP & Keys OK" : "! Missing Variable(s)" },
                new[] { "PocketGrid.Runtime HUD", (hasHud && missingScripts == 0) ? "✓ PocketGridHud Attached" : "! Needs Repair" },
                new[] { "Pop-Up Text Presenter", hasPresenter ? "✓ FeedbackPresenter OK" : "! Missing Presenter" }
            };
            root.Add(PocketGridInspectorUI.BuildTable(new[] { "SYSTEM CHECK", "STATUS" }, statusRows, PocketGridInspectorUI.AccentEmerald));

            var actionRow = new VisualElement();
            actionRow.AddToClassList("ttgs-row");
            actionRow.style.marginBottom = 8;
            actionRow.Add(StudioBrand.Button("✓ Verify & Auto-Repair Scene", () =>
            {
                PocketGridSceneValidator.VerifyAndRepairGameManager(gm);
                EditorUtility.SetDirty(gm.gameObject);
            }, primary: missingScripts > 0 || !hasCoins || !hasHp || !hasKeys || !hasHud || !hasPresenter,
            tooltip: "Automatically fills Coins/Health/Keys and re-attaches PocketGrid.Runtime components"));
            root.Add(actionRow);

            // Colored Foldout 1: Shared Runtime State
            var stateFold = PocketGridInspectorUI.ColoredFoldout(
                "Shared Runtime State (Coins, Health, Keys & Active Blocks)",
                "Shared ScriptableObject variables that keep your Hero's HP, Coins, and Keys in sync with the HUD!",
                PocketGridInspectorUI.AccentEmerald,
                openByDefault: true);
            AddPropIfFound(stateFold, "playerData", "Player Data", "Bundle holding Coins, Health, and Keys variables");
            AddPropIfFound(stateFold, "coins", "Coins (IntVariable)", "Tracks collected coins across the room");
            AddPropIfFound(stateFold, "health", "Health (IntVariable)", "Tracks Hero HP shown in the top HUD");
            AddPropIfFound(stateFold, "keys", "Keys (StringSetVariable)", "Stores collected Key IDs like 'gold_key'");
            AddPropIfFound(stateFold, "activeHotspots", "Active Blocks Set", "Live list of all spawned Blocks in this room");
            root.Add(stateFold);

            // Colored Foldout 2: Core Data
            var coreFold = PocketGridInspectorUI.ColoredFoldout(
                "Core Data & Event Channels",
                "Connects your Cartridge database and audio/VFX event channels (auto-wired by PocketGrid).",
                PocketGridInspectorUI.AccentSky,
                openByDefault: false);
            AddPropIfFound(coreFold, "database", "Cartridge Database", "The GameDatabase containing your rooms and blocks");
            AddPropIfFound(coreFold, "eventChannel", "Level Event Channel", "Signals room loaded, victory, and defeat");
            AddPropIfFound(coreFold, "audioChannel", "Audio Event Channel", "Plays sound effects through AudioPoolPlayer");
            AddPropIfFound(coreFold, "feedbackChannel", "Feedback Event Channel", "Triggers particles, screen shake, hit outline & pop-up text");
            AddPropIfFound(coreFold, "feedbackPalette", "Feedback Palette", "All VFX/SFX/Pop-Up presets for this mode");
            root.Add(coreFold);

            // Colored Foldout 3: Level Spawning
            var spawnFold = PocketGridInspectorUI.ColoredFoldout(
                "Level Spawning & 2D / 3D Mode",
                "Controls whether this scene spawns your grid in 2D Retro or 3D Remix mode!",
                PocketGridInspectorUI.AccentMandarin,
                openByDefault: true);
            AddPropIfFound(spawnFold, "presentationMode", "Presentation Mode", "Switch between TopDown2D and Default3D!");
            AddPropIfFound(spawnFold, "loadFirstLevelOnStart", "Load First Room On Start", "Automatically spawns Room 01 when you press Play");
            AddPropIfFound(spawnFold, "spawnRuntimeFloor", "Spawn Floor Automatically", "Generates a floor under your grid");
            AddPropIfFound(spawnFold, "floorMaterial", "Floor Material", "Material painted onto the dungeon floor");
            AddPropIfFound(spawnFold, "spawnedRoot", "Spawned Root", "Parent Transform holding spawned room objects");
            root.Add(spawnFold);

            root.Add(PocketGridInspectorUI.FooterHelpBar(() => PocketGridStudioWindow.OpenTab(PocketGridTab.Map, gm.Database), "Open Map in Studio"));
            return root;
        }

        private void AddPropIfFound(VisualElement parent, string name, string label, string tip)
        {
            var f = PocketGridInspectorUI.BindProp(serializedObject, name, label, tip);
            if (f != null) parent.Add(f);
        }
    }

    // =========================================================================
    // 2. HOTSPOT RUNTIME BINDING INSPECTOR (e.g. "Golden Key [2,6]")
    // =========================================================================

    [CustomEditor(typeof(HotspotRuntimeBinding))]
    public sealed class HotspotRuntimeBindingInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var binding = (HotspotRuntimeBinding)target;
            var def = binding.Definition;
            Color accent = def != null ? PocketGridVocabulary.KindAccent(def.Kind) : PocketGridInspectorUI.AccentGold;
            string roleBadge = def != null ? PocketGridVocabulary.KindBadge(def.Kind) : "RUNTIME BLOCK";

            var root = PocketGridInspectorUI.CreateRoot();
            root.Add(PocketGridInspectorUI.HeaderBanner(
                roleBadge,
                binding.DisplayLabel,
                def != null
                    ? BlockHelpCatalog.ForDefinition(def).ShortSummary
                    : "Connects this scene object to PocketGrid's grid data, health, and pickup/interaction events.",
                accent,
                def != null ? HotspotEditorStyle.Icon(def) : StudioBrand.Mark));

            // Live State Summary Table
            string cellStr = binding.Placement != null ? $"[{binding.Placement.x}, {binding.Placement.y}]" : "Runtime / Custom";
            string hpStr = binding.MaxHealth > 1 ? $"{binding.CurrentHealth} / {binding.MaxHealth}" : "—";
            var rows = new List<string[]>
            {
                new[] { "Block Asset", def != null ? def.displayName : "Spawned / Preview" },
                new[] { "Grid Cell", cellStr },
                new[] { "Health (HP)", hpStr },
                new[] { "Status", binding.IsActivated ? "✓ Activated / Collected" : "Ready in Room" }
            };
            root.Add(PocketGridInspectorUI.BuildTable(new[] { "PROPERTY", "LIVE VALUE" }, rows, accent));

            // Direct visual preview of 2D & 3D prefabs right inside the Inspector!
            if (def != null && (def.prefab2D != null || def.prefab != null))
            {
                var visualFold = PocketGridInspectorUI.ColoredFoldout(
                    "Visual Prefabs (2D Sprite & 3D Prop Preview)",
                    "Hover or drag inside the 3D box to inspect how this Block looks in both 2D and 3D!",
                    accent,
                    openByDefault: true);

                var pair = new VisualElement();
                pair.AddToClassList("pg-preview-pair-row");
                if (def.prefab2D != null)
                    pair.Add(new SpriteTexturePreviewTile("2D PREFAB", def.prefab2D, typeof(GameObject), null, 96f));
                if (def.prefab != null)
                    pair.Add(new Interactive3DPreviewTile("3D PREFAB", def.prefab, typeof(GameObject), null, 96f));
                visualFold.Add(pair);
                root.Add(visualFold);
            }

            if (PocketGridPreferences.ShowPlainEnglishHints)
            {
                root.Add(PocketGridInspectorUI.TipPanel(
                    "BEGINNER TIP",
                    "Want to change this Block's stats (HP, Key ID, Speed) or move it permanently? Edit it in PocketGrid Studio while Play Mode is STOPPED!",
                    PocketGridInspectorUI.AccentSky));
            }

            // Events Foldout with helpful hover tooltip
            var eventsFold = PocketGridInspectorUI.ColoredFoldout(
                "Optional Custom Actions (On Activated)",
                "Optional: hook up extra Unity actions (open a secret door, play a sound, enable an object) when this Block is collected or triggered!",
                PocketGridInspectorUI.AccentPurple,
                openByDefault: false);
            var df = PocketGridInspectorUI.BindProp(serializedObject, "dialogueFocus", "Camera Focus Target (Optional)", "Optional Transform a camera can focus on during dialogue");
            if (df != null) eventsFold.Add(df);
            var ev = PocketGridInspectorUI.BindProp(serializedObject, "onActivated", "On Activated ()", "Runs automatically when the player collects or triggers this Block");
            if (ev != null) eventsFold.Add(ev);
            root.Add(eventsFold);

            root.Add(PocketGridInspectorUI.FooterHelpBar(() =>
            {
                PocketGridStudioWindow.OpenTab(PocketGridTab.Blocks, null, def);
            }, "Edit Block in Studio"));

            return root;
        }
    }

    // =========================================================================
    // 3. TRANSFORM PUNCH INSPECTOR (Bounce & Idle Bob)
    // =========================================================================

    [CustomEditor(typeof(TransformPunch))]
    public sealed class TransformPunchInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var punch = (TransformPunch)target;
            var root = PocketGridInspectorUI.CreateRoot();

            root.Add(PocketGridInspectorUI.HeaderBanner(
                "ANIMATION & JUICE",
                "Bounce & Idle Float (TransformPunch)",
                "Gives Keys, Coins, Hearts, and Characters a juicy floating bob, gentle spin, and squash-and-stretch hit bounce!",
                PocketGridInspectorUI.AccentPurple));

            // 1-Click Fun Presets
            var presetFold = PocketGridInspectorUI.ColoredFoldout(
                "1-Click Motion Presets",
                "Try these safe beginner presets instead of guessing numbers!",
                PocketGridInspectorUI.AccentGold,
                openByDefault: true);

            var presetRow = new VisualElement();
            presetRow.AddToClassList("ttgs-row");

            void ApplyPreset(bool bob, float amp, float freq, float spin)
            {
                Undo.RecordObject(punch, "Apply Motion Preset");
                serializedObject.Update();
                serializedObject.FindProperty("enableIdleBob").boolValue = bob;
                serializedObject.FindProperty("bobAmplitude").floatValue = amp;
                serializedObject.FindProperty("bobFrequency").floatValue = freq;
                serializedObject.FindProperty("spinDegreesPerSecond").floatValue = spin;
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(punch);
            }

            presetRow.Add(StudioBrand.Button("Coin Float", () => ApplyPreset(true, 0.14f, 2.6f, 65f), false, "Classic floating & spinning collectible"));
            presetRow.Add(StudioBrand.Button("Fast Spin", () => ApplyPreset(true, 0.18f, 4.0f, 150f), false, "Energetic arcade pickup spin"));
            presetRow.Add(StudioBrand.Button("Gentle Hover", () => ApplyPreset(true, 0.08f, 1.6f, 0f), false, "Soft floating without rotation"));
            presetRow.Add(StudioBrand.Button("Still (No Bob)", () => ApplyPreset(false, 0f, 2f, 0f), false, "Keeps bounce-on-hit only, no idle float"));

            if (Application.isPlaying)
            {
                presetRow.Add(StudioBrand.Button("▶ Test Bounce!", () => punch.TriggerPunch(0.32f, 0.22f), true));
            }
            presetFold.Add(presetRow);
            root.Add(presetFold);

            // Fine-tune foldout
            var tuneFold = PocketGridInspectorUI.ColoredFoldout(
                "Float & Spin Settings",
                "Fine-tune how high it floats (Amplitude), how fast it bobs (Frequency), and how fast it spins (Degrees/sec).",
                PocketGridInspectorUI.AccentPurple,
                openByDefault: true);

            AddProp(tuneFold, "enableIdleBob", "Enable Floating Animation", "Turn ON for floating Keys, Coins & Hearts; OFF for Walls/Characters");
            AddProp(tuneFold, "bobAmplitude", "Float Height (Amplitude)", "How high up and down the object floats (0.14 is gentle)");
            AddProp(tuneFold, "bobFrequency", "Float Speed (Frequency)", "How fast it bobs up and down (2.6 is smooth)");
            AddProp(tuneFold, "spinDegreesPerSecond", "Spin Speed (Deg / Sec)", "Rotation speed in degrees per second (0 = no spin)");
            root.Add(tuneFold);

            return root;
        }

        private void AddProp(VisualElement parent, string name, string label, string tip)
        {
            var f = PocketGridInspectorUI.BindProp(serializedObject, name, label, tip);
            if (f != null) parent.Add(f);
        }
    }

    // =========================================================================
    // 4. HOTSPOT TRIGGER SENSOR INSPECTOR (Pickup / Interact Zone)
    // =========================================================================

    [CustomEditor(typeof(HotspotTriggerSensor))]
    public sealed class HotspotTriggerSensorInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var sensor = (HotspotTriggerSensor)target;
            var root = PocketGridInspectorUI.CreateRoot();

            root.Add(PocketGridInspectorUI.HeaderBanner(
                "TRIGGER ZONE",
                "Pickup & Interaction Sensor",
                "Detects when your Hero walks close to this object so Coins/Keys collect automatically or Chests open with [E].",
                PocketGridInspectorUI.AccentCyan));

            var rows = new List<string[]>
            {
                new[] { "Mode", sensor.Mode == HotspotSensorMode.AutoEnter ? "Auto Enter (Collect on Touch)" : "Interact Prompt (Press [E])" },
                new[] { "Hero Nearby?", Application.isPlaying ? (sensor.PlayerInRange ? "✓ YES — Hero In Range" : "No") : "Test in Play Mode" }
            };
            root.Add(PocketGridInspectorUI.BuildTable(new[] { "SENSOR", "BEHAVIOR" }, rows, PocketGridInspectorUI.AccentCyan));

            var settingsFold = PocketGridInspectorUI.ColoredFoldout(
                "Detection Settings",
                "Choose whether walking over it triggers immediately (AutoEnter) or requires pressing [E] (InteractPrompt).",
                PocketGridInspectorUI.AccentCyan,
                openByDefault: true);
            var modeProp = PocketGridInspectorUI.BindProp(serializedObject, "mode", "Trigger Mode", "AutoEnter = pickup on touch; InteractPrompt = press [E] nearby");
            if (modeProp != null) settingsFold.Add(modeProp);
            var radProp = PocketGridInspectorUI.BindProp(serializedObject, "defaultTriggerRadius", "Detection Radius", "How close the Hero needs to be (in Unity units)");
            if (radProp != null) settingsFold.Add(radProp);
            root.Add(settingsFold);

            return root;
        }
    }

    // =========================================================================
    // 5. HOTSPOT DEFINITION INSPECTOR (Walls, Hero, Enemies, Keys, Chests, Portals)
    // =========================================================================

    [CustomEditor(typeof(HotspotDefinition), editorForChildClasses: true)]
    public sealed class HotspotDefinitionInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var def = (HotspotDefinition)target;
            Color accent = PocketGridVocabulary.KindAccent(def.Kind);
            var tip = BlockHelpCatalog.ForDefinition(def);

            var root = PocketGridInspectorUI.CreateRoot();
            root.Add(PocketGridInspectorUI.HeaderBanner(
                tip.RoleBadge,
                string.IsNullOrWhiteSpace(def.displayName) ? def.name : def.displayName,
                tip.ShortSummary,
                accent,
                HotspotEditorStyle.Icon(def)));

            // Visual 2D & 3D Prefab Cases directly inside the Inspector!
            var visualsFold = PocketGridInspectorUI.ColoredFoldout(
                "2D Sprite & 3D Prop Preview (Drag or Pick!)",
                "Every PocketGrid Block has BOTH a 2D art prefab and a 3D art prefab — drag inside the 3D box to rotate it!",
                accent,
                openByDefault: true);

            var pair = new VisualElement();
            pair.AddToClassList("pg-preview-pair-row");
            pair.Add(new SpriteTexturePreviewTile("2D PREFAB", def.prefab2D, typeof(GameObject), obj =>
            {
                Undo.RecordObject(def, "Assign 2D Prefab");
                def.prefab2D = obj as GameObject;
                EditorUtility.SetDirty(def);
            }, 110f));
            pair.Add(new Interactive3DPreviewTile("3D PREFAB", def.prefab, typeof(GameObject), obj =>
            {
                Undo.RecordObject(def, "Assign 3D Prefab");
                def.prefab = obj as GameObject;
                EditorUtility.SetDirty(def);
            }, 110f));
            visualsFold.Add(pair);
            root.Add(visualsFold);

            // Stats Summary Table
            var statsRows = BuildStatsRows(def);
            if (statsRows.Count > 0)
            {
                root.Add(PocketGridInspectorUI.BuildTable(new[] { "GAMEPLAY STAT", "VALUE" }, statsRows, accent));
            }

            // Safe Beginner Properties Foldout
            var rulesFold = PocketGridInspectorUI.ColoredFoldout(
                "Safe Gameplay Rules",
                "Safe parameters you can freely tweak without breaking your game!",
                PocketGridInspectorUI.AccentEmerald,
                openByDefault: true);

            AddProp(rulesFold, "displayName", "Block Name", "Name shown in PocketGrid Studio");
            AddProp(rulesFold, "description", "Tooltip Description", "Plain-English hint shown on hover");
            AddProp(rulesFold, "editorColor", "Grid Color", "Color tint on the 2D Map grid");

            if (def is PlayerDefinition)
            {
                AddProp(rulesFold, "maxHealth", "Max Health (HP)");
                AddProp(rulesFold, "moveSpeed", "Move Speed");
                AddProp(rulesFold, "attackDamage", "Sword Damage");
            }
            else if (def is EnemyDefinition)
            {
                AddProp(rulesFold, "maxHealth", "Enemy Health");
                AddProp(rulesFold, "moveSpeed", "Chase Speed");
                AddProp(rulesFold, "contactDamage", "Contact Damage");
                AddProp(rulesFold, "rewardCoins", "Coin Reward");
            }
            else if (def is PickableDefinition)
            {
                AddProp(rulesFold, "action", "Pickup Type");
                AddProp(rulesFold, "amount", "Amount");
                AddProp(rulesFold, "itemKey", "Item / Key ID");
            }
            else if (def is InteractableDefinition)
            {
                AddProp(rulesFold, "action", "Interaction Type");
                AddProp(rulesFold, "requiredKeyId", "Required Key ID");
            }
            else if (def is ObstacleDefinition)
            {
                AddProp(rulesFold, "isSolid", "Solid (Blocks Movement)");
            }
            else if (def is TriggerDefinition)
            {
                AddProp(rulesFold, "action", "Trigger Action");
            }
            root.Add(rulesFold);

            // Respect Beginner Safety Lock!
            if (PocketGridPreferences.HideAdvancedInspector)
            {
                root.Add(PocketGridInspectorUI.TipPanel(
                    "BEGINNER SAFETY LOCK ACTIVE",
                    "Raw internal Unity fields are hidden by default so you cannot accidentally break your game. Toggle this in PocketGrid Studio → ⚙ Settings.",
                    PocketGridInspectorUI.AccentGold));
            }
            else
            {
                var advFold = PocketGridInspectorUI.ColoredFoldout(
                    "All Raw Fields (Advanced — Use With Care)",
                    "Warning: editing raw internal IDs or references can break the game if you're unsure!",
                    PocketGridInspectorUI.AccentMandarin,
                    openByDefault: false);
                InspectorElement.FillDefaultInspector(advFold, serializedObject, this);
                root.Add(advFold);
            }

            root.Add(PocketGridInspectorUI.FooterHelpBar(() => PocketGridStudioWindow.OpenTab(PocketGridTab.Blocks, null, def), "Open in 2. Blocks"));
            return root;
        }

        private void AddProp(VisualElement parent, string name, string label, string tip = null)
        {
            var f = PocketGridInspectorUI.BindProp(serializedObject, name, label, tip);
            if (f != null) parent.Add(f);
        }

        private static List<string[]> BuildStatsRows(HotspotDefinition def)
        {
            var rows = new List<string[]>();
            switch (def)
            {
                case PlayerDefinition p:
                    rows.Add(new[] { "Max HP", p.maxHealth.ToString() });
                    rows.Add(new[] { "Move Speed", p.moveSpeed.ToString("0.0") });
                    rows.Add(new[] { "Sword Damage", p.attackDamage.ToString() });
                    break;
                case EnemyDefinition e:
                    rows.Add(new[] { "Health", e.maxHealth.ToString() });
                    rows.Add(new[] { "Chase Speed", e.moveSpeed.ToString("0.0") });
                    rows.Add(new[] { "Contact Damage", e.contactDamage.ToString() });
                    rows.Add(new[] { "Coin Reward", e.rewardCoins.ToString() });
                    break;
                case PickableDefinition pk:
                    rows.Add(new[] { "Pickup Kind", pk.action.ToString() });
                    rows.Add(new[] { "Amount", pk.amount.ToString() });
                    rows.Add(new[] { "Key ID", string.IsNullOrEmpty(pk.itemKey) ? "—" : pk.itemKey });
                    break;
                case InteractableDefinition ia:
                    rows.Add(new[] { "Action", ia.action.ToString() });
                    rows.Add(new[] { "Required Key", string.IsNullOrEmpty(ia.requiredKeyId) ? "Unlocked" : ia.requiredKeyId });
                    break;
                case ObstacleDefinition ob:
                    rows.Add(new[] { "Solid Wall", ob.isSolid ? "✓ Yes (Blocks)" : "No (Walkable)" });
                    break;
            }
            return rows;
        }
    }

    // =========================================================================
    // 6. GAME DATABASE (CARTRIDGE) INSPECTOR
    // =========================================================================

    [CustomEditor(typeof(GameDatabase))]
    public sealed class GameDatabaseInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var db = (GameDatabase)target;
            var root = PocketGridInspectorUI.CreateRoot();

            root.Add(PocketGridInspectorUI.HeaderBanner(
                db.cartridgeMode == CartridgeMode.Puzzle2D ? "CARTRIDGE  ·  PUZZLE 2D" : "CARTRIDGE  ·  2D & 3D",
                string.IsNullOrWhiteSpace(db.gameTitle) ? db.name : db.gameTitle,
                string.IsNullOrWhiteSpace(db.description) ? "A complete PocketGrid game cartridge holding your rooms and blocks." : db.description,
                PocketGridInspectorUI.AccentMandarin,
                StudioBrand.Mark));

            var playRow = new VisualElement();
            playRow.AddToClassList("ttgs-row");
            playRow.style.marginBottom = 8;

            var p2d = new Button(() => PocketGridCartridgeService.PlayCartridge(db, is3D: false)) { text = "▶ Play 2D" };
            p2d.AddToClassList("pg-play-btn");
            p2d.style.marginLeft = 0;
            playRow.Add(p2d);

            if (db.cartridgeMode != CartridgeMode.Puzzle2D)
            {
                var p3d = new Button(() => PocketGridCartridgeService.PlayCartridge(db, is3D: true)) { text = "▶ Play 3D" };
                p3d.AddToClassList("pg-play-3d-btn");
                playRow.Add(p3d);
            }

            playRow.Add(StudioBrand.Button("Open in Studio", () => PocketGridStudioWindow.OpenTab(PocketGridTab.Map, db), true));
            root.Add(playRow);

            // Rooms Table
            var roomRows = db.levels.Where(l => l != null)
                .Select(l => new[] { l.displayName, $"{l.columns} × {l.rows}", $"{l.placements.Count} blocks" })
                .ToList();
            root.Add(PocketGridInspectorUI.BuildTable(new[] { "ROOM", "GRID SIZE", "PLACED" }, roomRows, PocketGridInspectorUI.AccentEmerald));

            // Blocks Summary Table
            var blockRows = db.AllHotspots().Where(h => h != null)
                .Select(h => new[]
                {
                    h.displayName,
                    PocketGridVocabulary.KindLabel(h.Kind),
                    h.prefab2D != null ? "✓ 2D" : "—",
                    h.prefab != null ? "✓ 3D" : "—"
                }).ToList();
            root.Add(PocketGridInspectorUI.BuildTable(new[] { "BLOCK", "TYPE", "2D ART", "3D ART" }, blockRows, PocketGridInspectorUI.AccentSky));

            root.Add(PocketGridInspectorUI.FooterHelpBar(() => PocketGridStudioWindow.OpenTab(PocketGridTab.Hub, db), "Open Hub"));
            return root;
        }
    }

    // =========================================================================
    // 7. FEEDBACK CUE INSPECTOR (Audio Wave + 3D Particles + Pop-Up Text)
    // =========================================================================

    [CustomEditor(typeof(FeedbackCueSO))]
    public sealed class FeedbackCueSOInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var cue = (FeedbackCueSO)target;
            var root = PocketGridInspectorUI.CreateRoot();

            root.Add(PocketGridInspectorUI.HeaderBanner(
                "FEEDBACK CUE  ·  JUICE & FX",
                cue.name,
                "Combines Sound Wave, 3D Particles, Pop-Up Text ('+10!', 'HUGEE!'), Character Hit Outline, and Screen Shake!",
                PocketGridInspectorUI.AccentGold));

            // Live Visual Audio Wave + 3D Particle Tiles
            var mediaRow = new VisualElement();
            mediaRow.AddToClassList("pg-preview-pair-row");
            mediaRow.style.marginBottom = 8;

            AudioClip clip = cue.audioCue != null ? cue.audioCue.PickClip() : null;
            mediaRow.Add(new AudioWaveformPreviewTile("AUDIO WAVEFORM", clip, cue.audioCue != null
                ? newClip =>
                {
                    Undo.RecordObject(cue.audioCue, "Change Audio Clip");
                    cue.audioCue.clips = newClip != null ? new[] { newClip } : Array.Empty<AudioClip>();
                    EditorUtility.SetDirty(cue.audioCue);
                }
                : (Action<AudioClip>)null));

            mediaRow.Add(new Interactive3DPreviewTile("3D PARTICLES", cue.particlePrefab, typeof(ParticleSystem), obj =>
            {
                Undo.RecordObject(cue, "Assign Particle Prefab");
                cue.particlePrefab = obj as ParticleSystem;
                EditorUtility.SetDirty(cue);
            }, 118f));
            root.Add(mediaRow);

            // Live Pop-Up Text Preview Stage
            var stage = new VisualElement();
            stage.AddToClassList("pg-popup-preview-stage");
            var previewLbl = new Label(string.IsNullOrWhiteSpace(cue.popupText) ? "(no pop-up text)" : cue.popupText);
            previewLbl.AddToClassList("pg-popup-preview-label");
            previewLbl.style.fontSize = Mathf.Clamp(cue.popupFontSize, 14, 72);
            previewLbl.style.color = cue.popupTextColor;
            previewLbl.style.unityTextOutlineWidth = Mathf.Max(0f, cue.popupOutlineWidth);
            previewLbl.style.unityTextOutlineColor = cue.popupOutlineColor;
            if (cue.popupFont != null) previewLbl.style.unityFontDefinition = FontDefinition.FromFont(cue.popupFont);
            stage.Add(previewLbl);
            root.Add(stage);

            var popupFold = PocketGridInspectorUI.ColoredFoldout(
                "Pop-Up Feedback Text & Typography",
                "Customize the words, font, size, and outline that pop above characters!",
                PocketGridInspectorUI.AccentGold,
                openByDefault: true);
            AddProp(popupFold, "popupText", "Pop-Up Text");
            AddProp(popupFold, "popupFont", "Typography (Font)");
            AddProp(popupFold, "popupFontSize", "Font Size");
            AddProp(popupFold, "popupTextColor", "Text Color");
            AddProp(popupFold, "popupOutlineColor", "Outline Color");
            AddProp(popupFold, "popupOutlineWidth", "Outline Thickness");
            root.Add(popupFold);

            var impactFold = PocketGridInspectorUI.ColoredFoldout(
                "Hit Outline, Bounce & Screen Shake",
                "Controls the character hit silhouette outline, squash-and-stretch punch, and camera shake!",
                PocketGridInspectorUI.AccentMandarin,
                openByDefault: true);
            AddProp(impactFold, "triggerHitOutline", "Character Hit Outline");
            AddProp(impactFold, "hitOutlineColor", "Hit Outline Color");
            AddProp(impactFold, "hitOutlineThickness", "Hit Outline Thickness");
            AddProp(impactFold, "cameraShakeIntensity", "Screen Shake Intensity");
            AddProp(impactFold, "punchTargetScale", "Bounce Target Scale");
            AddProp(impactFold, "punchStrength", "Bounce Strength");
            root.Add(impactFold);

            root.Add(PocketGridInspectorUI.FooterHelpBar(PocketGridStudioWindow.OpenJuice, "Open in 3. Juice Studio"));
            return root;
        }

        private void AddProp(VisualElement parent, string name, string label)
        {
            var f = PocketGridInspectorUI.BindProp(serializedObject, name, label);
            if (f != null) parent.Add(f);
        }
    }

    // =========================================================================
    // 8. AUDIO CUE INSPECTOR (Live Waveform Scope)
    // =========================================================================

    [CustomEditor(typeof(AudioCueSO))]
    public sealed class AudioCueSOInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var cue = (AudioCueSO)target;
            var root = PocketGridInspectorUI.CreateRoot();

            root.Add(PocketGridInspectorUI.HeaderBanner(
                "AUDIO CUE  ·  SFX WAVEFORM",
                cue.name,
                "Click the waveform below to listen with a live playhead, or drag a new AudioClip directly onto the wave!",
                PocketGridInspectorUI.AccentSky));

            root.Add(new AudioWaveformPreviewTile("PRIMARY AUDIO WAVE", cue.PickClip(), newClip =>
            {
                Undo.RecordObject(cue, "Change Audio Clip");
                cue.clips = newClip != null ? new[] { newClip } : Array.Empty<AudioClip>();
                EditorUtility.SetDirty(cue);
            }));

            var tuneFold = PocketGridInspectorUI.ColoredFoldout(
                "Volume, Pitch & Variations",
                "Randomize volume and pitch slightly so repeated hits never sound robotic!",
                PocketGridInspectorUI.AccentSky,
                openByDefault: true);
            var v = PocketGridInspectorUI.BindProp(serializedObject, "volumeRange", "Volume Range (Min / Max)");
            if (v != null) tuneFold.Add(v);
            var p = PocketGridInspectorUI.BindProp(serializedObject, "pitchRange", "Pitch Range (Min / Max)");
            if (p != null) tuneFold.Add(p);
            var c = PocketGridInspectorUI.BindProp(serializedObject, "clips", "Audio Clip Variations");
            if (c != null) tuneFold.Add(c);
            root.Add(tuneFold);

            return root;
        }
    }
}
#endif
