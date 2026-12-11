using UnityEngine;
using KullerinYolu.Combat;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.UI;

namespace KullerinYolu.Soldiers
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(HealthComponent))]
    public class SoldierAI2D : MonoBehaviour
    {
        [Header("Profile")]
        [SerializeField] private SoldierData profile;
        [SerializeField] private float evaluateRange = 6.5f;
        [SerializeField] private float attackRange = 1.55f;
        [SerializeField] private float attackCooldown = 0.95f;

        private Rigidbody2D rb;
        private HealthComponent health;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer badgeRenderer;
        private SpriteRenderer shadowRenderer;
        private PixelAnimator2D animator2D;
        private CharacterClipSet soldierClips;

        private SoldierBehaviorState currentState = SoldierBehaviorState.Neutral;
        private SoldierBehaviorState? forcedOutcomeOnApproach;
        private float attackTimer;
        private float fleeTimer;
        private int facingDir = 1;
        private float slotOffset = -2f;
        private bool hasEvaluated;
        private bool isDying;

        public SoldierBehaviorState CurrentState => currentState;
        public HealthComponent Health => health;
        public bool IsAlive => !isDying && currentState != SoldierBehaviorState.Dead && currentState != SoldierBehaviorState.Fleeing && health != null && health.IsAlive;
        public bool IsDrawingAggro => currentState == SoldierBehaviorState.Sacrificing && IsAlive;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 1.95f);
            box.offset = new Vector2(0f, 0.975f);

            health = GetComponent<HealthComponent>();
            health.OnDied += HandleDied;

            SetupVisuals();
        }

        public void Initialize(SoldierData data, float followOffset = -2.0f, SoldierBehaviorState? forcedApproachOutcome = null)
        {
            profile = data;
            slotOffset = followOffset;
            forcedOutcomeOnApproach = forcedApproachOutcome;

            float hp = profile != null ? profile.MaxHealth : 70f;
            health.Configure(Faction.Neutral, hp, 0.2f, false);

            SoldierBehaviorState startState = profile != null ? profile.InitialState : SoldierBehaviorState.Neutral;
            ApplyState(startState, false);
        }

        private void SetupVisuals()
        {
            soldierClips = PixelSpriteLibrary.GetSoldierClips();

            if (bodyRenderer == null)
            {
                GameObject vis = new GameObject("Visual");
                vis.transform.SetParent(transform, false);
                bodyRenderer = vis.AddComponent<SpriteRenderer>();
                if (soldierClips != null && soldierClips.Idle != null && soldierClips.Idle.Length > 0)
                {
                    bodyRenderer.sprite = soldierClips.Idle[0];
                }
                else
                {
                    bodyRenderer.sprite = ProceduralSpriteFactory.GetSoldierSprite();
                }
                bodyRenderer.sortingOrder = 5;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bodyRenderer);
            }

            animator2D = gameObject.AddComponent<PixelAnimator2D>();
            animator2D.Setup(bodyRenderer);
            if (soldierClips != null)
            {
                animator2D.Play("Idle", soldierClips.Idle, 6f, true);
            }

            if (badgeRenderer == null)
            {
                GameObject badge = new GameObject("StateBadge");
                badge.transform.SetParent(transform, false);
                badge.transform.localPosition = new Vector3(0f, 2.35f, 0f);
                badge.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
                badgeRenderer = badge.AddComponent<SpriteRenderer>();
                badgeRenderer.sprite = PixelSpriteLibrary.GetEmberSprite() ?? ProceduralSpriteFactory.GetRectSprite();
                badgeRenderer.sortingOrder = 9;
                ProceduralSpriteFactory.ApplyDefaultMaterial(badgeRenderer);
            }

            if (shadowRenderer == null)
            {
                GameObject shadowObj = new GameObject("ContactShadow");
                shadowObj.transform.SetParent(transform, false);
                shadowObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                shadowObj.transform.localScale = new Vector3(0.88f, 0.78f, 1f);
                shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                shadowRenderer.sprite = PixelSpriteLibrary.GetShadowSprite();
                shadowRenderer.sortingOrder = 2;
                ProceduralSpriteFactory.ApplyDefaultMaterial(shadowRenderer);
            }
        }

        private void Update()
        {
            if (isDying || currentState == SoldierBehaviorState.Dead) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (animator2D != null && soldierClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", soldierClips.Idle, 6f, true);
                }
                return;
            }

            if (attackTimer > 0f) attackTimer -= Time.deltaTime;

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();

            switch (currentState)
            {
                case SoldierBehaviorState.Neutral:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (animator2D != null && soldierClips != null) animator2D.Play("Idle", soldierClips.Idle, 6f, true);
                    if (knight != null && !hasEvaluated && Vector2.Distance(transform.position, knight.transform.position) <= evaluateRange)
                    {
                        EvaluateKnightApproach();
                    }
                    break;

                case SoldierBehaviorState.Ally:
                    UpdateAllyBehavior(knight);
                    break;

                case SoldierBehaviorState.Fleeing:
                    UpdateFleeBehavior();
                    break;

                case SoldierBehaviorState.Betrayed:
                    UpdateBetrayedBehavior(knight);
                    break;

                case SoldierBehaviorState.Sacrificing:
                    UpdateSacrificeBehavior();
                    break;
            }
        }

        private void EvaluateKnightApproach()
        {
            hasEvaluated = true;
            if (forcedOutcomeOnApproach.HasValue)
            {
                ApplyState(forcedOutcomeOnApproach.Value, true);
                return;
            }

            float loyalty = profile != null ? profile.BaseLoyalty : 0.5f;
            float courage = profile != null ? profile.BaseCourage : 0.5f;
            float bias = GameManager.Instance != null ? GameManager.Instance.Humanity.GetModifiers().SoldierTrustBias : 0f;

            float score = loyalty * 0.65f + courage * 0.35f + bias;
            if (score >= 0.52f)
            {
                ApplyState(SoldierBehaviorState.Ally, true);
            }
            else if (score >= 0.25f)
            {
                ApplyState(SoldierBehaviorState.Fleeing, true);
            }
            else
            {
                ApplyState(SoldierBehaviorState.Betrayed, true);
            }
        }

        private void UpdateAllyBehavior(KnightController2D knight)
        {
            EnemyController2D nearestEnemy = FindNearestEnemy(10f);
            if (nearestEnemy != null && nearestEnemy.Health.IsAlive)
            {
                MoveAndAttackTarget(nearestEnemy.transform, nearestEnemy.Health);
                return;
            }

            if (knight != null)
            {
                float desiredX = knight.transform.position.x + slotOffset;
                float dx = desiredX - transform.position.x;
                if (Mathf.Abs(dx) > 0.45f)
                {
                    float speed = profile != null ? profile.MoveSpeed : 4.4f;
                    SetFacing(dx > 0f ? 1 : -1);
                    rb.linearVelocity = new Vector2(facingDir * speed, rb.linearVelocity.y);
                    if (animator2D != null && soldierClips != null && !animator2D.IsLocked)
                    {
                        animator2D.Play("Walk", soldierClips.Walk, 10f, true);
                    }
                }
                else
                {
                    SetFacing(knight.FacingDirection);
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (animator2D != null && soldierClips != null && !animator2D.IsLocked)
                    {
                        animator2D.Play("Idle", soldierClips.Idle, 6f, true);
                    }
                }
            }
        }

        private void UpdateFleeBehavior()
        {
            fleeTimer += Time.deltaTime;
            float speed = (profile != null ? profile.MoveSpeed : 4.4f) * 1.45f;
            SetFacing(-1);
            rb.linearVelocity = new Vector2(-speed, rb.linearVelocity.y);
            if (animator2D != null && soldierClips != null)
            {
                animator2D.Play("Flee", soldierClips.Flee, 12f, true);
            }

            if (fleeTimer >= 3.5f)
            {
                gameObject.SetActive(false);
            }
        }

        private void UpdateBetrayedBehavior(KnightController2D knight)
        {
            if (knight == null || !knight.Health.IsAlive)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            MoveAndAttackTarget(knight.transform, knight.Health);
        }

        private void UpdateSacrificeBehavior()
        {
            EnemyController2D enemy = FindNearestEnemy(16f);
            if (enemy != null && enemy.Health.IsAlive)
            {
                MoveAndAttackTarget(enemy.transform, enemy.Health);
            }
            else
            {
                float speed = profile != null ? profile.MoveSpeed : 4.4f;
                SetFacing(1);
                rb.linearVelocity = new Vector2(speed * 0.7f, rb.linearVelocity.y);
            }
        }

        private void MoveAndAttackTarget(Transform target, HealthComponent targetHealth)
        {
            float dx = target.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float speed = profile != null ? profile.MoveSpeed : 4.4f;

            if (Mathf.Abs(dx) > 0.05f)
            {
                SetFacing(dx > 0f ? 1 : -1);
            }

            if (absDx <= attackRange)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (attackTimer <= 0f)
                {
                    PerformMeleeStrike(targetHealth);
                }
                else if (animator2D != null && soldierClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", soldierClips.Idle, 6f, true);
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(facingDir * speed, rb.linearVelocity.y);
                if (animator2D != null && soldierClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Walk", soldierClips.Walk, 10f, true);
                }
            }
        }

        private void PerformMeleeStrike(HealthComponent directTarget)
        {
            attackTimer = attackCooldown;
            float dmg = profile != null ? profile.AttackDamage : 14f;
            bool isBetrayer = currentState == SoldierBehaviorState.Betrayed;

            if (animator2D != null && soldierClips != null)
            {
                animator2D.PlayOnce("Attack", soldierClips.Attack, 14f, 0.28f);
            }

            if (directTarget != null && directTarget.IsAlive && FactionUtility.AreHostile(health.Faction, directTarget.Faction))
            {
                directTarget.TakeDamage(new DamageInfo(
                    dmg,
                    new Vector2(facingDir * 3.8f, 1.5f),
                    health.Faction,
                    gameObject,
                    isBetrayer,
                    isBetrayer ? 7f : 0f));
            }

            Color slashTint = isBetrayer ? new Color(0.95f, 0.25f, 0.25f, 0.9f) : new Color(0.75f, 0.92f, 1f, 0.9f);
            Sprite[] frames = PixelSpriteLibrary.GetSlashFrames();
            if (frames != null && frames.Length > 0)
            {
                AnimatedEffect2D.Spawn(transform.position + new Vector3(facingDir * 0.75f, 1.0f, 0f), frames, slashTint, 20f, facingDir, 0.9f, 11);
            }
        }

        private EnemyController2D FindNearestEnemy(float maxDist)
        {
            EnemyController2D[] enemies = FindObjectsByType<EnemyController2D>();
            EnemyController2D best = null;
            float bestDist = maxDist;
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyController2D e = enemies[i];
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                float d = Vector2.Distance(transform.position, e.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }
            return best;
        }

        public void ForceRally()
        {
            hasEvaluated = true;
            ApplyState(SoldierBehaviorState.Ally, true);
        }

        public void ForceFlee()
        {
            hasEvaluated = true;
            ApplyState(SoldierBehaviorState.Fleeing, true);
        }

        public void ForceBetray()
        {
            hasEvaluated = true;
            ApplyState(SoldierBehaviorState.Betrayed, true);
        }

        public void ForceSacrifice()
        {
            hasEvaluated = true;
            ApplyState(SoldierBehaviorState.Sacrificing, true);
        }

        public void ApplyState(SoldierBehaviorState newState, bool showCallout)
        {
            currentState = newState;

            Color bodyColor = new Color(0.75f, 0.82f, 0.94f, 1f);
            Color badgeColor = new Color(0.6f, 0.65f, 0.72f, 0.9f);
            string callout = null;

            switch (newState)
            {
                case SoldierBehaviorState.Neutral:
                    health.SetFaction(Faction.Neutral);
                    health.SetBlockReductionProvider(null);
                    bodyColor = new Color(0.92f, 0.94f, 0.98f, 1f);
                    badgeColor = new Color(0.75f, 0.75f, 0.8f, 0.9f);
                    break;

                case SoldierBehaviorState.Ally:
                    health.SetFaction(Faction.KnightAndAllies);
                    health.SetBlockReductionProvider(null);
                    bodyColor = new Color(0.88f, 0.96f, 1f, 1f);
                    badgeColor = new Color(0.3f, 0.8f, 1f, 1f);
                    callout = profile != null ? profile.JoinLine : "Seninleyim!";
                    break;

                case SoldierBehaviorState.Fleeing:
                    health.SetFaction(Faction.Neutral);
                    fleeTimer = 0f;
                    bodyColor = new Color(0.74f, 0.74f, 0.78f, 0.92f);
                    badgeColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
                    callout = profile != null ? profile.FleeLine : "Kaçmalıyım!";
                    break;

                case SoldierBehaviorState.Betrayed:
                    health.SetFaction(Faction.Betrayers);
                    health.SetBlockReductionProvider(null);
                    bodyColor = new Color(1f, 0.62f, 0.62f, 1f);
                    badgeColor = new Color(0.95f, 0.18f, 0.18f, 1f);
                    callout = profile != null ? profile.BetrayLine : "Kral kazanacak!";
                    break;

                case SoldierBehaviorState.Sacrificing:
                    health.SetFaction(Faction.KnightAndAllies);
                    // Damage resistance so the sacrificing comrade visibly holds the enemy wave
                    health.SetBlockReductionProvider(() => 0.45f);
                    bodyColor = new Color(1f, 0.92f, 0.72f, 1f);
                    badgeColor = new Color(1f, 0.75f, 0.2f, 1f);
                    callout = profile != null ? profile.SacrificeLine : "Onları ben tutarım, ilerle!";
                    break;

                case SoldierBehaviorState.Dead:
                    bodyColor = new Color(0.35f, 0.35f, 0.38f, 0.7f);
                    badgeColor = Color.clear;
                    break;
            }

            if (bodyRenderer != null) bodyRenderer.color = bodyColor;
            if (health != null) health.SetBaseColor(bodyColor);
            if (badgeRenderer != null) badgeRenderer.color = badgeColor;

            if (showCallout && !string.IsNullOrEmpty(callout))
            {
                FloatingText2D.Spawn(transform.position + Vector3.up * 2.65f, callout, badgeColor, 1.85f);
            }
        }

        private void SetFacing(int dir)
        {
            facingDir = dir >= 0 ? 1 : -1;
            if (animator2D != null)
            {
                animator2D.SetFlipX(facingDir < 0);
            }
            else if (bodyRenderer != null)
            {
                bodyRenderer.flipX = facingDir < 0;
            }
        }

        private void HandleDied()
        {
            if (isDying) return;
            isDying = true;
            bool wasSacrificing = currentState == SoldierBehaviorState.Sacrificing;
            ApplyState(SoldierBehaviorState.Dead, false);

            if (animator2D != null && soldierClips != null)
            {
                animator2D.PlayOnce("Death", soldierClips.Death, 8f, 0.5f);
            }

            if (wasSacrificing)
            {
                FloatingText2D.Spawn(transform.position + Vector3.up * 2.4f, "Unutma... bizi...", new Color(1f, 0.85f, 0.4f, 1f), 2.0f);
            }

            Destroy(gameObject, 0.55f);
        }

        public static int GetActiveAllyCount()
        {
            SoldierAI2D[] all = FindObjectsByType<SoldierAI2D>();
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsAlive &&
                    (all[i].CurrentState == SoldierBehaviorState.Ally || all[i].CurrentState == SoldierBehaviorState.Sacrificing))
                {
                    count++;
                }
            }
            return count;
        }
    }
}
