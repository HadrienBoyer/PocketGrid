using System.Collections;
using TappyTale.GameEditor.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Retro Zelda-inspired top-down 2D player controller on the XZ grid plane.
    /// Snappy cardinal/8-way movement, sweeping 2D sword slash with micro hit-stop,
    /// quick dash with dust puffs, contextual interact, and retro invulnerability blink.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class TopDown2DPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HotspotRuntimeSet activeHotspots;
        [SerializeField] private FeedbackEventChannel feedbackChannel;
        [SerializeField] private PrototypeFeedbackPaletteSO feedbackPalette;

        [Header("Retro Top-Down Movement")]
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float dashSpeed = 14.5f;
        [SerializeField] private float dashDuration = 0.13f;
        [SerializeField] private float dashCooldown = 0.42f;

        [Header("Sword Slash")]
        [SerializeField] private int attackDamage = 1;
        [SerializeField] private float attackRange = 1.55f;
        [SerializeField] private float attackRadius = 1.25f;
        [SerializeField] private float attackCooldown = 0.26f;
        [SerializeField] private float hitStopSeconds = 0.032f;

        private CharacterController controller;
        private HotspotRuntimeBinding selfBinding;
        private TransformPunch punch;
        private HitFlashEffect hitFlash;
        private Transform visualChild;

        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction dashAction;
        private InputAction interactAction;

        private Vector3 facingDirection = Vector3.back;
        private Vector3 knockbackVelocity;
        private float dashTimer;
        private float dashCooldownTimer;
        private Vector3 dashDirection;
        private float attackCooldownTimer;
        private float walkBobPhase;
        private Vector3 visualBaseScale = Vector3.one;

        private readonly Collider[] hitBuffer = new Collider[16];

        private bool InputBlocked => SceneFlow.IsLoading ||
            (selfBinding != null && selfBinding.Manager != null &&
             (selfBinding.Manager.PrototypeInputBlocked || selfBinding.Manager.DialogueBlocksPlayer));

        public void ConfigureReferences(HotspotRuntimeSet set, FeedbackEventChannel feedback, PrototypeFeedbackPaletteSO palette)
        {
            activeHotspots = set;
            feedbackChannel = feedback;
            feedbackPalette = palette;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            selfBinding = GetComponent<HotspotRuntimeBinding>();
            punch = GetComponent<TransformPunch>();
            if (punch == null) punch = gameObject.AddComponent<TransformPunch>();
            hitFlash = GetComponent<HitFlashEffect>();
            if (hitFlash == null) hitFlash = gameObject.AddComponent<HitFlashEffect>();

            if (transform.childCount > 0)
            {
                visualChild = transform.GetChild(0);
                visualBaseScale = visualChild.localScale;
            }

            SetupInputActions();
        }

        private void Start()
        {
            if (selfBinding == null) selfBinding = GetComponent<HotspotRuntimeBinding>();
            if (selfBinding != null && selfBinding.Definition is PlayerDefinition def)
            {
                if (def.moveSpeed > 0.1f) moveSpeed = def.moveSpeed;
                if (def.attackDamage > 0) attackDamage = def.attackDamage;
            }
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            attackAction?.Enable();
            dashAction?.Enable();
            interactAction?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            attackAction?.Disable();
            dashAction?.Disable();
            interactAction?.Disable();
        }

        private void OnDestroy()
        {
            if (attackAction != null) attackAction.performed -= HandleAttack;
            if (dashAction != null) dashAction.performed -= HandleDash;
            if (interactAction != null) interactAction.performed -= HandleInteract;
            moveAction?.Dispose();
            attackAction?.Dispose();
            dashAction?.Dispose();
            interactAction?.Dispose();
        }

        private void SetupInputActions()
        {
            moveAction = new InputAction("Move2D", InputActionType.Value);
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

            attackAction = new InputAction("SwordSlash", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/space");
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Keyboard>/z");
            attackAction.AddBinding("<Mouse>/leftButton");
            attackAction.AddBinding("<Gamepad>/buttonWest");
            attackAction.performed += HandleAttack;

            dashAction = new InputAction("Dash2D", InputActionType.Button);
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding("<Keyboard>/k");
            dashAction.AddBinding("<Mouse>/rightButton");
            dashAction.AddBinding("<Gamepad>/buttonEast");
            dashAction.performed += HandleDash;

            interactAction = new InputAction("Interact2D", InputActionType.Button);
            interactAction.AddBinding("<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/buttonSouth");
            interactAction.performed += HandleInteract;
        }

        public void NotifyDamaged(Vector3 attackerPosition)
        {
            Vector3 push = transform.position - attackerPosition;
            push.y = 0f;
            if (push.sqrMagnitude < 0.001f) push = -facingDirection;
            knockbackVelocity = push.normalized * 9.5f;
        }

        private void HandleDash(InputAction.CallbackContext ctx)
        {
            if (InputBlocked || dashCooldownTimer > 0f || dashTimer > 0f) return;

            Vector2 raw = moveAction.ReadValue<Vector2>();
            Vector3 dir = raw.sqrMagnitude > 0.04f ? new Vector3(raw.x, 0f, raw.y).normalized : facingDirection;
            dashDirection = dir;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;

            if (punch != null) punch.TriggerPunch(0.24f, 0.12f);
            if (feedbackChannel != null && feedbackPalette != null && feedbackPalette.onPlayerDash != null)
            {
                feedbackChannel.Play(feedbackPalette.onPlayerDash, transform.position, transform);
            }
        }

        private void HandleAttack(InputAction.CallbackContext ctx)
        {
            if (InputBlocked || attackCooldownTimer > 0f) return;

            Vector2 raw = moveAction.ReadValue<Vector2>();
            if (raw.sqrMagnitude > 0.04f)
            {
                facingDirection = SnapToCardinalIfClose(new Vector3(raw.x, 0f, raw.y).normalized);
            }

            attackCooldownTimer = attackCooldown;
            if (punch != null) punch.TriggerPunch(0.22f, 0.11f);

            DungeonSwordSlashVfx.Spawn(transform.position, facingDirection, is3D: false, new Color(0.95f, 0.98f, 1f));

            if (feedbackChannel != null && feedbackPalette != null && feedbackPalette.onPlayerAttack != null)
            {
                feedbackChannel.Play(feedbackPalette.onPlayerAttack, transform.position + facingDirection * 0.9f, null);
            }

            Vector3 center = transform.position + facingDirection * (attackRange * 0.65f) + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(center, attackRadius, hitBuffer, ~0, QueryTriggerInteraction.Collide);
            bool hitAny = false;

            for (int i = 0; i < count; i++)
            {
                Collider col = hitBuffer[i];
                if (col == null) continue;
                HotspotRuntimeBinding target = col.GetComponentInParent<HotspotRuntimeBinding>();
                if (target == null || target == selfBinding || target.Definition == null) continue;

                if (target.Definition.Kind == HotspotKind.Enemy || target.Definition.Kind == HotspotKind.Boss)
                {
                    if (target.CurrentHealth <= 0) continue;
                    hitAny = true;

                    var enemyCtrl = target.GetComponent<DungeonEnemyController>();
                    if (enemyCtrl != null) enemyCtrl.ApplyKnockback(transform.position, 10.5f);

                    bool defeated = target.ApplyDamage(attackDamage);
                    if (!defeated && feedbackChannel != null && feedbackPalette != null && feedbackPalette.onEnemyHit != null)
                    {
                        feedbackChannel.Play(feedbackPalette.onEnemyHit, target.transform.position + Vector3.up * 0.4f, target.transform);
                    }
                }
            }

            if (hitAny)
            {
                if (feedbackChannel != null) feedbackChannel.RequestCameraShake(0.22f);
                if (hitStopSeconds > 0f) StartCoroutine(MicroHitStop(hitStopSeconds));
            }
        }

        private IEnumerator MicroHitStop(float seconds)
        {
            float prev = Time.timeScale;
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = prev > 0.01f ? prev : 1f;
        }

        private void HandleInteract(InputAction.CallbackContext ctx)
        {
            if (InputBlocked || activeHotspots == null) return;

            HotspotRuntimeBinding best = null;
            float bestDistSq = float.MaxValue;
            Vector3 pos = transform.position;
            var items = activeHotspots.Items;

            for (int i = 0; i < items.Count; i++)
            {
                HotspotRuntimeBinding item = items[i];
                if (item == null || item == selfBinding) continue;
                HotspotTriggerSensor sensor = item.GetComponent<HotspotTriggerSensor>();
                if (sensor == null || sensor.Mode != HotspotSensorMode.InteractPrompt || !sensor.PlayerInRange) continue;

                float d = (item.transform.position - pos).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    best = item;
                }
            }

            if (best != null) best.Activate();
        }

        private void Update()
        {
            if (InputBlocked) return;
            float dt = Time.deltaTime;
            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
            if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;

            Vector2 raw = moveAction.ReadValue<Vector2>();
            Vector3 moveDir = raw.sqrMagnitude > 0.02f ? new Vector3(raw.x, 0f, raw.y).normalized : Vector3.zero;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                facingDirection = SnapToCardinalIfClose(moveDir);
            }

            Vector3 velocity;
            if (knockbackVelocity.sqrMagnitude > 0.04f)
            {
                velocity = knockbackVelocity;
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 38f * dt);
            }
            else if (dashTimer > 0f)
            {
                dashTimer -= dt;
                velocity = dashDirection * dashSpeed;
            }
            else
            {
                velocity = moveDir * moveSpeed;
            }

            controller.Move(new Vector3(velocity.x, -8f, velocity.z) * dt);
            AnimateRetroWalk(dt, moveDir.sqrMagnitude > 0.01f, raw.x);
        }

        private void AnimateRetroWalk(float dt, bool moving, float horizontal)
        {
            if (visualChild == null) return;
            float flipX = horizontal < -0.1f ? -1f : horizontal > 0.1f ? 1f : Mathf.Sign(visualChild.localScale.x);
            if (Mathf.Abs(flipX) < 0.5f) flipX = 1f;

            if (moving)
            {
                walkBobPhase += dt * 16f;
                float s = Mathf.Sin(walkBobPhase) * 0.08f;
                visualChild.localScale = new Vector3(
                    Mathf.Abs(visualBaseScale.x) * flipX * (1f + s),
                    visualBaseScale.y * (1f - s),
                    visualBaseScale.z);
            }
            else
            {
                visualChild.localScale = new Vector3(
                    Mathf.Abs(visualBaseScale.x) * flipX,
                    visualBaseScale.y,
                    visualBaseScale.z);
            }
        }

        private static Vector3 SnapToCardinalIfClose(Vector3 dir)
        {
            if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.z))
                return dir.x >= 0f ? Vector3.right : Vector3.left;
            return dir.z >= 0f ? Vector3.forward : Vector3.back;
        }
    }
}
