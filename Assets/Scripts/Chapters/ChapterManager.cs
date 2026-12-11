using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Audio;
using KullerinYolu.Choices;
using KullerinYolu.Combat;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.Soldiers;
using KullerinYolu.UI;

namespace KullerinYolu.Chapters
{
    public class ChapterManager : MonoBehaviour
    {
        public static ChapterManager Instance { get; private set; }

        [SerializeField] private List<ChapterData> chapters = new List<ChapterData>();

        private int currentChapterIndex;
        private Transform stageRoot;
        private readonly List<EnemyController2D> activeEnemies = new List<EnemyController2D>();
        private readonly List<SoldierAI2D> chapterSoldiers = new List<SoldierAI2D>();
        private GameObject exitGateVisual;
        private bool chapterCombatCleared;
        private bool transitionInProgress;

        public int CurrentChapterIndex => currentChapterIndex;
        public ChapterData CurrentChapter => (chapters != null && currentChapterIndex >= 0 && currentChapterIndex < chapters.Count)
            ? chapters[currentChapterIndex]
            : null;

        public event Action<ChapterData> OnChapterStarted;
        public event Action<string, bool> OnObjectiveUpdated;
        public event Action<string[], Action> OnNarrationRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static void ResetStaticState()
        {
            Instance = null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetChapters(List<ChapterData> chapterAssets)
        {
            if (chapterAssets != null && chapterAssets.Count > 0)
            {
                chapters = chapterAssets;
            }
        }

        public void EnsureChaptersLoaded()
        {
            if (chapters == null || chapters.Count == 0)
            {
                chapters = ChapterCatalog.CreateDefaultChapters();
            }
        }

        public void StartCampaign(bool includePrologue)
        {
            EnsureChaptersLoaded();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetRunState();
            }

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null)
            {
                knight.Health.ResetToFull();
            }

            int startIndex = includePrologue ? 0 : 1;
            LoadChapter(startIndex);
        }

        public void LoadChapter(int index)
        {
            EnsureChaptersLoaded();
            if (index < 0 || index >= chapters.Count) return;

            StopAllCoroutines();
            transitionInProgress = false;
            chapterCombatCleared = false;
            currentChapterIndex = index;

            ChapterData data = chapters[index];
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterChapterReached(data.Id);
            }

            BuildChapterStage(data);
            if (GameUIManager.Instance != null && !data.HasCommanderBoss && !data.HasEvilKingBoss)
            {
                GameUIManager.Instance.SetBossBar(string.Empty, 0f, 1f, false);
            }
            OnChapterStarted?.Invoke(data);
            OnObjectiveUpdated?.Invoke(data.ObjectiveText, false);

