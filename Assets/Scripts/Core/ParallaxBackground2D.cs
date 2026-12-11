using UnityEngine;

namespace KullerinYolu.Core
{
    public class ParallaxBackground2D : MonoBehaviour
    {
        [SerializeField] private float parallaxFactor = 0.16f;

        private SpriteRenderer bgRenderer;
        private ParticleSystem ashSystem;
        private Camera mainCam;

        private void Awake()
        {
            EnsureLayers();
        }

        private void EnsureLayers()
        {
            if (bgRenderer == null)
            {
                GameObject bgObj = new GameObject("BackdropArt");
                bgObj.transform.SetParent(transform, false);
                bgRenderer = bgObj.AddComponent<SpriteRenderer>();
                bgRenderer.sortingOrder = -50;
                ProceduralSpriteFactory.ApplyDefaultMaterial(bgRenderer);
            }

            if (ashSystem == null)
            {
                GameObject psObj = new GameObject("AmbientChapterEmbers");
                psObj.transform.SetParent(transform, false);
                psObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                ashSystem = psObj.AddComponent<ParticleSystem>();

                ParticleSystem.MainModule main = ashSystem.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                main.gravityModifier = -0.08f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 90;

                ParticleSystem.ShapeModule shape = ashSystem.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(24f, 10f, 0.1f);

                ParticleSystemRenderer psr = psObj.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    Material mat = ProceduralSpriteFactory.GetDefaultSpriteMaterial();
                    if (mat != null) psr.sharedMaterial = mat;
                    psr.sortingOrder = -5;
                }
            }
        }

        public void ConfigureForChapter(ChapterId chapterId, Color tint)
        {
            EnsureLayers();
            Sprite bg = PixelSpriteLibrary.GetChapterBackground(chapterId);
            if (bgRenderer != null)
            {
                bgRenderer.sprite = bg;
                bgRenderer.color = Color.Lerp(Color.white, tint, 0.18f);
            }

            if (ashSystem != null)
            {
                ParticleSystem.EmissionModule emission = ashSystem.emission;
                ParticleSystem.MainModule main = ashSystem.main;
                Sprite ember = PixelSpriteLibrary.GetEmberSprite();
                if (ember != null)
                {
                    ParticleSystem.TextureSheetAnimationModule tsa = ashSystem.textureSheetAnimation;
                    tsa.enabled = true;
                    tsa.mode = ParticleSystemAnimationMode.Sprites;
                    if (tsa.spriteCount == 0) tsa.AddSprite(ember);
                }

                switch (chapterId)
                {
                    case ChapterId.Prolog_KoyBaskini:
                        emission.rateOverTime = 26f;
                        main.startColor = new Color(1f, 0.48f, 0.16f, 0.85f);
                        main.gravityModifier = -0.18f;
                        break;
                    case ChapterId.Bolum6_SonSavas:
                        emission.rateOverTime = 20f;
                        main.startColor = new Color(0.95f, 0.22f, 0.22f, 0.78f);
                        main.gravityModifier = -0.10f;
                        break;
                    case ChapterId.Bolum5_SonKale:
                        emission.rateOverTime = 10f;
                        main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.45f);
                        main.gravityModifier = 0.05f;
                        break;
                    default:
                        emission.rateOverTime = 14f;
                        main.startColor = new Color(0.72f, 0.72f, 0.76f, 0.48f);
                        main.gravityModifier = 0.04f;
                        break;
                }
            }
        }

        private void LateUpdate()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            Vector3 camPos = mainCam.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, 10f);

            if (bgRenderer != null && bgRenderer.sprite != null)
            {
                float worldHeight = mainCam.orthographicSize * 2f;
                float worldWidth = worldHeight * mainCam.aspect;
                Vector2 spriteSize = bgRenderer.sprite.bounds.size;

                if (spriteSize.x > 0.01f && spriteSize.y > 0.01f)
                {
                    float scale = Mathf.Max((worldWidth * 1.32f) / spriteSize.x, (worldHeight * 1.15f) / spriteSize.y);
                    bgRenderer.transform.localScale = new Vector3(scale, scale, 1f);

                    float maxShift = Mathf.Max(0f, (spriteSize.x * scale - worldWidth) * 0.45f);
                    float parallaxX = Mathf.Clamp(-camPos.x * parallaxFactor, -maxShift, maxShift);
                    bgRenderer.transform.localPosition = new Vector3(parallaxX, 0.25f, 0f);
                }
            }
        }
    }
}
