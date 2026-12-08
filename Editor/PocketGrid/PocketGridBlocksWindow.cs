#if UNITY_EDITOR
using System.Linq;
using TappyTale.EditorStudio;
using TappyTale.GameEditor.Data;
using TappyTale.LevelEditor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// PocketGrid Lite "2. Blocks & Rules" dedicated window.
    /// Shows only beginner-friendly gameplay fields (HP, Speed, Damage, Required Key, Solid)
    /// with an optional collapsed 'Advanced Inspector' foldout.
    /// </summary>
    public sealed class PocketGridBlocksWindow : EditorWindow
    {
        [SerializeField] private GameDatabase database;
        [SerializeField] private HotspotDefinition selectedBlock;

        private ScrollView listPane;
        private ScrollView detailPane;

        [MenuItem("Tools/PocketGrid/2. Blocks & Rules", false, 2)]
        public static void Open() => OpenWith(PocketGridMapWindow.ActiveDatabase, null);

        public static void OpenWith(GameDatabase db, HotspotDefinition focus)
        {
            var win = GetWindow<PocketGridBlocksWindow>();
            win.titleContent = new GUIContent("2. Blocks & Rules", StudioBrand.Mark);
            win.minSize = new Vector2(720, 480);
            win.database = db != null ? db : PocketGridMapWindow.ActiveDatabase;
            if (focus != null) win.selectedBlock = focus;
            win.RebuildAll();
            win.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(PocketGridStyleUtility.BuildModeNavBar(
                "Blocks",
                onPlay2D: () => PocketGridHubWindow.PlayCartridgeScene(DungeonCartridgeGenerator.Scene2DPath, false),
                onPlay3D: () => PocketGridHubWindow.PlayCartridgeScene(DungeonCartridgeGenerator.Scene3DPath, false)));

            var split = new TwoPaneSplitView(0, 250f, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1;

            listPane = new ScrollView();
            listPane.AddToClassList("pg-palette-pane");

            detailPane = new ScrollView();
            detailPane.style.paddingTop = 14;
            detailPane.style.paddingLeft = 18;
            detailPane.style.paddingRight = 18;

            split.Add(listPane);
            split.Add(detailPane);
            root.Add(split);

            if (database == null) database = PocketGridMapWindow.ActiveDatabase;
            RebuildAll();
        }

        private void RebuildAll()
        {
            if (listPane == null || detailPane == null) return;
            listPane.Clear();
            detailPane.Clear();

            if (database == null)
            {
                detailPane.Add(StudioBrand.Label("No Cartridge loaded. Open a Starter Cartridge from the Hub first.", "pg-help-body"));
                detailPane.Add(StudioBrand.Button("Open Cartridge Hub", PocketGridHubWindow.Open, true));
                return;
            }

            var blocks = database.AllHotspots().Where(h => h != null).ToList();
            if (selectedBlock == null || !blocks.Contains(selectedBlock))
                selectedBlock = blocks.FirstOrDefault();

            listPane.Add(StudioBrand.Label("CARTRIDGE BLOCKS", "pg-palette-group-title", StudioBrand.Mono));
            foreach (var b in blocks)
            {
                var captured = b;
                var btn = StudioBrand.Button(
                    captured.displayName,
                    () => { selectedBlock = captured; RebuildAll(); },
                    primary: captured == selectedBlock,
                    tooltip: BlockHelpCatalog.ForDefinition(captured).ShortSummary,
                    icon: HotspotEditorStyle.Icon(captured));
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                btn.style.justifyContent = Justify.FlexStart;
                btn.style.marginBottom = 4;
                listPane.Add(btn);
            }

            if (selectedBlock != null) RenderBlockDetails(selectedBlock);
        }

        private void RenderBlockDetails(HotspotDefinition def)
        {
            var tip = BlockHelpCatalog.ForDefinition(def);
            detailPane.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            detailPane.Add(StudioBrand.Label(def.displayName, "pg-hub-heading", StudioBrand.Heading));
            detailPane.Add(StudioBrand.Label(tip.ShortSummary, "pg-hub-sub"));

            var card = new VisualElement();
            card.AddToClassList("pg-card");
            card.Add(StudioBrand.Label("Core Gameplay Rules", "pg-card-title", StudioBrand.Heading));

            var nameField = new TextField("Block Name") { value = def.displayName };
            nameField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.displayName = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(nameField);

            var descField = new TextField("Tooltip Description") { value = def.description ?? "", multiline = true };
            descField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.description = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(descField);

            switch (def)
            {
                case PlayerDefinition p:
                    AddIntField(card, "Max Health", p.maxHealth, v => p.maxHealth = Mathf.Max(1, v), p);
                    AddFloatField(card, "Move Speed", p.moveSpeed, v => p.moveSpeed = Mathf.Max(0.5f, v), p);
                    AddIntField(card, "Sword Damage", p.attackDamage, v => p.attackDamage = Mathf.Max(1, v), p);
                    break;
                case EnemyDefinition e:
                    AddIntField(card, "Health", e.maxHealth, v => e.maxHealth = Mathf.Max(1, v), e);
                    AddFloatField(card, "Chase Speed", e.moveSpeed, v => e.moveSpeed = Mathf.Max(0.5f, v), e);
                    AddIntField(card, "Contact Damage", e.contactDamage, v => e.contactDamage = Mathf.Max(0, v), e);
                    AddIntField(card, "Coin Reward", e.rewardCoins, v => e.rewardCoins = Mathf.Max(0, v), e);
                    break;
                case PickableDefinition pk:
                    AddIntField(card, "Amount", pk.amount, v => pk.amount = Mathf.Max(1, v), pk);
                    var keyField = new TextField("Item / Key ID") { value = pk.itemKey ?? "" };
                    keyField.RegisterValueChangedCallback(e => { Undo.RecordObject(pk, "Edit Block"); pk.itemKey = e.newValue; EditorUtility.SetDirty(pk); });
                    card.Add(keyField);
                    break;
                case InteractableDefinition ia:
                    var reqKey = new TextField("Required Key ID (leave empty = unlocked)") { value = ia.requiredKeyId ?? "" };
                    reqKey.RegisterValueChangedCallback(e => { Undo.RecordObject(ia, "Edit Block"); ia.requiredKeyId = e.newValue; EditorUtility.SetDirty(ia); });
                    card.Add(reqKey);
                    break;
                case ObstacleDefinition obs:
                    var solidToggle = new Toggle("Solid (Blocks Movement)") { value = obs.isSolid };
                    solidToggle.RegisterValueChangedCallback(e => { Undo.RecordObject(obs, "Edit Block"); obs.isSolid = e.newValue; EditorUtility.SetDirty(obs); });
                    card.Add(solidToggle);
                    break;
            }

            detailPane.Add(card);

            var juiceHint = new VisualElement();
            juiceHint.AddToClassList("pg-card");
            juiceHint.Add(StudioBrand.Label("Want to customize 2D/3D visuals or SFX?", "pg-card-title", StudioBrand.Heading));
            juiceHint.Add(StudioBrand.Label("Visual prefabs, particles, and sounds live in the separate '4. Juice & FX' window so gameplay tuning stays clean.", "pg-help-body"));
            var goJuice = StudioBrand.Button("Open 4. Juice & FX →", () => PocketGridJuiceWindow.Open(), false);
            goJuice.AddToClassList("pg-link-btn");
            juiceHint.Add(goJuice);
            detailPane.Add(juiceHint);

            var advanced = new Foldout { text = "Advanced (Full Unity Inspector)", value = false };
            advanced.Add(new InspectorElement(def));
            detailPane.Add(advanced);
        }

        private static void AddIntField(VisualElement parent, string label, int value, System.Action<int> setter, Object target)
        {
            var f = new IntegerField(label) { value = value };
            f.RegisterValueChangedCallback(e => { Undo.RecordObject(target, "Edit Block"); setter(e.newValue); EditorUtility.SetDirty(target); });
            parent.Add(f);
        }

        private static void AddFloatField(VisualElement parent, string label, float value, System.Action<float> setter, Object target)
        {
            var f = new FloatField(label) { value = value };
            f.RegisterValueChangedCallback(e => { Undo.RecordObject(target, "Edit Block"); setter(e.newValue); EditorUtility.SetDirty(target); });
            parent.Add(f);
        }
    }
}
#endif
