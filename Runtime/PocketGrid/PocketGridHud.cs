using System.Collections.Generic;
using System.Text;
using PocketGrid.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PocketGrid.Runtime
{
    /// <summary>
    /// Lightweight PICO-8 inspired runtime HUD & mini-pause overlay for PocketGrid Lite.
    /// Shows Room title, HP / Coins / Keys, controls hint, Victory/Defeat modal, and Esc pause with SFX slider.
    /// </summary>
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/Setup.png")]
    public sealed class PocketGridHud : MonoBehaviour
    {
        private enum RunState { Playing, Paused, Won, Lost }

        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private IntVariable coins;
        [SerializeField] private IntVariable health;
        [SerializeField] private StringSetVariable keys;
        [SerializeField] private LevelEventChannel eventChannel;
        [SerializeField] private bool isPuzzleMode;

        private OverlayUI.OverlayHandle hudHandle;
        private PocketGridFeedbackPresenter feedbackPresenter;

        private Label titleLabel;
        private Label statsLabel;
        private Label controlsLabel;

        private VisualElement modalBackdrop;
        private Label modalTitle;
        private Label modalSub;
        private Button resumeButton;
        private Button restartButton;
        private Button nextButton;
        private VisualElement volumeRow;
        private Slider volumeSlider;
        private Label volumeValueLabel;

        private InputAction restartAction;
        private InputAction pauseAction;
        private RunState state = RunState.Playing;
        private readonly StringBuilder statsBuilder = new StringBuilder(64);

        private IntVariable ActiveCoins => gameManager != null && gameManager.PlayerData != null ? gameManager.PlayerData.coins : coins;
        private IntVariable ActiveHealth => gameManager != null && gameManager.PlayerData != null ? gameManager.PlayerData.health : health;
        private StringSetVariable ActiveKeys => gameManager != null && gameManager.PlayerData != null ? gameManager.PlayerData.keys : keys;

        public void ConfigureReferences(
            GameManager manager,
            IntVariable coinsVar,
            IntVariable healthVar,
            StringSetVariable keysVar,
            LevelEventChannel levelEvents,
            bool puzzleMode = false)
        {
            Unsubscribe();
            gameManager = manager;
            coins = coinsVar;
            health = healthVar;
            keys = keysVar;
            eventChannel = levelEvents;
            isPuzzleMode = puzzleMode;
            if (feedbackPresenter != null && gameManager != null && gameManager.FeedbackChannel != null)
                feedbackPresenter.SetChannel(gameManager.FeedbackChannel);
            Subscribe();
            RefreshHud();
        }

        private void Awake()
        {
            if (gameManager == null) gameManager = GetComponent<GameManager>();
            feedbackPresenter = GetComponent<PocketGridFeedbackPresenter>();
            if (feedbackPresenter == null) feedbackPresenter = gameObject.AddComponent<PocketGridFeedbackPresenter>();
            if (gameManager != null && gameManager.FeedbackChannel != null)
                feedbackPresenter.SetChannel(gameManager.FeedbackChannel);

            restartAction = new InputAction("Restart", InputActionType.Button);
            restartAction.AddBinding("<Keyboard>/r");
            restartAction.AddBinding("<Gamepad>/select");
            restartAction.performed += _ => RestartRun();

            pauseAction = new InputAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
            pauseAction.performed += _ => TogglePause();

            BuildUi();
        }

        private void OnEnable()
        {
            restartAction?.Enable();
            pauseAction?.Enable();
            Subscribe();
            RefreshHud();
        }

        private void OnDisable()
        {
            restartAction?.Disable();
            pauseAction?.Disable();
            Unsubscribe();
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (gameManager != null) gameManager.InputBlocked = false;
        }

        private void OnDestroy()
        {
            restartAction?.Dispose();
            pauseAction?.Dispose();
            hudHandle?.Dispose();
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private void Subscribe()
        {
            if (ActiveHealth != null) ActiveHealth.Changed += HandleHealthChanged;
            if (ActiveCoins != null) ActiveCoins.Changed += HandleStatChanged;
            if (ActiveKeys != null) ActiveKeys.Changed += HandleKeysChanged;
            if (eventChannel != null) eventChannel.Raised += HandleLevelEvent;
            if (gameManager != null) gameManager.LevelLoaded += HandleLevelLoaded;
        }

        private void Unsubscribe()
        {
            if (ActiveHealth != null) ActiveHealth.Changed -= HandleHealthChanged;
            if (ActiveCoins != null) ActiveCoins.Changed -= HandleStatChanged;
            if (ActiveKeys != null) ActiveKeys.Changed -= HandleKeysChanged;
            if (eventChannel != null) eventChannel.Raised -= HandleLevelEvent;
            if (gameManager != null) gameManager.LevelLoaded -= HandleLevelLoaded;
        }

        private void HandleStatChanged(int _) => RefreshHud();
        private void HandleKeysChanged(IReadOnlyCollection<string> _) => RefreshHud();

        private void HandleHealthChanged(int newHp)
        {
            RefreshHud();
            if (state == RunState.Playing && !isPuzzleMode && newHp <= 0)
            {
                SetState(RunState.Lost, "DEFEATED", "Press R or click Restart to try again.");
            }
        }

        private void HandleLevelLoaded(LevelDefinition _)
        {
            SetState(RunState.Playing);
            RefreshHud();
        }

        private void HandleLevelEvent(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            if (eventName == "prototype.won" || eventName == "pocketgrid.won" || eventName == "chest.opened")
            {
                SetState(RunState.Won, "ROOM CLEARED!", "You completed this PocketGrid room.");
            }
            else if (eventName == "key.collected")
            {
                feedbackPresenter?.ShowToast("Golden Key Collected!", ToastPosition.Top, 1.6f, tint: new Color(1f, 0.85f, 0.28f));
            }
        }

        private void TogglePause()
        {
            if (state == RunState.Playing)
                SetState(RunState.Paused, "PAUSED", "PocketGrid Lite");
            else if (state == RunState.Paused)
                SetState(RunState.Playing);
        }

        private void RestartRun()
        {
            SetState(RunState.Playing);
            if (gameManager != null)
            {
                gameManager.ResetRunState();
                gameManager.ReloadCurrentLevel();
            }
        }

        private void LoadNextRoom()
        {
            SetState(RunState.Playing);
            if (gameManager != null) gameManager.LoadNextLevel();
        }

        private void SetState(RunState next, string title = null, string subtitle = null)
        {
            state = next;
            bool blocked = state != RunState.Playing;
            if (gameManager != null) gameManager.InputBlocked = blocked;
            Time.timeScale = state == RunState.Paused ? 0f : 1f;

            if (modalBackdrop == null) return;
            modalBackdrop.style.display = blocked ? DisplayStyle.Flex : DisplayStyle.None;
            if (!blocked) return;

            modalTitle.text = title ?? "PAUSED";
            modalSub.text = subtitle ?? "";
            resumeButton.style.display = state == RunState.Paused ? DisplayStyle.Flex : DisplayStyle.None;
            volumeRow.style.display = state == RunState.Paused ? DisplayStyle.Flex : DisplayStyle.None;

            bool hasNextRoom = gameManager != null && gameManager.Database != null &&
                               gameManager.Database.levels.Count > 1 &&
                               gameManager.CurrentLevelIndex + 1 < gameManager.Database.levels.Count;
            nextButton.style.display = state == RunState.Won && hasNextRoom ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshHud()
        {
            if (titleLabel == null || statsLabel == null) return;

            string gameTitle = gameManager != null && gameManager.Database != null ? gameManager.Database.gameTitle : "PocketGrid";
            string roomName = gameManager != null && gameManager.CurrentLevel != null ? gameManager.CurrentLevel.displayName : "";
            titleLabel.text = string.IsNullOrEmpty(roomName) ? gameTitle : $"{gameTitle}  ·  {roomName}";

            statsBuilder.Clear();
            if (!isPuzzleMode)
            {
                if (ActiveHealth != null) statsBuilder.Append("HP ").Append(ActiveHealth.Value).Append("   ");
                if (ActiveCoins != null) statsBuilder.Append("COINS ").Append(ActiveCoins.Value).Append("   ");
                if (ActiveKeys != null) statsBuilder.Append("KEYS ").Append(ActiveKeys.Count);
            }
            else
            {
                statsBuilder.Append("PUZZLE MODE");
            }
            statsLabel.text = statsBuilder.ToString().TrimEnd();

            if (controlsLabel != null)
            {
                controlsLabel.text = isPuzzleMode
                    ? "WASD / Arrows: Move & Push   ·   Z: Undo   ·   R: Restart   ·   Esc: Pause"
                    : "WASD: Move   ·   Space / Click: Slash   ·   Shift: Dash   ·   E: Interact   ·   R: Restart   ·   Esc: Pause";
            }
        }

        private void BuildUi()
        {
            hudHandle = OverlayUI.CreateDocument(transform, "PocketGridHUD_UITK", 10, blockInput: false);
            var root = hudHandle.Root;

            var topBar = new VisualElement();
            topBar.AddToClassList("pg-hud-topbar");
            topBar.pickingMode = PickingMode.Ignore;

            titleLabel = new Label("PocketGrid");
            titleLabel.AddToClassList("pg-hud-title");
            topBar.Add(titleLabel);

            statsLabel = new Label("");
            statsLabel.AddToClassList("pg-hud-stats");
            topBar.Add(statsLabel);
            root.Add(topBar);

            controlsLabel = new Label("");
            controlsLabel.AddToClassList("pg-hud-controls");
            controlsLabel.pickingMode = PickingMode.Ignore;
            root.Add(controlsLabel);

            // Modal Backdrop (Pause / Win / Lose)
            modalBackdrop = new VisualElement();
            modalBackdrop.AddToClassList("pg-modal-backdrop");
            modalBackdrop.style.display = DisplayStyle.None;

            var card = new VisualElement();
            card.AddToClassList("pg-modal-card");

            modalTitle = new Label("PAUSED");
            modalTitle.AddToClassList("pg-modal-title");
            card.Add(modalTitle);

            modalSub = new Label("");
            modalSub.AddToClassList("pg-modal-sub");
            card.Add(modalSub);

            volumeRow = new VisualElement();
            volumeRow.AddToClassList("pg-modal-slider-row");
            var volLbl = new Label("SFX Volume");
            volLbl.style.color = new Color(0.85f, 0.9f, 0.88f);
            volumeRow.Add(volLbl);

            volumeSlider = new Slider(0f, 1f) { value = AudioPoolPlayer.MasterSfxVolume };
            volumeSlider.style.flexGrow = 1;
            volumeSlider.style.marginLeft = 12;
            volumeSlider.style.marginRight = 8;
            volumeValueLabel = new Label($"{Mathf.RoundToInt(AudioPoolPlayer.MasterSfxVolume * 100f)}%");
            volumeValueLabel.style.width = 40;
            volumeValueLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            volumeSlider.RegisterValueChangedCallback(evt =>
            {
                AudioPoolPlayer.MasterSfxVolume = evt.newValue;
                volumeValueLabel.text = $"{Mathf.RoundToInt(evt.newValue * 100f)}%";
            });
            volumeRow.Add(volumeSlider);
            volumeRow.Add(volumeValueLabel);
            card.Add(volumeRow);

            resumeButton = new Button(() => SetState(RunState.Playing)) { text = "Resume" };
            resumeButton.AddToClassList("pg-modal-btn");
            resumeButton.AddToClassList("pg-modal-btn-primary");
            card.Add(resumeButton);

            nextButton = new Button(LoadNextRoom) { text = "Next Room" };
            nextButton.AddToClassList("pg-modal-btn");
            nextButton.AddToClassList("pg-modal-btn-primary");
            card.Add(nextButton);

            restartButton = new Button(RestartRun) { text = "Restart Room (R)" };
            restartButton.AddToClassList("pg-modal-btn");
            card.Add(restartButton);

            modalBackdrop.Add(card);
            root.Add(modalBackdrop);
        }
    }
}
