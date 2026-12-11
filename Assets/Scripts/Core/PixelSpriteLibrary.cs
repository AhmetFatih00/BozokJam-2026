using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Combat;

namespace KullerinYolu.Core
{
    public class CharacterClipSet
    {
        public Sprite[] Idle;
        public Sprite[] Walk;
        public Sprite[] Jump;
        public Sprite[] Fall;
        public Sprite[] Windup;
        public Sprite[] Attack;
        public Sprite[] Block;
        public Sprite[] Dash;
        public Sprite[] Flee;
        public Sprite[] Laugh;
        public Sprite[] Kneel;
        public Sprite[] Death;
    }

    public static class PixelSpriteLibrary
    {
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite[]> SliceCache = new Dictionary<string, Sprite[]>();
        private static readonly Dictionary<string, Sprite> SingleSpriteCache = new Dictionary<string, Sprite>();

        private static CharacterClipSet knightClips;
        private static CharacterClipSet soldierClips;
        private static readonly Dictionary<EnemyArchetype, CharacterClipSet> EnemyClipsCache = new Dictionary<EnemyArchetype, CharacterClipSet>();

        public static void ResetStaticState()
        {
            TextureCache.Clear();
            SliceCache.Clear();
            SingleSpriteCache.Clear();
            knightClips = null;
            soldierClips = null;
            EnemyClipsCache.Clear();
        }

