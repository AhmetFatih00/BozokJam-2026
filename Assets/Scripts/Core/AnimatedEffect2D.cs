using UnityEngine;

namespace KullerinYolu.Core
{
    public class AnimatedEffect2D : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Sprite[] frames;
        private float fps = 18f;
        private float timer;
        private int index;

        public static void Spawn(Vector3 position, Sprite[] effectFrames, Color tint, float fps = 18f, int facingDir = 1, float scale = 1f, int sortingOrder = 14)
        {
            if (effectFrames == null || effectFrames.Length == 0) return;

            GameObject go = new GameObject("AnimatedEffect2D");
            go.transform.position = position;
            go.transform.localScale = new Vector3(facingDir >= 0 ? scale : -scale, scale, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = effectFrames[0];
            renderer.color = tint;
            renderer.sortingOrder = sortingOrder;
            ProceduralSpriteFactory.ApplyDefaultMaterial(renderer);

            AnimatedEffect2D fx = go.AddComponent<AnimatedEffect2D>();
            fx.sr = renderer;
            fx.frames = effectFrames;
            fx.fps = Mathf.Max(4f, fps);
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            timer += Time.deltaTime;
            float step = 1f / fps;
            if (timer >= step)
            {
                timer -= step;
                index++;
                if (index >= frames.Length)
                {
                    Destroy(gameObject);
                    return;
                }
                if (sr != null)
                {
                    sr.sprite = frames[index];
                }
            }
        }
    }
}
