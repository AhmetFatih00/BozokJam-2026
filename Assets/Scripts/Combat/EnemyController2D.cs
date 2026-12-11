using System;
using UnityEngine;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.Soldiers;
using KullerinYolu.UI;

namespace KullerinYolu.Combat
{
    public enum EnemyArchetype
    {
        RoyalRaider,
        RoyalGuard,
        HighCommanderBoss,
        EvilKingBoss
    }

    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(HealthComponent))]
    public class EnemyController2D : MonoBehaviour
    {
        [Header("Archetype & Stats")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.RoyalRaider;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float detectRange = 11f;
        [SerializeField] private float attackRange = 1.65f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float humanityLossPerHit = 12f;
        [SerializeField] private float windUpDuration = 0.42f;
        [SerializeField] private float attackCooldown = 1.15f;

        private Rigidbody2D rb;
        private SpriteRenderer bodyRenderer;
        private HealthComponent health;
        private SpriteRenderer hpFillRenderer;
        private Transform hpBarRoot;

        private float windUpTimer;
        private float cooldownTimer;
        private bool isWindingUp;
        private int facingDir = -1;
        private bool kingPhaseTwoTriggered;
        private float tauntCooldown;
        private Color baseTint = Color.white;
        private bool isDying;

        public EnemyArchetype Archetype => archetype;
        public HealthComponent Health => health;

        public event Action<EnemyController2D> OnEnemyDefeated;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            health = GetComponent<HealthComponent>();
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }

        public void Initialize(EnemyArchetype type, float healthScale = 1f)
        {
            archetype = type;
            bool isCommander = type == EnemyArchetype.HighCommanderBoss;
            bool isKing = type == EnemyArchetype.EvilKingBoss;

            float maxHp = 60f;
            switch (type)
            {
                case EnemyArchetype.RoyalRaider:
                    maxHp = 55f;
                    moveSpeed = 3.3f;
                    attackDamage = 15f;
                    humanityLossPerHit = 10f;
                    windUpDuration = 0.44f;
                    attackCooldown = 1.2f;
                    attackRange = 1.55f;
                    break;

                case EnemyArchetype.RoyalGuard:
                    maxHp = 85f;
                    moveSpeed = 2.8f;
                    attackDamage = 20f;
                    humanityLossPerHit = 13f;
                    windUpDuration = 0.48f;
                    attackCooldown = 1.35f;
                    attackRange = 1.65f;
                    break;

                case EnemyArchetype.HighCommanderBoss:
                    maxHp = 210f;
                    moveSpeed = 3.6f;
                    attackDamage = 26f;
                    humanityLossPerHit = 16f;
                    windUpDuration = 0.42f;
                    attackCooldown = 1.0f;
                    attackRange = 2.0f;
                    detectRange = 18f;
                    break;

                case EnemyArchetype.EvilKingBoss:
                    maxHp = 320f;
                    moveSpeed = 3.9f;
                    attackDamage = 30f;
                    humanityLossPerHit = 20f;
                    windUpDuration = 0.38f;
                    attackCooldown = 0.92f;
                    attackRange = 2.25f;
                    detectRange = 22f;
                    break;
            }

            health.Configure(Faction.KingsArmy, maxHp * healthScale, 0.16f, false);
            SetupVisuals(isCommander, isKing);
        }

        private void SetupVisuals(bool isCommander, bool isKing)
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (isKing)
            {
                box.size = new Vector2(1.1f, 2.55f);
                box.offset = new Vector2(0f, 1.275f);
            }
            else if (isCommander)
            {
                box.size = new Vector2(1.0f, 2.35f);
                box.offset = new Vector2(0f, 1.175f);
            }
            else
            {
                box.size = new Vector2(0.85f, 1.95f);
                box.offset = new Vector2(0f, 0.975f);
            }

            if (bodyRenderer == null)
            {
                GameObject visualObj = new GameObject("Visual");
                visualObj.transform.SetParent(transform, false);
                bodyRenderer = visualObj.AddComponent<SpriteRenderer>();
                bodyRenderer.sortingOrder = 5;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bodyRenderer);
            }

            bodyRenderer.sprite = ProceduralSpriteFactory.GetEnemySprite(isCommander, isKing);
            baseTint = isKing ? new Color(1f, 0.92f, 0.92f, 1f) : Color.white;
            bodyRenderer.color = baseTint;
            health.SetBaseColor(baseTint);

            BuildMiniHealthBar(isKing ? 2.85f : (isCommander ? 2.65f : 2.25f), isKing || isCommander ? 1.6f : 1.0f);
        }

        private void BuildMiniHealthBar(float yOffset, float width)
        {
            if (hpBarRoot != null)
            {
                Destroy(hpBarRoot.gameObject);
            }

            GameObject root = new GameObject("MiniHPBar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, yOffset, 0f);
            hpBarRoot = root.transform;

            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(root.transform, false);
            bg.transform.localScale = new Vector3(width, 0.13f, 1f);
            SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetRectSprite();
            bgSr.color = new Color(0.08f, 0.08f, 0.10f, 0.85f);
            bgSr.sortingOrder = 10;
            ProceduralSpriteFactory.ApplyDefaultMaterial(bgSr);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localScale = new Vector3(width, 0.09f, 1f);
            hpFillRenderer = fill.AddComponent<SpriteRenderer>();
            hpFillRenderer.sprite = ProceduralSpriteFactory.GetRectSprite();
            hpFillRenderer.color = archetype == EnemyArchetype.EvilKingBoss
                ? new Color(0.95f, 0.22f, 0.22f, 1f)
                : new Color(0.85f, 0.25f, 0.25f, 1f);
            hpFillRenderer.sortingOrder = 11;
            ProceduralSpriteFactory.ApplyDefaultMaterial(hpFillRenderer);
        }

        private void Update()
        {
            if (isDying || !health.IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
            if (tauntCooldown > 0f) tauntCooldown -= Time.deltaTime;

            if (archetype == EnemyArchetype.EvilKingBoss && !kingPhaseTwoTriggered && health.NormalizedHealth <= 0.5f)
            {
                kingPhaseTwoTriggered = true;
                moveSpeed *= 1.2f;
                attackCooldown *= 0.78f;
                windUpDuration *= 0.82f;
                baseTint = new Color(1f, 0.68f, 0.68f, 1f);
                health.SetBaseColor(baseTint);
                FloatingText2D.Spawn(transform.position + Vector3.up * 2.9f, "HA HA HA! Diz çök!", new Color(1f, 0.35f, 0.35f, 1f), 1.4f);
            }

            Transform target = AcquireTarget();
            if (target == null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            float dx = target.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float dy = Mathf.Abs(target.position.y - transform.position.y);

            if (isWindingUp)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                windUpTimer -= Time.deltaTime;
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = Color.Lerp(baseTint, new Color(1f, 0.78f, 0.2f, 1f), 0.75f);
                }

                if (windUpTimer <= 0f)
                {
                    ExecuteAttack();
                }
                return;
            }

            if (Mathf.Abs(dx) > 0.08f)
            {
                facingDir = dx > 0f ? 1 : -1;
                if (bodyRenderer != null)
                {
                    bodyRenderer.flipX = facingDir > 0;
                }
            }

            if (absDx <= attackRange && dy < 2.2f)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (cooldownTimer <= 0f)
                {
                    BeginWindUp();
                }
            }
            else if (absDx <= detectRange)
            {
                rb.linearVelocity = new Vector2(facingDir * moveSpeed, rb.linearVelocity.y);
                if (archetype == EnemyArchetype.EvilKingBoss && tauntCooldown <= 0f && UnityEngine.Random.value < 0.01f)
                {
                    tauntCooldown = 6f;
                    FloatingText2D.Spawn(transform.position + Vector3.up * 2.9f, "Köyün küllerini unuttun mu?", new Color(1f, 0.5f, 0.4f, 1f));
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }

        private Transform AcquireTarget()
        {
            // Prioritize sacrificing soldiers who draw enemy aggro so Chapter 4 plays authentically.
            SoldierAI2D[] soldiers = FindObjectsByType<SoldierAI2D>();
            Transform bestTarget = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < soldiers.Length; i++)
            {
                SoldierAI2D s = soldiers[i];
                if (s == null || !s.IsAlive) continue;
                if (!FactionUtility.AreHostile(health.Faction, s.Health.Faction)) continue;

                float d = Vector2.Distance(transform.position, s.transform.position);
                if (s.IsDrawingAggro && d <= detectRange * 1.25f)
                {
                    return s.transform;
                }
                if (d < bestDist && d <= detectRange)
                {
                    bestDist = d;
                    bestTarget = s.transform;
                }
            }

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null && knight.Health != null && knight.Health.IsAlive)
            {
                float kd = Vector2.Distance(transform.position, knight.transform.position);
                if (kd <= detectRange && (bestTarget == null || kd <= bestDist + 1.2f))
                {
                    return knight.transform;
                }
            }

            return bestTarget;
        }

        private void BeginWindUp()
        {
            isWindingUp = true;
            windUpTimer = windUpDuration;
        }

        private void ExecuteAttack()
        {
            isWindingUp = false;
            cooldownTimer = attackCooldown;
            if (bodyRenderer != null)
            {
                bodyRenderer.color = baseTint;
            }

            // Spawn visible slash telegraph arc
            SpawnSlashVisual();

            Vector2 center = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.6f), 1.0f);
            Vector2 size = new Vector2(attackRange * 1.1f, 1.8f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);

            for (int i = 0; i < hits.Length; i++)
            {
                IDamageable dmg = hits[i].GetComponent<IDamageable>();
                if (dmg != null && dmg.IsAlive && FactionUtility.AreHostile(health.Faction, dmg.Faction))
                {
                    Vector2 kb = new Vector2(facingDir * 5.2f, 2.2f);
                    dmg.TakeDamage(new DamageInfo(attackDamage, kb, health.Faction, gameObject, true, humanityLossPerHit));
                }
            }
        }

        private void SpawnSlashVisual()
        {
            GameObject slashObj = new GameObject("EnemySlash");
            slashObj.transform.position = transform.position + new Vector3(facingDir * 0.9f, 1.0f, 0f);
            slashObj.transform.localScale = new Vector3(facingDir * 1.35f, 1.35f, 1f);
            SpriteRenderer sr = slashObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetSlashArcSprite();
            sr.color = new Color(0.95f, 0.25f, 0.22f, 0.9f);
            sr.sortingOrder = 12;
            ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
            Destroy(slashObj, 0.14f);
        }

        private void HandleDamaged(DamageInfo info, float current, float max)
        {
            if (hpFillRenderer != null)
            {
                float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
                float fullW = (archetype == EnemyArchetype.EvilKingBoss || archetype == EnemyArchetype.HighCommanderBoss) ? 1.6f : 1.0f;
                hpFillRenderer.transform.localScale = new Vector3(fullW * ratio, 0.09f, 1f);
            }

            FloatingText2D.Spawn(
                transform.position + Vector3.up * 2.35f,
                "-" + Mathf.RoundToInt(info.Amount),
                new Color(1f, 0.85f, 0.45f, 1f),
                0.75f);
        }

        private void HandleDied()
        {
            if (isDying) return;
            isDying = true;
            OnEnemyDefeated?.Invoke(this);
            Destroy(gameObject, 0.2f);
        }
    }
}