            if (data.OpeningLines != null && data.OpeningLines.Length > 0 && OnNarrationRequested != null)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetGameState(data.IsPrologue ? GameState.Prologue : GameState.Cutscene);
                }

                OnNarrationRequested.Invoke(data.OpeningLines, () =>
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.SetGameState(GameState.Playing);
                    }
                });
            }
            else
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetGameState(GameState.Playing);
                }
            }
        }

        private void BuildChapterStage(ChapterData data)
        {
            if (stageRoot != null)
            {
                Destroy(stageRoot.gameObject);
            }
            activeEnemies.Clear();
            chapterSoldiers.Clear();

            stageRoot = new GameObject("ChapterStage_" + data.Id).transform;

            float length = Mathf.Max(22f, data.ArenaLength);

            // Ground & invisible arena walls
            CreateGround(length, data);
            CreateBoundaryWall(-1.5f, 12f);
            CreateBoundaryWall(length + 1.5f, 12f);
            CreateAtmosphericBackdrops(length, data);

            ParallaxBackground2D parallax = FindAnyObjectByType<ParallaxBackground2D>();
            if (parallax == null)
            {
                GameObject bgRoot = new GameObject("ParallaxBackground2D");
                parallax = bgRoot.AddComponent<ParallaxBackground2D>();
            }
            parallax.ConfigureForChapter(data.Id, data.SkyTopColor);

            // Position Knight & Camera
            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null)
            {
                knight.ResetForChapter(new Vector3(2.2f, 0.1f, 0f));
            }

            CameraFollow2D cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null)
            {
                cam.SetBounds(3.5f, length - 3.5f);
                cam.SetSkyColor(data.SkyTopColor);
                if (knight != null) cam.SetTarget(knight.transform);
            }

            // Populate soldiers & enemies per chapter narrative
            PopulateChapterActors(data, length);

            // Moral Choice Trigger Zone (if chapter has one)
            if (!string.IsNullOrEmpty(data.ChoiceId))
            {
                ChoiceEventData choice = ChoiceManager.Instance != null
                    ? ChoiceManager.Instance.GetChoiceById(data.ChoiceId)
                    : null;

                if (choice != null)
                {
                    CreateChoiceTrigger(length * 0.42f, choice, data.Id);
                }
            }

            // Chapter Exit Gate (for chapters 1..5)
            if (!data.IsPrologue && !data.IsFinalChapter)
            {
                CreateExitGate(length - 2.4f);
            }
            else
            {
                exitGateVisual = null;
            }
        }

        private void CreateGround(float length, ChapterData data)
        {
            GameObject groundColliderObj = new GameObject("GroundCollider");
            groundColliderObj.transform.SetParent(stageRoot, false);
            groundColliderObj.transform.position = new Vector3(length * 0.5f, -1.5f, 0f);
            BoxCollider2D box = groundColliderObj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(length + 10f, 3f);
            groundColliderObj.AddComponent<GroundSurface>();

            Sprite tileSprite = PixelSpriteLibrary.GetChapterGroundTile(data.Id);
            if (tileSprite != null)
            {
                float tileWidth = tileSprite.bounds.size.x;
                float startX = -4f;
                float endX = length + 4f;
                for (float x = startX; x <= endX; x += tileWidth)
                {
                    GameObject tile = new GameObject("GroundTile");
                    tile.transform.SetParent(stageRoot, false);
                    tile.transform.position = new Vector3(x, 0.04f, 0f);
                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = tileSprite;
                    sr.sortingOrder = 1;
                    ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
                }

                // Deep earth fill below tile row so camera shake never reveals a seam
                GameObject subEarth = new GameObject("GroundSubEarth");
                subEarth.transform.SetParent(stageRoot, false);
                subEarth.transform.position = new Vector3(length * 0.5f, -2.8f, 0f);
                subEarth.transform.localScale = new Vector3(length + 12f, 3.6f, 1f);
                SpriteRenderer subSr = subEarth.AddComponent<SpriteRenderer>();
                subSr.sprite = ProceduralSpriteFactory.GetRectSprite();
                subSr.color = Color.Lerp(data.GroundTint, Color.black, 0.65f);
                subSr.sortingOrder = 0;
                ProceduralSpriteFactory.ApplyDefaultMaterial(subSr);
            }
            else
            {
                GameObject fallback = new GameObject("GroundFallback");
                fallback.transform.SetParent(stageRoot, false);
                fallback.transform.position = new Vector3(length * 0.5f, -1.5f, 0f);
                fallback.transform.localScale = new Vector3(length + 8f, 3f, 1f);
                SpriteRenderer sr = fallback.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSpriteFactory.GetRectSprite();
                sr.color = data.GroundTint;
                sr.sortingOrder = 1;
                ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
            }
        }

        private void CreateBoundaryWall(float xPos, float height)
        {
            GameObject wall = new GameObject("Wall");
            wall.transform.SetParent(stageRoot, false);
            wall.transform.position = new Vector3(xPos, height * 0.5f - 1f, 0f);
            BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, height);
        }

        private void CreateAtmosphericBackdrops(float length, ChapterData data)
        {
            switch (data.Id)
            {
                case ChapterId.Prolog_KoyBaskini:
                    for (float x = 3.5f; x < length - 2f; x += 6.5f) SpawnAnimatedTorch(x);
                    break;

                case ChapterId.Bolum1_SessizSabah:
                case ChapterId.Bolum2_KayipAskerler:
                    SpawnAnimatedTorch(length * 0.42f);
                    break;

                case ChapterId.Bolum3_Ihanet:
                case ChapterId.Bolum4_Fedakarlik:
                    for (float x = 6.5f; x < length - 4f; x += 8.5f) SpawnAnimatedTorch(x);
                    break;

                case ChapterId.Bolum5_SonKale:
                case ChapterId.Bolum6_SonSavas:
                    for (float x = 4.5f; x < length - 4f; x += 6.5f) SpawnAnimatedTorch(x);
                    break;
            }
        }

        private void SpawnProp(string propName, float x, float y, int sortingOrder, float scale = 1f, bool flipX = false)
        {
            Sprite sp = PixelSpriteLibrary.GetPropSprite(propName);
            if (sp == null) return;

            GameObject obj = new GameObject("Prop_" + propName);
            obj.transform.SetParent(stageRoot, false);
            obj.transform.position = new Vector3(x, y, 0.5f);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.flipX = flipX;
            sr.sortingOrder = sortingOrder;
            ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
        }

        private void SpawnAnimatedTorch(float x)
        {
            Sprite[] frames = PixelSpriteLibrary.GetTorchFrames();
            if (frames == null || frames.Length == 0) return;

            GameObject obj = new GameObject("Prop_Torch");
            obj.transform.SetParent(stageRoot, false);
            obj.transform.position = new Vector3(x, 0f, 0.3f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = -2;
            ProceduralSpriteFactory.ApplyDefaultMaterial(sr);

            PixelAnimator2D anim = obj.AddComponent<PixelAnimator2D>();
            anim.Setup(sr);
            anim.Play("Flicker", frames, 9f, true);
        }

        private void PopulateChapterActors(ChapterData data, float length)
        {
            switch (data.Id)
            {
                case ChapterId.Prolog_KoyBaskini:
                    SpawnSoldier(4.5f, SoldierData.CreateRuntimePreset("Köy Muhafızı", SoldierBehaviorState.Ally, 0.9f, 0.8f, 55f, 11f), -1.8f);
                    SpawnSoldier(6.0f, SoldierData.CreateRuntimePreset("Genç Asker", SoldierBehaviorState.Ally, 0.9f, 0.7f, 45f, 10f), -3.1f);
                    SpawnEnemiesSpread(11f, length - 4f, data.EnemyCount, EnemyArchetype.RoyalRaider, 0.85f);
                    break;

                case ChapterId.Bolum1_SessizSabah:
                    SpawnEnemiesSpread(12f, length - 5f, data.EnemyCount, EnemyArchetype.RoyalRaider, 0.95f);
                    break;

                case ChapterId.Bolum2_KayipAskerler:
                    // Uniformed soldiers: one joins, one fears & flees, one awaits humanity/choice
                    SpawnSoldier(9.5f, SoldierData.CreateRuntimePreset("Sadık Er", SoldierBehaviorState.Neutral, 0.85f, 0.75f), -1.9f, SoldierBehaviorState.Ally);
                    SpawnSoldier(13.0f, SoldierData.CreateRuntimePreset("Korkmuş Er", SoldierBehaviorState.Neutral, 0.25f, 0.2f), -2.8f, SoldierBehaviorState.Fleeing);
                    SpawnSoldier(16.5f, SoldierData.CreateRuntimePreset("Kararsız Er", SoldierBehaviorState.Neutral, 0.50f, 0.45f), -3.6f, null);
                    SpawnEnemiesSpread(18f, length - 5f, data.EnemyCount, EnemyArchetype.RoyalRaider, 1.0f);
                    break;

                case ChapterId.Bolum3_Ihanet:
                    // Former comrades turn into Betrayers when approached!
                    SpawnSoldier(11.0f, SoldierData.CreateRuntimePreset("Eski Dost — Demir", SoldierBehaviorState.Neutral, 0.1f, 0.2f, 65f, 15f), -2f, SoldierBehaviorState.Betrayed);
                    SpawnSoldier(15.0f, SoldierData.CreateRuntimePreset("Eski Dost — Boran", SoldierBehaviorState.Neutral, 0.1f, 0.2f, 65f, 14f), -2f, SoldierBehaviorState.Betrayed);
                    SpawnSoldier(7.5f, SoldierData.CreateRuntimePreset("Sadık Nöbetçi", SoldierBehaviorState.Ally, 0.9f, 0.8f, 75f, 15f), -2.2f);
                    SpawnEnemiesSpread(21f, length - 5f, data.EnemyCount, EnemyArchetype.RoyalGuard, 1.0f);
                    break;

                case ChapterId.Bolum4_Fedakarlik:
                    // Senior comrade ready to sacrifice and draw aggro against heavy royal wave
                    SpawnSoldier(10.0f, SoldierData.CreateRuntimePreset("Kıdemli Asker — Kaan", SoldierBehaviorState.Ally, 1.0f, 1.0f, 140f, 16f), -1.8f);
                    SpawnSoldier(13.5f, SoldierData.CreateRuntimePreset("Gönüllü Yoldaş", SoldierBehaviorState.Neutral, 0.75f, 0.75f, 95f, 14f), -3.0f, SoldierBehaviorState.Ally);
                    SpawnEnemiesSpread(19f, length - 4.5f, data.EnemyCount, EnemyArchetype.RoyalGuard, 1.05f);
                    break;

                case ChapterId.Bolum5_SonKale:
                    SpawnSoldier(5.5f, SoldierData.CreateRuntimePreset("Son Yoldaş", SoldierBehaviorState.Ally, 0.9f, 0.9f, 85f, 15f), -2.2f);
                    SpawnEnemiesSpread(12f, 18f, data.EnemyCount, EnemyArchetype.RoyalGuard, 1.0f);
                    SpawnEnemy(length - 6.5f, EnemyArchetype.HighCommanderBoss, 1.0f);
                    break;

                case ChapterId.Bolum6_SonSavas:
                    SpawnEnemy(length - 6.5f, EnemyArchetype.EvilKingBoss, 1.0f);
                    break;
            }
        }

        private SoldierAI2D SpawnSoldier(float x, SoldierData data, float followOffset, SoldierBehaviorState? forcedOutcome = null)
        {
            GameObject obj = new GameObject("Soldier_" + data.SoldierName);
            obj.transform.SetParent(stageRoot, false);
            obj.transform.position = new Vector3(x, 0.1f, 0f);
            SoldierAI2D ai = obj.AddComponent<SoldierAI2D>();
            ai.Initialize(data, followOffset, forcedOutcome);
            IgnoreKnightCollision(obj.GetComponent<Collider2D>());
            chapterSoldiers.Add(ai);
            return ai;
        }

        private void SpawnEnemiesSpread(float startX, float endX, int count, EnemyArchetype type, float hpScale)
        {
            if (count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (float)i / (count - 1);
                float x = Mathf.Lerp(startX, endX, t);
                SpawnEnemy(x, type, hpScale);
            }
        }

        private EnemyController2D SpawnEnemy(float x, EnemyArchetype type, float hpScale)
        {
            GameObject obj = new GameObject("Enemy_" + type);
            obj.transform.SetParent(stageRoot, false);
            obj.transform.position = new Vector3(x, 0.1f, 0f);
            EnemyController2D enemy = obj.AddComponent<EnemyController2D>();
            enemy.Initialize(type, hpScale);
            enemy.OnEnemyDefeated += HandleEnemyDefeated;
            IgnoreKnightCollision(obj.GetComponent<Collider2D>());
            activeEnemies.Add(enemy);
            return enemy;
        }

        private void IgnoreKnightCollision(Collider2D actorCollider)
        {
            if (actorCollider == null) return;
            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null)
            {
                Collider2D knightCol = knight.GetComponent<Collider2D>();
                if (knightCol != null)
                {
                    Physics2D.IgnoreCollision(actorCollider, knightCol, true);
                }
            }

            for (int i = 0; i < chapterSoldiers.Count; i++)
            {
                if (chapterSoldiers[i] == null) continue;
                Collider2D col = chapterSoldiers[i].GetComponent<Collider2D>();
                if (col != null && col != actorCollider)
                {
                    Physics2D.IgnoreCollision(actorCollider, col, true);
                }
            }

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] == null) continue;
                Collider2D col = activeEnemies[i].GetComponent<Collider2D>();
                if (col != null && col != actorCollider)
                {
                    Physics2D.IgnoreCollision(actorCollider, col, true);
                }
            }
        }

        private void CreateChoiceTrigger(float x, ChoiceEventData choice, ChapterId chapterId)
        {
            GameObject triggerObj = new GameObject("ChoiceTrigger_" + choice.ChoiceId);
            triggerObj.transform.SetParent(stageRoot, false);
            triggerObj.transform.position = new Vector3(x, 0f, 0f);

            // Visible world beacon & glowing orb so player clearly sees the moral encounter ahead
            GameObject beacon = new GameObject("ChoiceBeacon");
            beacon.transform.SetParent(triggerObj.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            beacon.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            SpriteRenderer bSr = beacon.AddComponent<SpriteRenderer>();
            bSr.sprite = PixelSpriteLibrary.GetEmberSprite() ?? ProceduralSpriteFactory.GetParticleSprite();
            bSr.color = new Color(1f, 0.84f, 0.35f, 0.85f);
            bSr.sortingOrder = 10;
            ProceduralSpriteFactory.ApplyDefaultMaterial(bSr);

            StoryTriggerZone2D zone = triggerObj.AddComponent<StoryTriggerZone2D>();
            zone.Configure(new Vector2(2.4f, 5f), () =>
            {
                if (beacon != null) beacon.SetActive(false);
                if (ChoiceManager.Instance != null)
                {
                    ChoiceManager.Instance.PresentChoice(choice, chapterId);
                }
            });
        }

        private void CreateExitGate(float x)
        {
            GameObject gate = new GameObject("ChapterExitGate");
            gate.transform.SetParent(stageRoot, false);
            gate.transform.position = new Vector3(x, 0f, 0f);

            GameObject visual = new GameObject("GateBanner");
            visual.transform.SetParent(gate.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            Sprite[] gateFrames = PixelSpriteLibrary.GetGateSprites();
            if (gateFrames != null && gateFrames.Length > 0)
            {
                sr.sprite = gateFrames[0];
                sr.color = new Color(0.85f, 0.85f, 0.9f, 0.92f);
            }
            else
            {
                visual.transform.localPosition = new Vector3(0f, 1.8f, 0f);
                visual.transform.localScale = new Vector3(0.65f, 3.6f, 1f);
                sr.sprite = ProceduralSpriteFactory.GetRectSprite();
                sr.color = new Color(0.95f, 0.78f, 0.30f, 0.25f);
            }
            sr.sortingOrder = 3;
            ProceduralSpriteFactory.ApplyDefaultMaterial(sr);
            exitGateVisual = visual;

            StoryTriggerZone2D zone = gate.AddComponent<StoryTriggerZone2D>();
            zone.Configure(new Vector2(2.0f, 4.5f), TryAdvanceThroughGate, false);
        }

        private void HandleEnemyDefeated(EnemyController2D enemy)
        {
            activeEnemies.Remove(enemy);
            CheckChapterClearState();
        }

        private void CheckChapterClearState()
        {
            ChapterData data = CurrentChapter;
            if (data == null || transitionInProgress) return;

            bool allDead = activeEnemies.Count == 0;
            if (!allDead) return;

            chapterCombatCleared = true;

            if (data.IsPrologue)
            {
                StartCoroutine(PlayPrologueClimaxRoutine(data));
            }
            else if (data.IsFinalChapter)
            {
                StartCoroutine(PlayFinalTragicEndingRoutine(data));
            }
            else
            {
                if (exitGateVisual != null)
                {
                    SpriteRenderer sr = exitGateVisual.GetComponent<SpriteRenderer>();
                    Sprite[] gateFrames = PixelSpriteLibrary.GetGateSprites();
                    if (sr != null)
                    {
                        if (gateFrames != null && gateFrames.Length > 1)
                        {
                            sr.sprite = gateFrames[1];
                            sr.color = Color.white;
                        }
                        else
                        {
                            sr.color = new Color(0.98f, 0.85f, 0.35f, 0.92f);
                        }
                    }
                }
                OnObjectiveUpdated?.Invoke("Tehdit temizlendi! Sağdaki Altın Geçitten ilerle.", true);
            }
        }

        private void TryAdvanceThroughGate()
        {
            if (transitionInProgress) return;
            ChapterData data = CurrentChapter;
            if (data == null) return;

            // Chapter 4 allows passing while the sacrificing soldier holds off enemies!
            bool sacrificeActive = false;
            if (data.Id == ChapterId.Bolum4_Fedakarlik)
            {
                for (int i = 0; i < chapterSoldiers.Count; i++)
                {
                    if (chapterSoldiers[i] != null && chapterSoldiers[i].CurrentState == SoldierBehaviorState.Sacrificing)
                    {
                        sacrificeActive = true;
                        break;
                    }
                }
            }

            if (!chapterCombatCleared && !sacrificeActive)
            {
                KnightController2D knight = FindAnyObjectByType<KnightController2D>();
                if (knight != null)
                {
                    FloatingText2D.Spawn(knight.transform.position + Vector3.up * 2.8f, "Önce düşmanları durdurmalısın!", new Color(1f, 0.7f, 0.3f, 1f), 1.4f);
                }
                return;
            }

            StartCoroutine(AdvanceToNextChapterRoutine(data));
        }

        private IEnumerator PlayPrologueClimaxRoutine(ChapterData data)
        {
            transitionInProgress = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Cutscene);
            }

            // Spawn Evil King silhouette at village edge laughing
            GameObject kingObj = new GameObject("Prologue_EvilKingSilhouette");
            kingObj.transform.SetParent(stageRoot, false);
            kingObj.transform.position = new Vector3(data.ArenaLength - 3.5f, 0.05f, 0f);
            SpriteRenderer kingSr = kingObj.AddComponent<SpriteRenderer>();
            CharacterClipSet kingClips = PixelSpriteLibrary.GetEnemyClips(EnemyArchetype.EvilKingBoss);
            if (kingClips != null && kingClips.Laugh != null && kingClips.Laugh.Length > 0)
            {
                kingSr.sprite = kingClips.Laugh[0];
                PixelAnimator2D kingAnim = kingObj.AddComponent<PixelAnimator2D>();
                kingAnim.Setup(kingSr);
                kingAnim.SetFlipX(true);
                kingAnim.Play("Laugh", kingClips.Laugh, 8f, true);
            }
            else
            {
                kingSr.sprite = ProceduralSpriteFactory.GetEnemySprite(false, true);
            }
            kingSr.color = Color.white;
            kingSr.sortingOrder = 6;
            ProceduralSpriteFactory.ApplyDefaultMaterial(kingSr);

            if (SoundManager.Instance != null) SoundManager.Instance.PlayKingLaugh();
            FloatingText2D.Spawn(kingObj.transform.position + Vector3.up * 3.1f, "HA HA HA HA!", new Color(1f, 0.25f, 0.25f, 1f), 2.4f);
            yield return new WaitForSeconds(1.8f);

            yield return AdvanceToNextChapterRoutine(data);
        }

        private IEnumerator PlayFinalTragicEndingRoutine(ChapterData data)
        {
            transitionInProgress = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Cutscene);
            }

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null)
            {
                knight.EnterDyingKneelPose();
                FloatingText2D.Spawn(knight.transform.position + Vector3.up * 2.5f, "Sonunda... bitti...", new Color(0.85f, 0.9f, 1f, 1f), 2.2f);

                // Surviving / loyal comrades gather beside the dying knight
                SpawnSoldier(knight.transform.position.x - 1.6f, SoldierData.CreateRuntimePreset("Yoldaş", SoldierBehaviorState.Ally, 1f, 1f), -1.6f);
                SpawnSoldier(knight.transform.position.x + 1.6f, SoldierData.CreateRuntimePreset("Sadık Muhafız", SoldierBehaviorState.Ally, 1f, 1f), 1.6f);
            }

            yield return new WaitForSeconds(1.8f);

            if (data.ClosingLines != null && data.ClosingLines.Length > 0 && OnNarrationRequested != null)
            {
                bool done = false;
                OnNarrationRequested.Invoke(data.ClosingLines, () => done = true);
                while (!done) yield return null;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerTragicVictory();
            }
        }

        private IEnumerator AdvanceToNextChapterRoutine(ChapterData data)
        {
            transitionInProgress = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Cutscene);
            }

            if (data.ClosingLines != null && data.ClosingLines.Length > 0 && OnNarrationRequested != null)
            {
                bool done = false;
                OnNarrationRequested.Invoke(data.ClosingLines, () => done = true);
                while (!done) yield return null;
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
            }

            LoadChapter(currentChapterIndex + 1);
        }
    }
}
