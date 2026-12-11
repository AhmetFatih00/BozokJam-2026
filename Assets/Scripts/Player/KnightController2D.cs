using UnityEngine;
using UnityEngine.InputSystem;
using KullerinYolu.Combat;
using KullerinYolu.Core;
using KullerinYolu.UI;

namespace KullerinYolu.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(HealthComponent))]
    public class KnightController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float baseMoveSpeed = 6.2f;
        [SerializeField] private float jumpForce = 12.8f;
        [SerializeField] private float dashSpeed = 14.5f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.85f;

        [Header("Combat")]
        [SerializeField] private float baseAttackDamage = 28f;
        [SerializeField] private float attackRange = 2.0f;
        [SerializeField] private float attackCooldown = 0.34f;
        [SerializeField] private float baseKnockback = 6.2f;

        private Rigidbody2D rb;
        private BoxCollider2D boxCollider;
        private HealthComponent health;
        private KnightHumanityVisuals humanityVisuals;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer visorRenderer;
        private SpriteRenderer shieldIndicatorRenderer;

        private float moveInput;
        private bool isGrounded;
        private bool isBlocking;
        private bool isDashing;
        private bool isKneeling;
        private int facingDir = 1;
        private float attackTimer;
        private float dashTimer;
        private float dashCooldownTimer;

        public HealthComponent Health => health;
        public int FacingDirection => facingDir;
        public bool IsBlocking => isBlocking;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            boxCollider = GetComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(0.85f, 2.05f);
            boxCollider.offset = new Vector2(0f, 1.025f);

            health = GetComponent<HealthComponent>();
            health.Configure(Faction.KnightAndAllies, 120f, 0.35f, false);
            health.SetBlockReductionProvider(GetCurrentBlockReduction);
            health.SetExternalInvulnerabilityProvider(() => isDashing || isKneeling);

            health.OnDamaged += HandleKnightDamaged;
            health.OnDied += HandleKnightDied;

            SetupVisualHierarchy();
            humanityVisuals = gameObject.AddComponent<KnightHumanityVisuals>();
            humanityVisuals.Initialize(bodyRenderer, visorRenderer);
        }

        private void SetupVisualHierarchy()
        {
            Transform existingVisual = transform.Find("Visual");
            if (existingVisual != null)
            {
                bodyRenderer = existingVisual.GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer == null)
            {
                GameObject visualObj = new GameObject("Visual");
                visualObj.transform.SetParent(transform, false);
                bodyRenderer = visualObj.AddComponent<SpriteRenderer>();
                bodyRenderer.sprite = ProceduralSpriteFactory.GetKnightSprite();
                bodyRenderer.sortingOrder = 6;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bodyRenderer);
            }

            GameObject visorObj = new GameObject("VisorGlow");
            visorObj.transform.SetParent(bodyRenderer.transform, false);
            visorObj.transform.localPosition = new Vector3(0.08f, 1.67f, 0f);
            visorRenderer = visorObj.AddComponent<SpriteRenderer>();
            visorRenderer.sprite = ProceduralSpriteFactory.GetVisorSprite();
            visorRenderer.sortingOrder = 7;
            ProceduralSpriteFactory.ApplyDefaultMaterial(visorRenderer);

            GameObject shieldObj = new GameObject("GuardAura");
            shieldObj.transform.SetParent(transform, false);
            shieldObj.transform.localPosition = new Vector3(0.55f, 1.15f, 0f);
            shieldObj.transform.localScale = new Vector3(0.22f, 1.35f, 1f);
            shieldIndicatorRenderer = shieldObj.AddComponent<SpriteRenderer>();
            shieldIndicatorRenderer.sprite = ProceduralSpriteFactory.GetRectSprite();
            shieldIndicatorRenderer.color = new Color(0.6f, 0.85f, 1f, 0.75f);
            shieldIndicatorRenderer.sortingOrder = 8;
            shieldIndicatorRenderer.enabled = false;
            ProceduralSpriteFactory.ApplyDefaultMaterial(shieldIndicatorRenderer);
        }

        private void Update()
        {
            if (isKneeling || !health.IsAlive)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                isBlocking = false;
                if (shieldIndicatorRenderer != null) shieldIndicatorRenderer.enabled = false;
                return;
            }

            if (attackTimer > 0f) attackTimer -= Time.deltaTime;
            if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

            CheckGround();
            ReadPlayerInput();
        }

        private void FixedUpdate()
        {
            if (isKneeling || !health.IsAlive)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (isDashing)
            {
                dashTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = new Vector2(facingDir * dashSpeed, 0f);
                if (dashTimer <= 0f)
                {
                    isDashing = false;
                }
                return;
            }

            HumanityModifiers mods = GameManager.Instance != null
                ? GameManager.Instance.Humanity.GetModifiers()
                : new HumanityModifiers { MoveSpeedMultiplier = 1f, DamageMultiplier = 1f, BlockDamageReduction = 0.75f };

            float speed = baseMoveSpeed * mods.MoveSpeedMultiplier * (isBlocking ? 0.45f : 1f);
            rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);
        }

        private void ReadPlayerInput()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null) return;

            float horiz = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horiz -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horiz += 1f;
            moveInput = horiz;

            if (Mathf.Abs(horiz) > 0.05f && !isDashing)
            {
                facingDir = horiz > 0f ? 1 : -1;
                if (bodyRenderer != null) bodyRenderer.flipX = facingDir < 0;
                if (visorRenderer != null) visorRenderer.transform.localPosition = new Vector3(facingDir * 0.08f, 1.67f, 0f);
                if (shieldIndicatorRenderer != null) shieldIndicatorRenderer.transform.localPosition = new Vector3(facingDir * 0.58f, 1.15f, 0f);
            }

            bool jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            if (jumpPressed && isGrounded && !isDashing)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }

            bool blockHeld = kb.kKey.isPressed || (mouse != null && mouse.rightButton.isPressed);
            isBlocking = blockHeld && !isDashing;
            if (shieldIndicatorRenderer != null)
            {
                shieldIndicatorRenderer.enabled = isBlocking;
                if (isBlocking && GameManager.Instance != null)
                {
                    float blockStrength = GameManager.Instance.Humanity.GetModifiers().BlockDamageReduction;
                    shieldIndicatorRenderer.color = Color.Lerp(
                        new Color(0.85f, 0.25f, 0.2f, 0.45f),
                        new Color(0.55f, 0.85f, 1f, 0.8f),
                        blockStrength);
                }
            }

            bool dashPressed = kb.leftShiftKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame;
            if (dashPressed && dashCooldownTimer <= 0f && !isDashing)
            {
                isDashing = true;
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
                isBlocking = false;
            }

            bool attackPressed = kb.jKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (attackPressed && attackTimer <= 0f && !isDashing)
            {
                PerformAttack();
            }
        }

        private void CheckGround()
        {
            Vector2 checkCenter = (Vector2)transform.position + new Vector2(0f, 0.02f);
            Vector2 checkSize = new Vector2(0.75f, 0.16f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f);

            isGrounded = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].GetComponent<GroundSurface>() != null)
                {
                    isGrounded = true;
                    break;
                }
            }
        }

        private void PerformAttack()
        {
            attackTimer = attackCooldown;
            HumanityModifiers mods = GameManager.Instance != null
                ? GameManager.Instance.Humanity.GetModifiers()
                : new HumanityModifiers { DamageMultiplier = 1f, SlashTint = Color.white };

            float dmgAmount = baseAttackDamage * mods.DamageMultiplier;
            float kbForce = baseKnockback * (0.9f + 0.25f * mods.DamageMultiplier);

            SpawnSlashEffect(mods.SlashTint);

            Vector2 hitCenter = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.55f), 1.05f);
            Vector2 hitSize = new Vector2(attackRange, 1.85f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(hitCenter, hitSize, 0f);

            bool landedHit = false;
            for (int i = 0; i < hits.Length; i++)
            {
                IDamageable target = hits[i].GetComponent<IDamageable>();
                if (target != null && target.IsAlive && FactionUtility.AreHostile(health.Faction, target.Faction))
                {
                    target.TakeDamage(new DamageInfo(
                        dmgAmount,
                        new Vector2(facingDir * kbForce, 2.2f),
                        health.Faction,
                        gameObject,
                        false,
                        0f));
                    landedHit = true;
                }
            }

            if (landedHit)
            {
                CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
                if (cam != null) cam.Shake(0.08f, 0.08f);
            }
        }

        private void SpawnSlashEffect(Color tint)
        {
            GameObject slashObj = new GameObject("KnightSlash");
            slashObj.transform.position = transform.position + new Vector3(facingDir * 0.95f, 1.05f, 0f);
            slashObj.transform.localScale = new Vector3(facingDir * 1.45f, 1.45f, 1f);
            SpriteRenderer sr = slashObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetSlashArcSprite();
            sr.color = tint;
            sr.sortingOrder = 12;
            ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
            Destroy(slashObj, 0.14f);
        }

        private float GetCurrentBlockReduction()
        {
            if (!isBlocking) return 0f;
            if (GameManager.Instance == null) return 0.75f;
            return GameManager.Instance.Humanity.GetModifiers().BlockDamageReduction;
        }

        private void HandleKnightDamaged(DamageInfo info, float current, float max)
        {
            if (GameManager.Instance != null && info.ReducesHumanity)
            {
                float loss = info.HumanityLoss > 0f ? info.HumanityLoss : 8f;
                GameManager.Instance.Humanity.ApplyWound(loss);
                FloatingText2D.Spawn(
                    transform.position + Vector3.up * 2.5f,
                    $"-{Mathf.RoundToInt(info.Amount)} Can | -{Mathf.RoundToInt(loss)} İnsanlık",
                    new Color(1f, 0.4f, 0.35f, 1f),
                    1.15f);
            }

            CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null)
            {
                cam.Shake(0.18f, 0.16f);
            }
        }

        private void HandleKnightDied()
        {
            if (isKneeling) return;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandleKnightDeath();
            }
        }

        public void EnterDyingKneelPose()
        {
            isKneeling = true;
            isBlocking = false;
            isDashing = false;
            rb.linearVelocity = Vector2.zero;
            if (shieldIndicatorRenderer != null) shieldIndicatorRenderer.enabled = false;
            if (bodyRenderer != null)
            {
                bodyRenderer.transform.localScale = new Vector3(1f, 0.72f, 1f);
            }
        }

        public void ResetForChapter(Vector3 spawnPos)
        {
            isKneeling = false;
            isDashing = false;
            isBlocking = false;
            transform.position = spawnPos;
            rb.linearVelocity = Vector2.zero;
            if (bodyRenderer != null)
            {
                bodyRenderer.transform.localScale = Vector3.one;
            }
            if (humanityVisuals != null)
            {
                humanityVisuals.RefreshVisuals();
            }
        }
    }
}
