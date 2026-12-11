using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using KullerinYolu.Audio;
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
        [SerializeField] private float baseMoveSpeed = 6.5f;
        [SerializeField] private float groundAcceleration = 54f;
        [SerializeField] private float groundDeceleration = 62f;
        [SerializeField] private float airAcceleration = 36f;
        [SerializeField] private float jumpForce = 13.0f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float dashSpeed = 15.0f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.78f;

        [Header("Combat & Parry")]
        [SerializeField] private float baseAttackDamage = 26f;
        [SerializeField] private float attackRange = 2.25f;
        [SerializeField] private float attackCooldown = 0.30f;
        [SerializeField] private float comboWindow = 0.58f;
        [SerializeField] private float attackBufferTime = 0.15f;
        [SerializeField] private float parryWindowDuration = 0.22f;
        [SerializeField] private float baseKnockback = 6.4f;

        private Rigidbody2D rb;
        private BoxCollider2D boxCollider;
        private HealthComponent health;
        private KnightHumanityVisuals humanityVisuals;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer shadowRenderer;
        private PixelAnimator2D animator2D;
        private CharacterClipSet knightClips;

        private float moveInput;
        private bool isGrounded;
        private bool isBlocking;
        private bool isDashing;
        private bool isKneeling;
        private int facingDir = 1;

        private float coyoteTimer;
        private float jumpBufferTimer;
        private float attackTimer;
        private float attackBufferTimer;
        private float comboResetTimer;
        private int comboStep;
        private float dashTimer;
        private float dashCooldownTimer;
        private float parryTimer;
        private float knockbackTimer;
        private bool hitStopActive;

        public HealthComponent Health => health;
        public int FacingDirection => facingDir;
        public bool IsBlocking => isBlocking;
        public bool IsParryWindowActive => parryTimer > 0f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            boxCollider = GetComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(0.85f, 2.0f);
            boxCollider.offset = new Vector2(0f, 1.0f);

            health = GetComponent<HealthComponent>();
            health.Configure(Faction.KnightAndAllies, 120f, 0.35f, false);
            health.SetBlockReductionProvider(GetCurrentBlockReduction);
            health.SetExternalInvulnerabilityProvider(() => isDashing || isKneeling);
            health.SetParryHandler(HandleIncomingParry);

            health.OnDamaged += HandleKnightDamaged;
            health.OnDied += HandleKnightDied;

            SetupVisualHierarchy();
            humanityVisuals = gameObject.AddComponent<KnightHumanityVisuals>();
            humanityVisuals.Initialize(bodyRenderer, null);
        }

        private void OnDisable()
        {
            RestoreTimeScaleIfHitStopped();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleIfHitStopped();
        }

        private void RestoreTimeScaleIfHitStopped()
        {
            if (hitStopActive)
            {
                hitStopActive = false;
                if (Time.timeScale > 0f && Time.timeScale < 1f)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void SetupVisualHierarchy()
        {
            knightClips = PixelSpriteLibrary.GetKnightClips();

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
                if (knightClips != null && knightClips.Idle != null && knightClips.Idle.Length > 0)
                {
                    bodyRenderer.sprite = knightClips.Idle[0];
                }
                else
                {
                    bodyRenderer.sprite = ProceduralSpriteFactory.GetKnightSprite();
                }
                bodyRenderer.sortingOrder = 6;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bodyRenderer);
            }

            // Soft ground contact shadow
            GameObject shadowObj = new GameObject("ContactShadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadowObj.transform.localScale = new Vector3(0.95f, 0.85f, 1f);
            shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = PixelSpriteLibrary.GetShadowSprite();
            shadowRenderer.sortingOrder = 2;
            ProceduralSpriteFactory.ApplyDefaultMaterial(shadowRenderer);

            animator2D = gameObject.AddComponent<PixelAnimator2D>();
            animator2D.Setup(bodyRenderer);
            if (knightClips != null && knightClips.Idle != null)
            {
                animator2D.Play("Idle", knightClips.Idle, 4f, true);
            }
        }

        private void Update()
        {
            if (isKneeling || !health.IsAlive)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                UpdateKnightAnimation();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                isBlocking = false;
                moveInput = 0f;
                UpdateKnightAnimation();
                return;
            }

            float dt = Time.deltaTime;
            if (attackTimer > 0f) attackTimer -= dt;
            if (attackBufferTimer > 0f) attackBufferTimer -= dt;
            if (comboResetTimer > 0f)
            {
                comboResetTimer -= dt;
                if (comboResetTimer <= 0f) comboStep = 0;
            }
            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
            if (parryTimer > 0f) parryTimer -= dt;
            if (knockbackTimer > 0f) knockbackTimer -= dt;
            if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;

            CheckGround();
            if (isGrounded)
            {
                coyoteTimer = coyoteTime;
            }
            else if (coyoteTimer > 0f)
            {
                coyoteTimer -= dt;
            }

            if (shadowRenderer != null)
            {
                float height = Mathf.Clamp(transform.position.y, 0f, 3f);
                float scale = Mathf.Lerp(0.95f, 0.45f, height / 3f);
                shadowRenderer.transform.position = new Vector3(transform.position.x, 0.02f, 0f);
                shadowRenderer.transform.localScale = new Vector3(scale, scale * 0.85f, 1f);
            }

            ReadPlayerInput();
            TryConsumeBuffers();
            UpdateKnightAnimation();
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

            if (knockbackTimer > 0f)
            {
                return;
            }

            HumanityModifiers mods = GameManager.Instance != null
                ? GameManager.Instance.Humanity.GetModifiers()
                : new HumanityModifiers { MoveSpeedMultiplier = 1f, DamageMultiplier = 1f, BlockDamageReduction = 0.75f };

            float targetSpeed = moveInput * baseMoveSpeed * mods.MoveSpeedMultiplier * (isBlocking ? 0.45f : 1f);
            float accel = isGrounded
                ? (Mathf.Abs(targetSpeed) > 0.01f ? groundAcceleration : groundDeceleration)
                : airAcceleration;

            float nextVx = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, accel * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(nextVx, rb.linearVelocity.y);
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

            if (Mathf.Abs(horiz) > 0.05f && !isDashing && (animator2D == null || !animator2D.IsLocked))
            {
                facingDir = horiz > 0f ? 1 : -1;
                if (animator2D != null) animator2D.SetFlipX(facingDir < 0);
            }

            bool jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            if (jumpPressed)
            {
                jumpBufferTimer = jumpBufferTime;
            }

            bool jumpReleased = kb.spaceKey.wasReleasedThisFrame || kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame;
            if (jumpReleased && rb.linearVelocity.y > 2.5f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.52f);
            }

            bool blockStarted = kb.kKey.wasPressedThisFrame || (mouse != null && mouse.rightButton.wasPressedThisFrame);
            bool blockHeld = kb.kKey.isPressed || (mouse != null && mouse.rightButton.isPressed);
            if (blockStarted && !isDashing)
            {
                parryTimer = parryWindowDuration;
            }
            isBlocking = blockHeld && !isDashing;

            bool dashPressed = kb.leftShiftKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame;
            if (dashPressed && dashCooldownTimer <= 0f && !isDashing)
            {
                isDashing = true;
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
                isBlocking = false;
                parryTimer = 0f;
                if (SoundManager.Instance != null) SoundManager.Instance.PlayDash();
            }

            bool attackPressed = kb.jKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (attackPressed && !isDashing)
            {
                attackBufferTimer = attackBufferTime;
            }
        }

        private void TryConsumeBuffers()
        {
            if (jumpBufferTimer > 0f && coyoteTimer > 0f && !isDashing)
            {
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                if (SoundManager.Instance != null) SoundManager.Instance.PlayJump();
            }

            if (attackBufferTimer > 0f && attackTimer <= 0f && !isDashing)
            {
                attackBufferTimer = 0f;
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

        private void UpdateKnightAnimation()
        {
            if (animator2D == null || knightClips == null) return;

            if (isKneeling)
            {
                animator2D.Play("Kneel", knightClips.Kneel, 4f, false);
                return;
            }

            if (animator2D.IsLocked) return;

            if (isDashing)
            {
                animator2D.Play("Dash", knightClips.Dash, 12f, true);
            }
            else if (isBlocking)
            {
                animator2D.Play("Block", knightClips.Block, 6f, true);
            }
            else if (!isGrounded)
            {
                if (rb.linearVelocity.y >= 0.1f)
                {
                    animator2D.Play("Jump", knightClips.Jump, 8f, false);
                }
                else
                {
                    animator2D.Play("Fall", knightClips.Fall, 8f, false);
                }
            }
            else if (Mathf.Abs(moveInput) > 0.05f)
            {
                animator2D.Play("Walk", knightClips.Walk, 9f, true);
            }
            else
            {
                animator2D.Play("Idle", knightClips.Idle, 3.5f, true);
            }
        }

        private void PerformAttack()
        {
            comboStep = (comboStep == 1 && comboResetTimer > 0f) ? 2 : 1;
            bool isHeavyFinisher = comboStep == 2;
            comboResetTimer = comboWindow;
            attackTimer = isHeavyFinisher ? attackCooldown * 1.15f : attackCooldown;
            isBlocking = false;

            HumanityModifiers mods = GameManager.Instance != null
                ? GameManager.Instance.Humanity.GetModifiers()
                : new HumanityModifiers { DamageMultiplier = 1f, SlashTint = Color.white };

            if (animator2D != null && knightClips != null)
            {
                animator2D.PlayOnce("Attack", knightClips.Attack, isHeavyFinisher ? 13f : 16f, isHeavyFinisher ? 0.30f : 0.24f);
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlaySlash(isHeavyFinisher);

            // Slight forward lunge on strike
            rb.linearVelocity = new Vector2(facingDir * (isHeavyFinisher ? 4.2f : 2.6f), rb.linearVelocity.y);

            float comboMult = isHeavyFinisher ? 1.28f : 1.0f;
            float dmgAmount = baseAttackDamage * mods.DamageMultiplier * comboMult;
            float kbForce = baseKnockback * (0.9f + 0.25f * mods.DamageMultiplier) * (isHeavyFinisher ? 1.3f : 1.0f);

            SpawnSlashEffect(mods.SlashTint, isHeavyFinisher ? 1.35f : 1.12f);

            Vector2 hitCenter = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.55f), 1.05f);
            Vector2 hitSize = new Vector2(attackRange, 1.9f);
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

                    if (isHeavyFinisher)
                    {
                        EnemyController2D enemy = hits[i].GetComponent<EnemyController2D>();
                        if (enemy != null) enemy.ApplyStagger(0.45f, false);
                    }
                    landedHit = true;
                }
            }

            if (landedHit)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayHit(isHeavyFinisher);
                CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
                if (cam != null) cam.Shake(isHeavyFinisher ? 0.14f : 0.08f, isHeavyFinisher ? 0.12f : 0.08f);
                TriggerHitStop(isHeavyFinisher ? 0.05f : 0.032f);
            }
        }

        private bool HandleIncomingParry(DamageInfo info)
        {
            if (!isBlocking || parryTimer <= 0f) return false;

            parryTimer = 0f;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayParry();
            FloatingText2D.Spawn(transform.position + Vector3.up * 2.55f, "MÜKEMMEL SAVUŞTURMA!", new Color(1f, 0.90f, 0.42f, 1f), 1.25f);

            if (info.Source != null)
            {
                EnemyController2D attacker = info.Source.GetComponent<EnemyController2D>();
                if (attacker != null)
                {
                    attacker.ApplyStagger(1.15f, true);
                }
            }

            CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null) cam.Shake(0.16f, 0.14f);
            TriggerHitStop(0.06f);
            return true;
        }

        private void TriggerHitStop(float duration)
        {
            if (!gameObject.activeInHierarchy) return;
            StopCoroutine(nameof(HitStopRoutine));
            StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            if (Time.timeScale == 0f) yield break;
            hitStopActive = true;
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(duration);
            if (hitStopActive)
            {
                hitStopActive = false;
                if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void SpawnSlashEffect(Color tint, float scale)
        {
            Sprite[] frames = PixelSpriteLibrary.GetSlashFrames();
            if (frames != null && frames.Length > 0)
            {
                AnimatedEffect2D.Spawn(
                    transform.position + new Vector3(facingDir * 0.85f, 1.05f, 0f),
                    frames,
                    tint,
                    24f,
                    facingDir,
                    scale,
                    12);
            }
        }

        private float GetCurrentBlockReduction()
        {
            if (!isBlocking) return 0f;
            if (GameManager.Instance == null) return 0.75f;
            return GameManager.Instance.Humanity.GetModifiers().BlockDamageReduction;
        }

        private void HandleKnightDamaged(DamageInfo info, float current, float max)
        {
            knockbackTimer = 0.16f;

            if (isBlocking)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayBlock();
            }
            else
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlayWound();
            }

            if (GameManager.Instance != null && info.ReducesHumanity)
            {
                float loss = info.HumanityLoss > 0f ? info.HumanityLoss : 6f;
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
            RestoreTimeScaleIfHitStopped();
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
            RestoreTimeScaleIfHitStopped();
            rb.linearVelocity = Vector2.zero;
            if (animator2D != null && knightClips != null)
            {
                animator2D.Play("Kneel", knightClips.Kneel, 4f, false);
            }
        }

        public void ResetForChapter(Vector3 spawnPos)
        {
            isKneeling = false;
            isDashing = false;
            isBlocking = false;
            parryTimer = 0f;
            knockbackTimer = 0f;
            comboStep = 0;
            RestoreTimeScaleIfHitStopped();
            transform.position = spawnPos;
            rb.linearVelocity = Vector2.zero;
            if (animator2D != null && knightClips != null)
            {
                animator2D.Play("Idle", knightClips.Idle, 3.5f, true);
            }
            if (humanityVisuals != null)
            {
                humanityVisuals.RefreshVisuals();
            }
        }
    }
}