        private static Texture2D LoadTex(string resourcePath, FilterMode filterMode = FilterMode.Bilinear)
        {
            if (TextureCache.TryGetValue(resourcePath, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = filterMode;
                tex.wrapMode = TextureWrapMode.Clamp;
                TextureCache[resourcePath] = tex;
            }
            return tex;
        }

        private static Sprite[] SliceRange(string resourcePath, int cols, int rows, int rowIndex, int frameCount, float pixelsPerUnit, Vector2 pivot)
        {
            string key = $"{resourcePath}_{cols}x{rows}_r{rowIndex}_n{frameCount}";
            if (SliceCache.TryGetValue(key, out Sprite[] cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = LoadTex(resourcePath, FilterMode.Bilinear);
            if (tex == null) return new Sprite[0];

            float cellW = tex.width / (float)cols;
            float cellH = tex.height / (float)rows;
            float y = tex.height - (rowIndex + 1) * cellH;

            Sprite[] frames = new Sprite[frameCount];
            for (int c = 0; c < frameCount; c++)
            {
                Rect rect = new Rect(c * cellW, y, cellW, cellH);
                frames[c] = Sprite.Create(tex, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            SliceCache[key] = frames;
            return frames;
        }

        private static Sprite[] SliceSingleFrame(string resourcePath, int cols, int rows, int colIndex, int rowIndex, float pixelsPerUnit, Vector2 pivot)
        {
            string key = $"{resourcePath}_{cols}x{rows}_c{colIndex}_r{rowIndex}";
            if (SliceCache.TryGetValue(key, out Sprite[] cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = LoadTex(resourcePath, FilterMode.Bilinear);
            if (tex == null) return new Sprite[0];

            float cellW = tex.width / (float)cols;
            float cellH = tex.height / (float)rows;
            float y = tex.height - (rowIndex + 1) * cellH;
            Rect rect = new Rect(colIndex * cellW, y, cellW, cellH);
            Sprite[] arr = new[] { Sprite.Create(tex, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect) };
            SliceCache[key] = arr;
            return arr;
        }

        public static CharacterClipSet GetKnightClips()
        {
            if (knightClips != null) return knightClips;
            Vector2 pivot = new Vector2(0.5f, 0.038f);
            const string path = "Art/Sprites/knight_sheet";
            knightClips = new CharacterClipSet
            {
                Idle = SliceRange(path, 6, 7, 0, 2, 64f, pivot),
                Walk = SliceRange(path, 6, 7, 1, 4, 64f, pivot),
                Jump = SliceSingleFrame(path, 6, 7, 0, 2, 64f, pivot),
                Fall = SliceSingleFrame(path, 6, 7, 1, 2, 64f, pivot),
                Attack = SliceRange(path, 6, 7, 3, 4, 64f, pivot),
                Block = SliceRange(path, 6, 7, 4, 2, 64f, pivot),
                Dash = SliceRange(path, 6, 7, 5, 2, 64f, pivot),
                Kneel = SliceRange(path, 6, 7, 6, 2, 64f, pivot)
            };
            return knightClips;
        }

        public static CharacterClipSet GetSoldierClips()
        {
            if (soldierClips != null) return soldierClips;
            Vector2 pivot = new Vector2(0.5f, 0.038f);
            const string path = "Art/Sprites/soldier_sheet";
            soldierClips = new CharacterClipSet
            {
                Idle = SliceRange(path, 4, 5, 0, 2, 64f, pivot),
                Walk = SliceRange(path, 4, 5, 1, 4, 64f, pivot),
                Attack = SliceRange(path, 4, 5, 2, 4, 64f, pivot),
                Flee = SliceRange(path, 4, 5, 3, 2, 64f, pivot),
                Death = SliceRange(path, 4, 5, 4, 3, 64f, pivot)
            };
            return soldierClips;
        }

        public static CharacterClipSet GetEnemyClips(EnemyArchetype archetype)
        {
            if (EnemyClipsCache.TryGetValue(archetype, out CharacterClipSet cached) && cached != null)
            {
                return cached;
            }

            Vector2 pivot = new Vector2(0.5f, 0.035f);
            CharacterClipSet set;

            switch (archetype)
            {
                case EnemyArchetype.RoyalRaider:
                    set = new CharacterClipSet
                    {
                        Idle = SliceRange("Art/Sprites/raider_sheet", 4, 5, 0, 2, 64f, pivot),
                        Walk = SliceRange("Art/Sprites/raider_sheet", 4, 5, 1, 4, 64f, pivot),
                        Windup = SliceRange("Art/Sprites/raider_sheet", 4, 5, 2, 2, 64f, pivot),
                        Attack = SliceRange("Art/Sprites/raider_sheet", 4, 5, 3, 4, 64f, pivot),
                        Death = SliceRange("Art/Sprites/raider_sheet", 4, 5, 4, 3, 64f, pivot)
                    };
                    break;

                case EnemyArchetype.RoyalGuard:
                    set = new CharacterClipSet
                    {
                        Idle = SliceRange("Art/Sprites/guard_sheet", 4, 5, 0, 2, 64f, pivot),
                        Walk = SliceRange("Art/Sprites/guard_sheet", 4, 5, 1, 4, 64f, pivot),
                        Windup = SliceRange("Art/Sprites/guard_sheet", 4, 5, 2, 2, 64f, pivot),
                        Attack = SliceRange("Art/Sprites/guard_sheet", 4, 5, 3, 4, 64f, pivot),
                        Death = SliceRange("Art/Sprites/guard_sheet", 4, 5, 4, 3, 64f, pivot)
                    };
                    break;

                case EnemyArchetype.HighCommanderBoss:
                    set = new CharacterClipSet
                    {
                        Idle = SliceRange("Art/Sprites/commander_sheet", 4, 5, 0, 2, 64f, pivot),
                        Walk = SliceRange("Art/Sprites/commander_sheet", 4, 5, 1, 4, 64f, pivot),
                        Windup = SliceRange("Art/Sprites/commander_sheet", 4, 5, 2, 2, 64f, pivot),
                        Attack = SliceRange("Art/Sprites/commander_sheet", 4, 5, 3, 4, 64f, pivot),
                        Death = SliceRange("Art/Sprites/commander_sheet", 4, 5, 4, 3, 64f, pivot)
                    };
                    break;

                case EnemyArchetype.EvilKingBoss:
                default:
                    set = new CharacterClipSet
                    {
                        Idle = SliceRange("Art/Sprites/king_sheet", 4, 6, 0, 2, 64f, pivot),
                        Walk = SliceRange("Art/Sprites/king_sheet", 4, 6, 1, 4, 64f, pivot),
                        Windup = SliceRange("Art/Sprites/king_sheet", 4, 6, 2, 2, 64f, pivot),
                        Attack = SliceRange("Art/Sprites/king_sheet", 4, 6, 3, 4, 64f, pivot),
                        Laugh = SliceRange("Art/Sprites/king_sheet", 4, 6, 4, 4, 64f, pivot),
                        Death = SliceRange("Art/Sprites/king_sheet", 4, 6, 5, 3, 64f, pivot)
                    };
                    break;
            }

            EnemyClipsCache[archetype] = set;
            return set;
        }

        public static Sprite GetChapterBackground(ChapterId chapterId)
        {
            string name;
            switch (chapterId)
            {
                case ChapterId.Prolog_KoyBaskini:
                    name = "bg_prolog_village";
                    break;
                case ChapterId.Bolum1_SessizSabah:
                case ChapterId.Bolum2_KayipAskerler:
                    name = "bg_dawn_road";
                    break;
                case ChapterId.Bolum3_Ihanet:
                case ChapterId.Bolum4_Fedakarlik:
                    name = "bg_betrayal_bridge";
                    break;
                case ChapterId.Bolum5_SonKale:
                    name = "bg_castle_gate";
                    break;
                case ChapterId.Bolum6_SonSavas:
                default:
                    name = "bg_throne_room";
                    break;
            }

            return GetFullSprite("Art/Backgrounds/" + name, 100f, new Vector2(0.5f, 0.5f));
        }

        public static Sprite GetChapterGroundTile(ChapterId chapterId)
        {
            string name;
            switch (chapterId)
            {
                case ChapterId.Prolog_KoyBaskini:
                    name = "ground_village";
                    break;
                case ChapterId.Bolum1_SessizSabah:
                case ChapterId.Bolum2_KayipAskerler:
                    name = "ground_road";
                    break;
                case ChapterId.Bolum3_Ihanet:
                case ChapterId.Bolum4_Fedakarlik:
                    name = "ground_bridge";
                    break;
                case ChapterId.Bolum5_SonKale:
                    name = "ground_castle";
                    break;
                case ChapterId.Bolum6_SonSavas:
                default:
                    name = "ground_throne";
                    break;
            }

            return GetFullSprite("Art/Environment/" + name, 64f, new Vector2(0.5f, 1f));
        }

        public static Sprite GetPropSprite(string propName)
        {
            return GetFullSprite("Art/Environment/" + propName, 64f, new Vector2(0.5f, 0f));
        }

        public static Sprite[] GetTorchFrames()
        {
            return SliceRange("Art/Environment/prop_torch_sheet", 4, 1, 0, 4, 48f, new Vector2(0.5f, 0.02f));
        }

        public static Sprite[] GetGateSprites()
        {
            return SliceRange("Art/Environment/prop_gate_sheet", 2, 1, 0, 2, 48f, new Vector2(0.5f, 0f));
        }

        public static Sprite[] GetSlashFrames()
        {
            return SliceRange("Art/VFX/vfx_slash_sheet", 4, 1, 0, 4, 64f, new Vector2(0.28f, 0.5f));
        }

        public static Sprite[] GetHitFrames()
        {
            return SliceRange("Art/VFX/vfx_hit_sheet", 4, 1, 0, 4, 64f, new Vector2(0.5f, 0.5f));
        }

        public static Sprite[] GetBlockFrames()
        {
            return SliceRange("Art/VFX/vfx_block_sheet", 3, 1, 0, 3, 64f, new Vector2(0.5f, 0.5f));
        }

        public static Sprite GetShadowSprite()
        {
            return GetFullSprite("Art/VFX/vfx_shadow", 64f, new Vector2(0.5f, 0.5f));
        }

        public static Sprite GetEmberSprite()
        {
            return GetFullSprite("Art/VFX/vfx_ember", 32f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite GetFullSprite(string resourcePath, float pixelsPerUnit, Vector2 pivot)
        {
            string key = $"{resourcePath}_{pixelsPerUnit}";
            if (SingleSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = LoadTex(resourcePath, FilterMode.Bilinear);
            if (tex == null) return null;

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            SingleSpriteCache[key] = sp;
            return sp;
        }
    }
}
