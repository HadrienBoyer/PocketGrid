using TappyTale.GameEditor.Data;
using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Zero-NavMesh juicy dungeon enemy controller (Slime / Goblin) that works identically
    /// in both TopDown2D and 3D Dungeon modes. Patrols, chases the Hero, hops with squash-and-stretch,
    /// flashes white and gets knocked back on sword hits.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class DungeonEnemyController : MonoBehaviour
    {
        [SerializeField] private HotspotRuntimeSet activeHotspots;
        [SerializeField] private float aggroRange = 8.5f;
        [SerializeField] private float patrolSpeed = 1.6f;
        [SerializeField] private float chaseSpeed = 2.8f;
        [SerializeField] private float hopFrequency = 6.5f;
        [SerializeField] private float hopScaleAmount = 0.14f;
        [SerializeField] private bool isTopDown2D;

        private CharacterController controller;
        private HotspotRuntimeBinding binding;
        private HitFlashEffect hitFlash;
        private Transform visualChild;

        private Transform playerTarget;
        private Vector3 patrolDir;
        private float patrolTimer;
        private Vector3 knockbackVelocity;
        private float stunTimer;
        private float contactCooldown;
        private float hopPhase;
        private Vector3 visualBaseScale = Vector3.one;

        public void Configure(HotspotRuntimeSet set, bool topDown2D)
        {
            activeHotspots = set;
            isTopDown2D = topDown2D;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            binding = GetComponent<HotspotRuntimeBinding>();
            hitFlash = GetComponent<HitFlashEffect>();
            if (hitFlash == null) hitFlash = gameObject.AddComponent<HitFlashEffect>();

            if (transform.childCount > 0)
            {
                visualChild = transform.GetChild(0);
                visualBaseScale = visualChild.localScale;
            }
            hopPhase = Random.Range(0f, Mathf.PI * 2f);
            PickNewPatrolDirection();
        }

        private void Start()
        {
            if (binding != null && binding.Definition is EnemyDefinition enemyDef && enemyDef.moveSpeed > 0.1f)
            {
                chaseSpeed = enemyDef.moveSpeed;
                patrolSpeed = Mathf.Max(1f, enemyDef.moveSpeed * 0.55f);
            }
        }

        public void ApplyKnockback(Vector3 fromPosition, float force = 10f)
        {
            Vector3 push = transform.position - fromPosition;
            push.y = 0f;
            if (push.sqrMagnitude < 0.001f) push = Vector3.forward;
            push.Normalize();

            knockbackVelocity = push * force;
            stunTimer = 0.18f;
            if (hitFlash != null) hitFlash.TriggerFlash(0.12f, Color.white);
        }

        private void Update()
        {
            if (binding != null && binding.Manager != null &&
                (binding.Manager.PrototypeInputBlocked || binding.Manager.DialogueBlocksPlayer))
                return;

            float dt = Time.deltaTime;
            if (contactCooldown > 0f) contactCooldown -= dt;
            if (stunTimer > 0f) stunTimer -= dt;

            Vector3 moveVel = Vector3.zero;

            if (knockbackVelocity.sqrMagnitude > 0.04f)
            {
                moveVel = knockbackVelocity;
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 36f * dt);
            }
            else if (stunTimer <= 0f)
            {
                FindPlayerIfNeeded();
                bool chasing = false;
                if (playerTarget != null)
                {
                    Vector3 toPlayer = playerTarget.position - transform.position;
                    toPlayer.y = 0f;
                    float distSq = toPlayer.sqrMagnitude;
                    if (distSq <= aggroRange * aggroRange && distSq > 0.04f)
                    {
                        chasing = true;
                        Vector3 dir = toPlayer.normalized;
                        moveVel = dir * chaseSpeed;
                        if (!isTopDown2D)
                        {
                            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 480f * dt);
                        }
                    }
                }

                if (!chasing)
                {
                    patrolTimer -= dt;
                    if (patrolTimer <= 0f) PickNewPatrolDirection();
                    moveVel = patrolDir * patrolSpeed;
                }
            }

            Vector3 motion = new Vector3(moveVel.x, -6f, moveVel.z) * dt;
            CollisionFlags flags = controller.Move(motion);
            if ((flags & CollisionFlags.Sides) != 0 && stunTimer <= 0f)
            {
                patrolDir = -patrolDir;
                patrolTimer = 0.6f;
            }

            AnimateHop(dt, moveVel.sqrMagnitude > 0.1f);
        }

        private void AnimateHop(float dt, bool moving)
        {
            if (visualChild == null) return;
            hopPhase += dt * (moving ? hopFrequency : hopFrequency * 0.45f);
            float pulse = Mathf.Sin(hopPhase) * hopScaleAmount;
            if (isTopDown2D)
            {
                visualChild.localScale = new Vector3(
                    visualBaseScale.x * (1f + pulse),
                    visualBaseScale.y * (1f - pulse),
                    visualBaseScale.z);
            }
            else
            {
                visualChild.localScale = new Vector3(
                    visualBaseScale.x * (1f - pulse * 0.6f),
                    visualBaseScale.y * (1f + pulse * 1.1f),
                    visualBaseScale.z * (1f - pulse * 0.6f));
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (contactCooldown > 0f || binding == null || binding.CurrentHealth <= 0) return;
            HotspotRuntimeBinding other = hit.collider.GetComponentInParent<HotspotRuntimeBinding>();
            if (other == null || other.Definition == null || other.Definition.Kind != HotspotKind.Player) return;

            GameManager manager = binding.Manager;
            if (manager == null) return;

            int dmg = binding.Definition is EnemyDefinition e ? e.contactDamage : 1;
            if (manager.TryDamagePrototypePlayer(dmg, other.transform))
            {
                contactCooldown = 0.85f;
                var player2D = other.GetComponent<TopDown2DPlayerController>();
                if (player2D != null) player2D.NotifyDamaged(transform.position);
                var playerFlash = other.GetComponent<HitFlashEffect>();
                if (playerFlash != null)
                {
                    playerFlash.TriggerFlash(0.12f, new Color(1f, 0.35f, 0.35f));
                    playerFlash.TriggerInvulnerabilityBlink(0.7f);
                }
                if (manager.FeedbackChannel != null)
                {
                    manager.FeedbackChannel.RequestCameraShake(isTopDown2D ? 0.25f : 0.48f);
                }
                ApplyKnockback(other.transform.position, 5.5f);
            }
        }

        private void FindPlayerIfNeeded()
        {
            if (playerTarget != null && playerTarget.gameObject.activeInHierarchy) return;
            if (activeHotspots == null) return;
            HotspotRuntimeBinding player = activeHotspots.FindFirstOfKind(HotspotKind.Player);
            playerTarget = player != null ? player.transform : null;
        }

        private void PickNewPatrolDirection()
        {
            patrolTimer = Random.Range(1.0f, 2.2f);
            int dirIndex = Random.Range(0, 5);
            patrolDir = dirIndex switch
            {
                0 => Vector3.forward,
                1 => Vector3.back,
                2 => Vector3.left,
                3 => Vector3.right,
                _ => Vector3.zero
            };
        }
    }
}
