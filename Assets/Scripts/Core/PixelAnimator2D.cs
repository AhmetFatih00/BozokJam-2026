using UnityEngine;

namespace KullerinYolu.Core
{
    public class PixelAnimator2D : MonoBehaviour
    {
        private SpriteRenderer primaryRenderer;
        private SpriteRenderer overlayRenderer;

        private Sprite[] currentFrames;
        private Sprite[] currentOverlayFrames;
        private string currentClipName = string.Empty;
        private float fps = 10f;
        private bool loop = true;
        private int frameIndex;
        private float timer;
        private float lockTimer;
        private bool finishedOneShot;

        public string CurrentClipName => currentClipName;
        public bool IsLocked => lockTimer > 0f;

        public void Setup(SpriteRenderer primary, SpriteRenderer overlay = null)
        {
            primaryRenderer = primary;
            overlayRenderer = overlay;
        }

        public void SetFlipX(bool flip)
        {
            if (primaryRenderer != null) primaryRenderer.flipX = flip;
            if (overlayRenderer != null) overlayRenderer.flipX = flip;
        }

        public void Play(string clipName, Sprite[] frames, float clipFps = 10f, bool shouldLoop = true, Sprite[] overlayFrames = null)
        {
            if (frames == null || frames.Length == 0) return;
            if (lockTimer > 0f && clipName != currentClipName) return;
            if (clipName == currentClipName && currentFrames == frames) return;

            currentClipName = clipName;
            currentFrames = frames;
            currentOverlayFrames = overlayFrames;
            fps = Mathf.Max(1f, clipFps);
            loop = shouldLoop;
            frameIndex = 0;
            timer = 0f;
            finishedOneShot = false;
            ApplyFrame();
        }

        public void PlayOnce(string clipName, Sprite[] frames, float clipFps = 14f, float lockDuration = 0.28f, Sprite[] overlayFrames = null)
        {
            if (frames == null || frames.Length == 0) return;

            currentClipName = clipName;
            currentFrames = frames;
            currentOverlayFrames = overlayFrames;
            fps = Mathf.Max(1f, clipFps);
            loop = false;
            frameIndex = 0;
            timer = 0f;
            lockTimer = Mathf.Max(0f, lockDuration);
            finishedOneShot = false;
            ApplyFrame();
        }

        private void Update()
        {
            if (lockTimer > 0f)
            {
                lockTimer -= Time.deltaTime;
            }

            if (currentFrames == null || currentFrames.Length <= 1 || finishedOneShot)
            {
                return;
            }

            timer += Time.deltaTime;
            float frameDuration = 1f / fps;
            if (timer >= frameDuration)
            {
                timer -= frameDuration;
                frameIndex++;
                if (frameIndex >= currentFrames.Length)
                {
                    if (loop)
                    {
                        frameIndex = 0;
                    }
                    else
                    {
                        frameIndex = currentFrames.Length - 1;
                        finishedOneShot = true;
                    }
                }
                ApplyFrame();
            }
        }

        private void ApplyFrame()
        {
            if (primaryRenderer != null && currentFrames != null && currentFrames.Length > 0)
            {
                int idx = Mathf.Clamp(frameIndex, 0, currentFrames.Length - 1);
                primaryRenderer.sprite = currentFrames[idx];
            }

            if (overlayRenderer != null && currentOverlayFrames != null && currentOverlayFrames.Length > 0)
            {
                int idx = Mathf.Clamp(frameIndex, 0, currentOverlayFrames.Length - 1);
                overlayRenderer.sprite = currentOverlayFrames[idx];
            }
        }
    }
}
