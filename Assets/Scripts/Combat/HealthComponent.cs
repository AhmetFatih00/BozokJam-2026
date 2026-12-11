using System;
using System.Collections;
using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Combat
{
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [SerializeField] private Faction faction = Faction.KingsArmy;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 0.25f;
        [SerializeField] private bool destroyOnDeath = false;

        private float currentHealth;
        private float invulnTimer;
        private bool isDead;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private Color baseColor = Color.white;
        private Func<float> blockReductionProvider;
        private Func<bool> externalInvulnerabilityProvider;
        private Func<DamageInfo, bool> parryHandler;

        public Faction Faction => faction;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float NormalizedHealth => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public bool IsAlive => !isDead && currentHealth > 0f;

        public event Action<DamageInfo, float, float> OnDamaged;
        public event Action<DamageInfo> OnPerfectParry;
        public event Action<float, float> OnHealed;
        public event Action OnDied;

        private void Awake()
        {
            currentHealth = maxHealth;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                baseColor = spriteRenderer.color;
            }
            rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            if (invulnTimer > 0f)
            {
                invulnTimer -= Time.deltaTime;
            }
        }

        public void Configure(Faction newFaction, float newMaxHealth, float newInvulnDuration = 0.25f, bool shouldDestroyOnDeath = false)
        {
            faction = newFaction;
            maxHealth = Mathf.Max(1f, newMaxHealth);
            currentHealth = maxHealth;
            invulnerabilityDuration = newInvulnDuration;
            destroyOnDeath = shouldDestroyOnDeath;
            isDead = false;
        }

        public void SetFaction(Faction newFaction)
        {
            faction = newFaction;
        }

        public void SetBaseColor(Color color)
        {
            baseColor = color;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }

        public void SetBlockReductionProvider(Func<float> provider)
        {
            blockReductionProvider = provider;
        }

        public void SetExternalInvulnerabilityProvider(Func<bool> provider)
        {
            externalInvulnerabilityProvider = provider;
        }

        public void SetParryHandler(Func<DamageInfo, bool> handler)
        {
            parryHandler = handler;
        }

        public void GrantTemporaryInvulnerability(float seconds)
        {
            invulnTimer = Mathf.Max(invulnTimer, seconds);
        }

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealed?.Invoke(currentHealth, maxHealth);
        }

        public void ResetToFull()
        {
            isDead = false;
            currentHealth = maxHealth;
            invulnTimer = 0f;
            OnHealed?.Invoke(currentHealth, maxHealth);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (isDead) return;
            if (!FactionUtility.AreHostile(faction, info.SourceFaction)) return;
            if (invulnTimer > 0f) return;
            if (externalInvulnerabilityProvider != null && externalInvulnerabilityProvider()) return;

            if (parryHandler != null && parryHandler(info))
            {
                AnimatedEffect2D.Spawn(
                    transform.position + Vector3.up * 1.15f,
                    PixelSpriteLibrary.GetBlockFrames(),
                    new Color(0.95f, 0.92f, 0.55f, 1f),
                    24f,
                    1,
                    1.25f,
                    16);
                OnPerfectParry?.Invoke(info);
                return;
            }

            float reduction = blockReductionProvider != null ? Mathf.Clamp01(blockReductionProvider()) : 0f;
            float finalDamage = Mathf.Max(1f, info.Amount * (1f - reduction));

            DamageInfo resolvedInfo = info;
            resolvedInfo.Amount = finalDamage;
            resolvedInfo.HumanityLoss = info.HumanityLoss * (1f - reduction * 0.65f);

            currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
            invulnTimer = invulnerabilityDuration;

            if (rb != null && info.Knockback.sqrMagnitude > 0.001f)
            {
                Vector2 adjustedKb = info.Knockback * (1f - reduction * 0.5f);
                rb.linearVelocity = new Vector2(adjustedKb.x, Mathf.Max(rb.linearVelocity.y, adjustedKb.y));
            }

            if (spriteRenderer != null && gameObject.activeInHierarchy)
            {
                StopCoroutine(nameof(HitFlashRoutine));
                StartCoroutine(HitFlashRoutine(reduction > 0.1f));
            }

            bool blockedHit = reduction > 0.1f;
            Sprite[] fxFrames = blockedHit ? PixelSpriteLibrary.GetBlockFrames() : PixelSpriteLibrary.GetHitFrames();
            Color fxColor = blockedHit ? new Color(0.65f, 0.9f, 1f, 0.95f) : new Color(1f, 0.72f, 0.45f, 0.95f);
            AnimatedEffect2D.Spawn(transform.position + Vector3.up * 1.1f, fxFrames, fxColor, 20f, 1, 1.0f, 15);

            OnDamaged?.Invoke(resolvedInfo, currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                isDead = true;
                OnDied?.Invoke();
                if (destroyOnDeath)
                {
                    Destroy(gameObject, 0.15f);
                }
            }
        }

        private IEnumerator HitFlashRoutine(bool wasBlocked)
        {
            if (spriteRenderer == null) yield break;
            Color flashColor = wasBlocked ? new Color(0.65f, 0.85f, 1f, 1f) : new Color(1f, 0.35f, 0.35f, 1f);
            spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(0.11f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
        }
    }
}
