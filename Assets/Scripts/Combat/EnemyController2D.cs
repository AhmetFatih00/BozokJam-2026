using System;
using UnityEngine;
using KullerinYolu.Audio;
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
        [SerializeField] private float detectRange = 12f;
        [SerializeField] private float attackRange = 1.75f;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float humanityLossPerHit = 6f;
        [SerializeField] private float windUpDuration = 0.46f;
        [SerializeField] private float attackCooldown = 1.25f;

        private Rigidbody2D rb;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer shadowRenderer;
        private PixelAnimator2D animator2D;
        private CharacterClipSet enemyClips;
        private HealthComponent health;
        private SpriteRenderer hpFillRenderer;
        private Transform hpBarRoot;

        private float windUpTimer;
        private float cooldownTimer;
        private float staggerTimer;
        private int bossPoiseCounter;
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
                    moveSpeed = 3.4f;
                    attackDamage = 13f;
                    humanityLossPerHit = 6f;
                    windUpDuration = 0.48f;
                    attackCooldown = 1.25f;
                    attackRange = 1.65f;
                    break;

                case EnemyArchetype.RoyalGuard:
                    maxHp = 85f;
                    moveSpeed = 2.85f;
                    attackDamage = 17f;
                    humanityLossPerHit = 8f;
                    windUpDuration = 0.52f;
                    attackCooldown = 1.38f;
                    attackRange = 1.75f;
                    break;

                case EnemyArchetype.HighCommanderBoss:
                    maxHp = 220f;
                    moveSpeed = 3.65f;
                    attackDamage = 22f;
                    humanityLossPerHit = 11f;
                    windUpDuration = 0.45f;
                    attackCooldown = 1.08f;
                    attackRange = 2.15f;
                    detectRange = 20f;
                    break;

                case EnemyArchetype.EvilKingBoss:
                    maxHp = 340f;
                    moveSpeed = 3.95f;
                    attackDamage = 26f;
                    humanityLossPerHit = 13f;
                    windUpDuration = 0.42f;
                    attackCooldown = 0.98f;
                    attackRange = 2.35f;
                    detectRange = 24f;
                    break;
            }

            health.Configure(Faction.KingsArmy, maxHp * healthScale, 0.14f, false);
            SetupVisuals(isCommander, isKing);

            if ((isCommander || isKing) && GameUIManager.Instance != null)
            {
                string title = isKing ? "KÖTÜ KRAL" : "KRALIN BAŞKOMUTANI";
                GameUIManager.Instance.SetBossBar(title, health.CurrentHealth, health.MaxHealth, true);
            }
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

            enemyClips = PixelSpriteLibrary.GetEnemyClips(archetype);

            if (bodyRenderer == null)
            {
                GameObject visualObj = new GameObject("Visual");
                visualObj.transform.SetParent(transform, false);
                bodyRenderer = visualObj.AddComponent<SpriteRenderer>();
                bodyRenderer.sortingOrder = 5;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bodyRenderer);
            }

            if (shadowRenderer == null)
            {
                GameObject shadowObj = new GameObject("ContactShadow");
                shadowObj.transform.SetParent(transform, false);
                shadowObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                float sx = (isKing || isCommander) ? 1.25f : 0.92f;
                shadowObj.transform.localScale = new Vector3(sx, sx * 0.85f, 1f);
                shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                shadowRenderer.sprite = PixelSpriteLibrary.GetShadowSprite();
                shadowRenderer.sortingOrder = 2;
                ProceduralSpriteFactory.ApplyDefaultMaterial(shadowRenderer);
            }

            if (animator2D == null)
            {
                animator2D = gameObject.AddComponent<PixelAnimator2D>();
                animator2D.Setup(bodyRenderer);
            }

            if (enemyClips != null && enemyClips.Idle != null && enemyClips.Idle.Length > 0)
            {
                bodyRenderer.sprite = enemyClips.Idle[0];
                animator2D.Play("Idle", enemyClips.Idle, 4f, true);
            }
            else
            {
                bodyRenderer.sprite = ProceduralSpriteFactory.GetEnemySprite(isCommander, isKing);
            }

            baseTint = Color.white;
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

        public void ApplyStagger(float duration, bool bypassBossPoise)
        {
            if (isDying || !health.IsAlive) return;

            bool isBoss = archetype == EnemyArchetype.HighCommanderBoss || archetype == EnemyArchetype.EvilKingBoss;
            if (isBoss && !bypassBossPoise)
            {
                bossPoiseCounter++;
                if (bossPoiseCounter < 3) return;
                bossPoiseCounter = 0;
            }

            staggerTimer = Mathf.Max(staggerTimer, duration);
            isWindingUp = false;
            cooldownTimer = Mathf.Max(cooldownTimer, 0.45f);
            if (bodyRenderer != null) bodyRenderer.color = baseTint;
        }

        private void Update()
        {
            if (isDying || !health.IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", enemyClips.Idle, 4f, true);
                }
                return;
            }

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
            if (tauntCooldown > 0f) tauntCooldown -= Time.deltaTime;

            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, 0f, 18f * Time.deltaTime), rb.linearVelocity.y);
                if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", enemyClips.Idle, 4f, true);
                }
                return;
            }

            if (archetype == EnemyArchetype.EvilKingBoss && !kingPhaseTwoTriggered && health.NormalizedHealth <= 0.5f)
            {
                kingPhaseTwoTriggered = true;
                moveSpeed *= 1.18f;
                attackCooldown *= 0.80f;
                windUpDuration *= 0.85f;
                baseTint = new Color(1f, 0.80f, 0.80f, 1f);
                health.SetBaseColor(baseTint);
                if (SoundManager.Instance != null) SoundManager.Instance.PlayKingLaugh();
                if (animator2D != null && enemyClips != null && enemyClips.Laugh != null)
                {
                    animator2D.PlayOnce("Laugh", enemyClips.Laugh, 6f, 0.55f);
                }
                FloatingText2D.Spawn(transform.position + Vector3.up * 3.1f, "HA HA HA! Diz çök!", new Color(1f, 0.35f, 0.35f, 1f), 1.4f);
            }

            Transform target = AcquireTarget();
            if (target == null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", enemyClips.Idle, 4f, true);
                }
                return;
            }

            float dx = target.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float dy = Mathf.Abs(target.position.y - transform.position.y);

            if (isWindingUp)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                windUpTimer -= Time.deltaTime;
                if (animator2D != null && enemyClips != null && enemyClips.Windup != null)
                {
                    animator2D.Play("Windup", enemyClips.Windup, 6f, false);
                }
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = Color.Lerp(baseTint, new Color(1f, 0.78f, 0.35f, 1f), 0.42f);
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
                if (animator2D != null)
                {
                    animator2D.SetFlipX(facingDir < 0);
                }
            }

            float sepX = ComputeSeparationX();

            if (absDx <= attackRange && dy < 2.2f)
            {
                rb.linearVelocity = new Vector2(sepX * 0.5f, rb.linearVelocity.y);
                if (cooldownTimer <= 0f && (animator2D == null || !animator2D.IsLocked))
                {
                    BeginWindUp();
                }
                else if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", enemyClips.Idle, 4f, true);
                }
            }
            else if (absDx <= detectRange)
            {
                rb.linearVelocity = new Vector2(facingDir * moveSpeed + sepX, rb.linearVelocity.y);
                if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Walk", enemyClips.Walk, 8f, true);
                }
                if (archetype == EnemyArchetype.EvilKingBoss && tauntCooldown <= 0f && UnityEngine.Random.value < 0.008f)
                {
                    tauntCooldown = 6f;
                    FloatingText2D.Spawn(transform.position + Vector3.up * 3.1f, "Köyün küllerini unuttun mu?", new Color(1f, 0.5f, 0.4f, 1f));
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (animator2D != null && enemyClips != null && !animator2D.IsLocked)
                {
                    animator2D.Play("Idle", enemyClips.Idle, 4f, true);
                }
            }
        }

        private float ComputeSeparationX()
        {
            EnemyController2D[] enemies = FindObjectsByType<EnemyController2D>();
            float push = 0f;
            const float sepRadius = 1.28f;
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyController2D other = enemies[i];
                if (other == null || other == this || !other.Health.IsAlive) continue;
                float diff = transform.position.x - other.transform.position.x;
                float ad = Mathf.Abs(diff);
                if (ad < sepRadius)
                {
                    float dir = ad < 0.02f
                        ? (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this) > System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(other) ? 1f : -1f)
                        : Mathf.Sign(diff);
                    push += dir * (1f - ad / sepRadius) * 2.6f;
                }
            }
            return Mathf.Clamp(push, -3.2f, 3.2f);
        }

        private Transform AcquireTarget()
        {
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
            FloatingText2D.Spawn(transform.position + Vector3.up * 2.55f, "!", new Color(1f, 0.78f, 0.22f, 1f), 0.45f);
        }

        private void ExecuteAttack()
        {
            isWindingUp = false;
            cooldownTimer = attackCooldown;
            if (bodyRenderer != null)
            {
                bodyRenderer.color = baseTint;
            }

            if (animator2D != null && enemyClips != null && enemyClips.Attack != null)
            {
                animator2D.PlayOnce("Attack", enemyClips.Attack, 13f, 0.28f);
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlaySlash(archetype == EnemyArchetype.EvilKingBoss || archetype == EnemyArchetype.HighCommanderBoss);

            SpawnSlashVisual();

            Vector2 center = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.6f), 1.0f);
            Vector2 size = new Vector2(attackRange * 1.15f, 1.85f);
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
            Sprite[] frames = PixelSpriteLibrary.GetSlashFrames();
            if (frames != null && frames.Length > 0)
            {
                float scale = (archetype == EnemyArchetype.EvilKingBoss || archetype == EnemyArchetype.HighCommanderBoss) ? 1.35f : 1.0f;
                AnimatedEffect2D.Spawn(
                    transform.position + new Vector3(facingDir * 0.9f, 1.05f, 0f),
                    frames,
                    new Color(0.98f, 0.30f, 0.24f, 0.92f),
                    20f,
                    facingDir,
                    scale,
                    12);
            }
        }

        private void HandleDamaged(DamageInfo info, float current, float max)
        {
            if (hpFillRenderer != null)
            {
                float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
                float fullW = (archetype == EnemyArchetype.EvilKingBoss || archetype == EnemyArchetype.HighCommanderBoss) ? 1.6f : 1.0f;
                hpFillRenderer.transform.localScale = new Vector3(fullW * ratio, 0.09f, 1f);
            }

            if ((archetype == EnemyArchetype.HighCommanderBoss || archetype == EnemyArchetype.EvilKingBoss) && GameUIManager.Instance != null)
            {
                string title = archetype == EnemyArchetype.EvilKingBoss ? "KÖTÜ KRAL" : "KRALIN BAŞKOMUTANI";
                GameUIManager.Instance.SetBossBar(title, current, max, true);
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

            if ((archetype == EnemyArchetype.HighCommanderBoss || archetype == EnemyArchetype.EvilKingBoss) && GameUIManager.Instance != null)
            {
                GameUIManager.Instance.SetBossBar(string.Empty, 0f, 1f, false);
            }

            if (animator2D != null && enemyClips != null && enemyClips.Death != null)
            {
                animator2D.PlayOnce("Death", enemyClips.Death, 7f, 0.6f);
            }
            OnEnemyDefeated?.Invoke(this);
            Destroy(gameObject, 0.55f);
        }
    }
}
