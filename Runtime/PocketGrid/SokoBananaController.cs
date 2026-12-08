using System.Collections.Generic;
using TappyTale.GameEditor.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Funky grid-stepped Sokoban controller for Cartridge 3: SokoBanana!
    /// Reads the active LevelDefinition and HotspotRuntimeSet so every wall, banana crate,
    /// golden target pad, and monkey hero is authored directly in PocketGrid's Map Blockout editor.
    /// Supports crisp bounce animations, Undo (Z/Backspace), and instant win detection.
    /// </summary>
    public sealed class SokoBananaController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private HotspotRuntimeSet activeHotspots;
        [SerializeField] private FeedbackEventChannel feedbackChannel;
        [SerializeField] private PrototypeFeedbackPaletteSO feedbackPalette;
        [SerializeField] private float stepDuration = 0.11f;

        private readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> goals = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, Transform> crates = new Dictionary<Vector2Int, Transform>();
        private readonly Stack<MoveRecord> undoStack = new Stack<MoveRecord>(64);

        private Transform heroTransform;
        private Vector2Int heroCell;
        private LevelDefinition activeLevel;
        private bool won;

        private InputAction moveAction;
        private InputAction undoAction;
        private float moveCooldown;

        private struct MoveRecord
        {
            public Vector2Int PrevHero;
            public bool PushedCrate;
            public Vector2Int CrateFrom;
            public Vector2Int CrateTo;
        }

        public void ConfigureReferences(
            GameManager manager,
            HotspotRuntimeSet set,
            FeedbackEventChannel feedback,
            PrototypeFeedbackPaletteSO palette)
        {
            gameManager = manager;
            activeHotspots = set;
            feedbackChannel = feedback;
            feedbackPalette = palette;
        }

        private void Awake()
        {
            moveAction = new InputAction("SokoMove", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
            moveAction.AddBinding("<Gamepad>/dpad");

            undoAction = new InputAction("SokoUndo", InputActionType.Button);
            undoAction.AddBinding("<Keyboard>/z");
            undoAction.AddBinding("<Keyboard>/backspace");
            undoAction.AddBinding("<Gamepad>/buttonEast");
            undoAction.performed += HandleUndo;
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            undoAction?.Enable();
            if (gameManager != null) gameManager.LevelLoaded += HandleLevelLoaded;
            if (gameManager != null && gameManager.CurrentLevel != null) HandleLevelLoaded(gameManager.CurrentLevel);
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            undoAction?.Disable();
            if (gameManager != null) gameManager.LevelLoaded -= HandleLevelLoaded;
        }

        private void OnDestroy()
        {
            if (undoAction != null) undoAction.performed -= HandleUndo;
            moveAction?.Dispose();
            undoAction?.Dispose();
        }

        private void HandleLevelLoaded(LevelDefinition level)
        {
            activeLevel = level;
            walls.Clear();
            goals.Clear();
            crates.Clear();
            undoStack.Clear();
            heroTransform = null;
            won = false;

            if (activeHotspots == null || level == null) return;
            var items = activeHotspots.Items;
            for (int i = 0; i < items.Count; i++)
            {
                HotspotRuntimeBinding b = items[i];
                if (b == null || b.Definition == null || b.Placement == null) continue;
                Vector2Int cell = new Vector2Int(b.Placement.x, b.Placement.y);

                switch (b.Definition.Kind)
                {
                    case HotspotKind.Player:
                        heroTransform = b.transform;
                        heroCell = cell;
                        break;
                    case HotspotKind.Obstacle:
                        walls.Add(cell);
                        break;
                    case HotspotKind.Interactable:
                        crates[cell] = b.transform;
                        break;
                    case HotspotKind.Trigger:
                        goals.Add(cell);
                        break;
                }
            }
        }

        private void Update()
        {
            if (won || heroTransform == null || activeLevel == null) return;
            if (gameManager != null && (gameManager.PrototypeInputBlocked || gameManager.DialogueBlocksPlayer)) return;

            if (moveCooldown > 0f)
            {
                moveCooldown -= Time.deltaTime;
                return;
            }

            Vector2 raw = moveAction.ReadValue<Vector2>();
            if (raw.sqrMagnitude < 0.35f) return;

            Vector2Int step = Mathf.Abs(raw.x) >= Mathf.Abs(raw.y)
                ? (raw.x > 0f ? Vector2Int.right : Vector2Int.left)
                : (raw.y > 0f ? Vector2Int.up : Vector2Int.down);

            TryStep(step);
        }

        private void TryStep(Vector2Int dir)
        {
            Vector2Int next = heroCell + dir;
            if (!IsInside(next) || walls.Contains(next))
            {
                PunchTransform(heroTransform, 0.16f);
                if (feedbackChannel != null && feedbackPalette != null && feedbackPalette.onInteractLocked != null)
                    feedbackChannel.Play(feedbackPalette.onInteractLocked, heroTransform.position, heroTransform);
                moveCooldown = stepDuration * 1.15f;
                return;
            }

            if (crates.TryGetValue(next, out Transform crate))
            {
                Vector2Int pushTo = next + dir;
                if (!IsInside(pushTo) || walls.Contains(pushTo) || crates.ContainsKey(pushTo))
                {
                    PunchTransform(crate, 0.18f);
                    if (feedbackChannel != null) feedbackChannel.RequestCameraShake(0.14f);
                    moveCooldown = stepDuration * 1.15f;
                    return;
                }

                crates.Remove(next);
                crates[pushTo] = crate;
                crate.position = CellWorldPosition(pushTo, crate.position.y);
                PunchTransform(crate, 0.32f);

                undoStack.Push(new MoveRecord
                {
                    PrevHero = heroCell,
                    PushedCrate = true,
                    CrateFrom = next,
                    CrateTo = pushTo
                });

                heroCell = next;
                heroTransform.position = CellWorldPosition(heroCell, heroTransform.position.y);
                PunchTransform(heroTransform, 0.2f);

                bool landedOnGoal = goals.Contains(pushTo);
                if (feedbackChannel != null && feedbackPalette != null)
                {
                    FeedbackCueSO cue = landedOnGoal ? feedbackPalette.onPickupKey : feedbackPalette.onPlayerDash;
                    if (cue != null) feedbackChannel.Play(cue, crate.position, crate);
                    if (landedOnGoal)
                    {
                        feedbackChannel.SpawnWords("BANANA!", crate, new Color(1f, 0.9f, 0.25f));
                        feedbackChannel.RequestCameraShake(0.24f);
                    }
                }

                moveCooldown = stepDuration;
                CheckWin();
                return;
            }

            undoStack.Push(new MoveRecord { PrevHero = heroCell, PushedCrate = false });
            heroCell = next;
            heroTransform.position = CellWorldPosition(heroCell, heroTransform.position.y);
            PunchTransform(heroTransform, 0.14f);
            moveCooldown = stepDuration;
        }

        private void HandleUndo(InputAction.CallbackContext ctx)
        {
            if (won || undoStack.Count == 0 || heroTransform == null || activeLevel == null) return;
            MoveRecord rec = undoStack.Pop();
            heroCell = rec.PrevHero;
            heroTransform.position = CellWorldPosition(heroCell, heroTransform.position.y);
            PunchTransform(heroTransform, 0.14f);

            if (rec.PushedCrate && crates.TryGetValue(rec.CrateTo, out Transform crate))
            {
                crates.Remove(rec.CrateTo);
                crates[rec.CrateFrom] = crate;
                crate.position = CellWorldPosition(rec.CrateFrom, crate.position.y);
                PunchTransform(crate, 0.2f);
            }
        }

        private void CheckWin()
        {
            if (goals.Count == 0) return;
            foreach (Vector2Int g in goals)
            {
                if (!crates.ContainsKey(g)) return;
            }

            won = true;
            if (feedbackChannel != null)
            {
                feedbackChannel.RequestCameraShake(0.4f);
                feedbackChannel.SpawnWords("FUNKY VICTORY!", heroTransform, new Color(1f, 0.88f, 0.22f));
            }
            if (gameManager != null && gameManager.EventChannel != null)
            {
                gameManager.EventChannel.Raise("prototype.won");
            }
        }

        private bool IsInside(Vector2Int c) =>
            activeLevel != null && c.x >= 0 && c.y >= 0 && c.x < activeLevel.columns && c.y < activeLevel.rows;

        private Vector3 CellWorldPosition(Vector2Int c, float y) =>
            activeLevel.origin + new Vector3(c.x * activeLevel.cellSize, y, c.y * activeLevel.cellSize);

        private static void PunchTransform(Transform t, float strength)
        {
            if (t == null) return;
            TransformPunch p = t.GetComponent<TransformPunch>();
            if (p == null) p = t.gameObject.AddComponent<TransformPunch>();
            p.TriggerPunch(strength, 0.13f);
        }
    }
}
