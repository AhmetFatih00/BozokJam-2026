using UnityEngine;
using KullerinYolu.Combat;
using KullerinYolu.Core;
using KullerinYolu.UI;

namespace KullerinYolu.Player
{
    public class KnightHumanityVisuals : MonoBehaviour
    {
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer visorRenderer;
        private HealthComponent health;
        private ParticleSystem ashParticles;
        private HumanityStage lastObservedStage = HumanityStage.Pure;
        private bool subscribed;

        public void Initialize(SpriteRenderer body, SpriteRenderer visor = null)
        {
            bodyRenderer = body;
            visorRenderer = visor;
            health = GetComponent<HealthComponent>();
            CreateAshParticles();
            TrySubscribe();
            RefreshVisuals();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            if (subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.Humanity.OnHumanityChanged -= HandleHumanityChanged;
                GameManager.Instance.Humanity.OnStageChanged -= HandleStageChanged;
            }
        }

        private void TrySubscribe()
        {
            if (subscribed || GameManager.Instance == null) return;
            GameManager.Instance.Humanity.OnHumanityChanged += HandleHumanityChanged;
            GameManager.Instance.Humanity.OnStageChanged += HandleStageChanged;
            lastObservedStage = GameManager.Instance.Humanity.CurrentStage;
            subscribed = true;
        }

        private void CreateAshParticles()
        {
            if (ashParticles != null) return;

            GameObject psObj = new GameObject("HumanityAshAura");
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = new Vector3(0f, 1.0f, 0f);

            ashParticles = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ashParticles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.gravityModifier = -0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            ParticleSystem.ShapeModule shape = ashParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.75f, 1.6f, 0.1f);

            ParticleSystem.EmissionModule emission = ashParticles.emission;
            emission.rateOverTime = 0f;

            ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                Material mat = ProceduralSpriteFactory.GetDefaultSpriteMaterial();
                if (mat != null)
                {
                    psRenderer.sharedMaterial = mat;
                }
                psRenderer.sortingOrder = 4;
            }

            Sprite ember = PixelSpriteLibrary.GetEmberSprite();
            if (ember != null)
            {
                ParticleSystem.TextureSheetAnimationModule tsa = ashParticles.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                tsa.AddSprite(ember);
            }
        }

        public void RefreshVisuals()
        {
            if (GameManager.Instance == null) return;
            HumanitySystem humanity = GameManager.Instance.Humanity;
            ApplyStageVisuals(humanity.CurrentStage, humanity.GetModifiers());
        }

        private void HandleHumanityChanged(float current, float max, HumanityStage stage)
        {
            if (GameManager.Instance == null) return;
            ApplyStageVisuals(stage, GameManager.Instance.Humanity.GetModifiers());
        }

        private void HandleStageChanged(HumanityStage oldStage, HumanityStage newStage)
        {
            if (newStage == lastObservedStage) return;
            lastObservedStage = newStage;

            string whisper = null;
            Color whisperColor = Color.white;

            switch (newStage)
            {
                case HumanityStage.Scarred:
                    whisper = "Yaralar ruhuna işliyor...";
                    whisperColor = new Color(0.95f, 0.8f, 0.45f, 1f);
                    break;
                case HumanityStage.Ashen:
                    whisper = "İnsanlığın küle dönüyor...";
                    whisperColor = new Color(1f, 0.5f, 0.25f, 1f);
                    break;
                case HumanityStage.Hollow:
                    whisper = "Kral'a benzemeye başlıyorsun...";
                    whisperColor = new Color(0.95f, 0.2f, 0.25f, 1f);
                    break;
                case HumanityStage.Pure:
                    whisper = "İçindeki ışık hâlâ yanıyor.";
                    whisperColor = new Color(0.65f, 0.9f, 1f, 1f);
                    break;
            }

            if (!string.IsNullOrEmpty(whisper))
            {
                FloatingText2D.Spawn(transform.position + Vector3.up * 2.95f, whisper, whisperColor, 1.6f);
            }
        }

        private void ApplyStageVisuals(HumanityStage stage, HumanityModifiers mods)
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.color = mods.ArmorTint;
            }
            if (health != null)
            {
                health.SetBaseColor(mods.ArmorTint);
            }
            if (visorRenderer != null)
            {
                visorRenderer.color = mods.VisorTint;
            }

            if (ashParticles != null)
            {
                ParticleSystem.EmissionModule emission = ashParticles.emission;
                ParticleSystem.MainModule main = ashParticles.main;

                switch (stage)
                {
                    case HumanityStage.Pure:
                        emission.rateOverTime = 0f;
                        break;
                    case HumanityStage.Scarred:
                        emission.rateOverTime = 5f;
                        main.startColor = new Color(0.65f, 0.65f, 0.68f, 0.55f);
                        break;
                    case HumanityStage.Ashen:
                        emission.rateOverTime = 14f;
                        main.startColor = new Color(0.85f, 0.42f, 0.22f, 0.72f);
                        break;
                    case HumanityStage.Hollow:
                        emission.rateOverTime = 26f;
                        main.startColor = new Color(0.88f, 0.12f, 0.18f, 0.88f);
                        break;
                }
            }
        }
    }
}
