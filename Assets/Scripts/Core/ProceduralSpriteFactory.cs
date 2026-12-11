using System.Collections.Generic;
using UnityEngine;

namespace KullerinYolu.Core
{
    public static class ProceduralSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Material defaultSpriteMaterial;

        public static void ResetCache()
        {
            Cache.Clear();
            defaultSpriteMaterial = null;
        }

        public static Material GetDefaultSpriteMaterial()
        {
            if (defaultSpriteMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    defaultSpriteMaterial = new Material(shader);
                }
            }
            return defaultSpriteMaterial;
        }

        public static void ApplyDefaultMaterial(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            Material mat = GetDefaultSpriteMaterial();
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
            }
        }

        public static Sprite GetRectSprite()
        {
            const string key = "rect_16";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreateTexture(16, 16);
            Color white = Color.white;
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    tex.SetPixel(x, y, white);
                }
            }
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetKnightSprite()
        {
            const string key = "knight_body";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = 24, h = 36;
            Texture2D tex = CreateTexture(w, h);
            Clear(tex, Color.clear);

            Color armor = new Color(0.88f, 0.90f, 0.95f, 1f);
            Color shade = new Color(0.55f, 0.60f, 0.68f, 1f);
            Color cloak = new Color(0.32f, 0.42f, 0.58f, 1f);
            Color dark = new Color(0.14f, 0.16f, 0.22f, 1f);

            // Cloak behind
            FillRect(tex, 4, 5, 5, 19, cloak);
            // Legs
            FillRect(tex, 8, 1, 3, 9, shade);
            FillRect(tex, 13, 1, 3, 9, shade);
            // Torso armor
            FillRect(tex, 7, 10, 10, 13, armor);
            FillRect(tex, 8, 11, 8, 4, shade);
            // Shoulders
            FillRect(tex, 5, 19, 14, 4, armor);
            // Helmet
            FillRect(tex, 8, 23, 8, 9, armor);
            FillRect(tex, 9, 32, 6, 2, shade);
            // Visor slit
            FillRect(tex, 11, 26, 5, 2, dark);
            // Sword at side
            FillRect(tex, 17, 12, 2, 11, new Color(0.85f, 0.88f, 0.92f, 1f));
            FillRect(tex, 16, 14, 4, 2, new Color(0.75f, 0.65f, 0.35f, 1f));

            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetVisorSprite()
        {
            const string key = "knight_visor";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreateTexture(8, 4);
            Clear(tex, Color.clear);
            FillRect(tex, 1, 1, 6, 2, Color.white);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 8, 4), new Vector2(0.5f, 0.5f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSoldierSprite()
        {
            const string key = "soldier_body";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = 22, h = 34;
            Texture2D tex = CreateTexture(w, h);
            Clear(tex, Color.clear);

            Color uniform = new Color(0.68f, 0.75f, 0.85f, 1f);
            Color shade = new Color(0.45f, 0.50f, 0.58f, 1f);
            Color face = new Color(0.84f, 0.72f, 0.62f, 1f);

            // Legs
            FillRect(tex, 7, 1, 3, 9, shade);
            FillRect(tex, 12, 1, 3, 9, shade);
            // Tunic / uniform
            FillRect(tex, 6, 10, 10, 12, uniform);
            // Helmet & face
            FillRect(tex, 8, 22, 6, 5, face);
            FillRect(tex, 7, 26, 8, 5, shade);
            // Spear / blade
            FillRect(tex, 17, 6, 2, 22, new Color(0.65f, 0.55f, 0.40f, 1f));
            FillRect(tex, 17, 28, 2, 4, new Color(0.88f, 0.90f, 0.94f, 1f));

            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetEnemySprite(bool isBoss, bool isKing)
        {
            string key = isKing ? "enemy_king" : (isBoss ? "enemy_commander" : "enemy_raider");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = isKing ? 30 : (isBoss ? 28 : 22);
            int h = isKing ? 44 : (isBoss ? 40 : 34);
            Texture2D tex = CreateTexture(w, h);
            Clear(tex, Color.clear);

            Color baseArmor = isKing
                ? new Color(0.28f, 0.08f, 0.12f, 1f)
                : (isBoss ? new Color(0.38f, 0.15f, 0.16f, 1f) : new Color(0.52f, 0.22f, 0.22f, 1f));
            Color trim = isKing ? new Color(0.95f, 0.76f, 0.24f, 1f) : new Color(0.75f, 0.26f, 0.26f, 1f);
            Color dark = new Color(0.12f, 0.08f, 0.10f, 1f);

            int cx = w / 2;
            // Legs
            FillRect(tex, cx - 5, 1, 4, 10, dark);
            FillRect(tex, cx + 1, 1, 4, 10, dark);
            // Torso
            FillRect(tex, cx - 7, 11, 14, h - 22, baseArmor);
            FillRect(tex, cx - 8, h - 15, 16, 4, trim);
            // Head
            FillRect(tex, cx - 4, h - 11, 8, 7, baseArmor);
            FillRect(tex, cx - 3, h - 8, 4, 2, new Color(1f, 0.35f, 0.25f, 1f));
            // Crown or Horns
            if (isKing)
            {
                FillRect(tex, cx - 5, h - 4, 10, 2, trim);
                FillRect(tex, cx - 5, h - 2, 2, 2, trim);
                FillRect(tex, cx - 1, h - 2, 2, 3, trim);
                FillRect(tex, cx + 3, h - 2, 2, 2, trim);
            }
            else if (isBoss)
            {
                FillRect(tex, cx - 5, h - 4, 2, 4, trim);
                FillRect(tex, cx + 3, h - 4, 2, 4, trim);
            }
            // Greatsword
            FillRect(tex, 2, 8, 3, h - 14, new Color(0.76f, 0.76f, 0.82f, 1f));
            FillRect(tex, 1, 11, 5, 2, trim);

            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSlashArcSprite()
        {
            const string key = "slash_arc";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = 24, h = 24;
            Texture2D tex = CreateTexture(w, h);
            Clear(tex, Color.clear);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - 4f) / 18f;
                    float dy = (y - 12f) / 11f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dx > 0f && r > 0.55f && r < 1.0f)
                    {
                        float alpha = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) * 3.5f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
            }
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.25f, 0.5f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetParticleSprite()
        {
            const string key = "ash_particle";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D tex = CreateTexture(8, 8);
            Clear(tex, Color.clear);
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(3.5f, 3.5f));
                    float a = Mathf.Clamp01(1f - d / 3.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 16f);
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D CreateTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static void Clear(Texture2D tex, Color color)
        {
            Color[] pixels = new Color[tex.width * tex.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }
            tex.SetPixels(pixels);
        }

        private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color color)
        {
            for (int py = y; py < y + h; py++)
            {
                if (py < 0 || py >= tex.height) continue;
                for (int px = x; px < x + w; px++)
                {
                    if (px < 0 || px >= tex.width) continue;
                    tex.SetPixel(px, py, color);
                }
            }
        }
    }
}
