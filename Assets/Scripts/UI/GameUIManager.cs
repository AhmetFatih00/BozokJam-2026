using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using KullerinYolu.Chapters;
using KullerinYolu.Choices;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.Soldiers;

namespace KullerinYolu.UI
{
    public class GameUIManager : MonoBehaviour
    {
        public static GameUIManager Instance { get; private set; }

        private Font uiFont;
        private Canvas rootCanvas;

        // HUD
        private GameObject hudRoot;
        private Image vignetteOverlay;
        private Image hpFill;
        private Text hpText;
        private Image humanityFill;
        private Text humanityText;
        private Text humanityStageText;
        private Text alliesCountText;
        private Text chapterBannerText;
        private Text objectiveText;

        // Boss Bar
        private GameObject bossBarRoot;
        private Image bossHpFill;
        private Text bossNameText;

        // Pause Menu
        private GameObject pausePanel;
        private bool isPaused;

        // Main Menu
        private GameObject mainMenuPanel;

        // Narration
        private GameObject narrationPanel;
        private Text narrationText;
        private string[] activeLines;
        private int activeLineIndex;
        private Action narrationCompletedCallback;

        // Choice Modal
        private GameObject choicePanel;
        private Text choiceSpeakerText;
        private Text choicePromptText;
        private Transform choiceOptionsContainer;
        private readonly List<Button> choiceButtons = new List<Button>();

        // Endings
        private GameObject gameOverPanel;
        private Text gameOverSummaryText;
        private GameObject victoryPanel;
        private Text victorySummaryText;

        private bool uiBuilt;
        private bool eventsWired;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
        }

        private void Start()
        {
            WireEvents();
            RefreshPanelsForState(GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.MainMenu);
        }

        public static void ResetStaticState()
        {
            Instance = null;
        }

        private void OnDestroy()
        {
            if (isPaused)
            {
                isPaused = false;
                Time.timeScale = 1f;
            }
            UnwireEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void WireEvents()
        {
            if (eventsWired) return;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                GameManager.Instance.OnPermadeathTriggered += HandlePermadeath;
                GameManager.Instance.OnTragicVictoryTriggered += HandleTragicVictory;
                GameManager.Instance.Humanity.OnHumanityChanged += HandleHumanityChanged;
            }
            if (ChapterManager.Instance != null)
            {
                ChapterManager.Instance.OnChapterStarted += HandleChapterStarted;
                ChapterManager.Instance.OnObjectiveUpdated += HandleObjectiveUpdated;
                ChapterManager.Instance.OnNarrationRequested += HandleNarrationRequested;
            }
            if (ChoiceManager.Instance != null)
            {
                ChoiceManager.Instance.OnChoicePresented += HandleChoicePresented;
                ChoiceManager.Instance.OnChoiceResolved += HandleChoiceResolved;
            }
            eventsWired = true;
        }

        private void UnwireEvents()
        {
            if (!eventsWired) return;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnPermadeathTriggered -= HandlePermadeath;
                GameManager.Instance.OnTragicVictoryTriggered -= HandleTragicVictory;
                GameManager.Instance.Humanity.OnHumanityChanged -= HandleHumanityChanged;
            }
            if (ChapterManager.Instance != null)
            {
                ChapterManager.Instance.OnChapterStarted -= HandleChapterStarted;
                ChapterManager.Instance.OnObjectiveUpdated -= HandleObjectiveUpdated;
                ChapterManager.Instance.OnNarrationRequested -= HandleNarrationRequested;
            }
            if (ChoiceManager.Instance != null)
            {
                ChoiceManager.Instance.OnChoicePresented -= HandleChoicePresented;
                ChoiceManager.Instance.OnChoiceResolved -= HandleChoiceResolved;
            }
            eventsWired = false;
        }

        private void Update()
        {
            UpdateLiveHudValues();
            HandleKeyboardShortcuts();
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (mainMenuPanel != null && mainMenuPanel.activeSelf)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)
                {
                    if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
                }
                else if (kb.digit2Key.wasPressedThisFrame)
                {
                    if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(false);
                }
                return;
            }

            if ((gameOverPanel != null && gameOverPanel.activeSelf) || (victoryPanel != null && victoryPanel.activeSelf))
            {
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)
                {
                    if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
                }
                return;
            }

            if (narrationPanel != null && narrationPanel.activeSelf)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                {
                    AdvanceNarration();
                }
                return;
            }

            if (choicePanel != null && choicePanel.activeSelf)
            {
                if (kb.digit1Key.wasPressedThisFrame && choiceButtons.Count >= 1) choiceButtons[0].onClick.Invoke();
                else if (kb.digit2Key.wasPressedThisFrame && choiceButtons.Count >= 2) choiceButtons[1].onClick.Invoke();
                else if (kb.digit3Key.wasPressedThisFrame && choiceButtons.Count >= 3) choiceButtons[2].onClick.Invoke();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing && kb.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            SetPaused(!isPaused);
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
            if (pausePanel != null) pausePanel.SetActive(isPaused);
            Time.timeScale = isPaused ? 0f : 1f;
        }

        public void SetBossBar(string bossTitle, float current, float max, bool visible)
        {
            if (bossBarRoot == null) return;
            bossBarRoot.SetActive(visible);
            if (!visible) return;
            if (bossNameText != null) bossNameText.text = $"{bossTitle}  ({Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)})";
            if (bossHpFill != null) bossHpFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void UpdateLiveHudValues()
        {
            if (hudRoot == null || !hudRoot.activeSelf) return;

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null && knight.Health != null)
            {
                float ratio = knight.Health.NormalizedHealth;
                hpFill.fillAmount = ratio;
                hpText.text = $"CAN: {Mathf.CeilToInt(knight.Health.CurrentHealth)} / {Mathf.CeilToInt(knight.Health.MaxHealth)}";
            }

            if (GameManager.Instance != null)
            {
                HumanitySystem h = GameManager.Instance.Humanity;
                HumanityModifiers mods = h.GetModifiers();
                humanityFill.fillAmount = h.NormalizedHumanity;
                humanityFill.color = mods.VisorTint;
                humanityText.text = $"İNSANLIK: {Mathf.RoundToInt(h.CurrentHumanity)} / 100";
                humanityStageText.text = $"{mods.StageTitleTurkish}  |  {mods.StageDescriptionTurkish}";

                if (vignetteOverlay != null)
                {
                    float corruption = 1f - h.NormalizedHumanity;
                    float alpha = corruption > 0.25f ? Mathf.Lerp(0f, 0.26f, (corruption - 0.25f) / 0.75f) : 0f;
                    vignetteOverlay.color = new Color(0.55f, 0.04f, 0.08f, alpha);
                }
            }

            if (alliesCountText != null)
            {
                alliesCountText.text = $"Yoldaşlar: {SoldierAI2D.GetActiveAllyCount()}   |   ⚔ TEK CAN";
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            RefreshPanelsForState(state);
        }

        private void RefreshPanelsForState(GameState state)
        {
            if (state != GameState.Playing && isPaused)
            {
                SetPaused(false);
            }
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (hudRoot != null) hudRoot.SetActive(state == GameState.Playing || state == GameState.ChoiceActive || state == GameState.Cutscene || state == GameState.Prologue);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.PermadeathGameOver);
            if (victoryPanel != null) victoryPanel.SetActive(state == GameState.TragicVictoryEnding);
            if (choicePanel != null && state != GameState.ChoiceActive) choicePanel.SetActive(false);
            if (bossBarRoot != null && state != GameState.Playing && state != GameState.Cutscene && state != GameState.ChoiceActive)
            {
                bossBarRoot.SetActive(false);
            }
        }

        private void HandleHumanityChanged(float current, float max, HumanityStage stage)
        {
            UpdateLiveHudValues();
        }

        private void HandleChapterStarted(ChapterData chapter)
        {
            if (chapterBannerText != null && chapter != null)
            {
                chapterBannerText.text = $"{chapter.ChapterNumberLabel} – {chapter.Title}";
            }
        }

        private void HandleObjectiveUpdated(string text, bool isCompleted)
        {
            if (objectiveText != null)
            {
                objectiveText.text = text;
                objectiveText.color = isCompleted ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(0.86f, 0.88f, 0.92f, 1f);
            }
        }

        private void HandleNarrationRequested(string[] lines, Action onDone)
        {
            if (lines == null || lines.Length == 0)
            {
                onDone?.Invoke();
                return;
            }

            activeLines = lines;
            activeLineIndex = 0;
            narrationCompletedCallback = onDone;

            if (narrationPanel != null)
            {
                narrationPanel.SetActive(true);
                narrationText.text = activeLines[0];
            }
        }

        public void AdvanceNarration()
        {
            if (activeLines == null)
            {
                if (narrationPanel != null) narrationPanel.SetActive(false);
                return;
            }

            activeLineIndex++;
            if (activeLineIndex < activeLines.Length)
            {
                narrationText.text = activeLines[activeLineIndex];
            }
            else
            {
                if (narrationPanel != null) narrationPanel.SetActive(false);
                activeLines = null;
                Action cb = narrationCompletedCallback;
                narrationCompletedCallback = null;
                cb?.Invoke();
            }
        }

        private void HandleChoicePresented(ChoiceEventData choice)
        {
            if (choicePanel == null || choice == null) return;

            choicePanel.SetActive(true);
            choiceSpeakerText.text = choice.SpeakerName;
            choicePromptText.text = choice.PromptText;

            for (int i = choiceOptionsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(choiceOptionsContainer.GetChild(i).gameObject);
            }
            choiceButtons.Clear();

            for (int i = 0; i < choice.Options.Length; i++)
            {
                int index = i;
                ChoiceOption opt = choice.Options[i];
                Color btnColor = opt.IsCompassionate
                    ? new Color(0.16f, 0.28f, 0.38f, 0.96f)
                    : new Color(0.36f, 0.14f, 0.16f, 0.96f);

                Button btn = CreateButton(choiceOptionsContainer, $"[{index + 1}] {opt.OptionText}", new Vector2(680f, 52f), btnColor, () =>
                {
                    if (ChoiceManager.Instance != null)
                    {
                        ChoiceManager.Instance.SelectOption(index);
                    }
                });
                choiceButtons.Add(btn);
            }
        }

        private void HandleChoiceResolved(ChoiceOption chosen)
        {
            if (choicePanel != null)
            {
                choicePanel.SetActive(false);
            }
        }

        private void HandlePermadeath()
        {
            if (narrationPanel != null) narrationPanel.SetActive(false);
            if (choicePanel != null) choicePanel.SetActive(false);
            RefreshPanelsForState(GameState.PermadeathGameOver);

            if (gameOverSummaryText != null && GameManager.Instance != null)
            {
                HumanitySystem h = GameManager.Instance.Humanity;
                ChapterData ch = ChapterManager.Instance != null ? ChapterManager.Instance.CurrentChapter : null;
                string chLabel = ch != null ? $"{ch.ChapterNumberLabel} – {ch.Title}" : "Bilinmiyor";

                gameOverSummaryText.text =
                    $"Tek can kuralı gereği yolculuğun sona erdi.\n\n" +
                    $"Ulaşılan Bölüm: {chLabel}\n" +
                    $"Son İnsanlık Durumu: {h.GetModifiers().StageTitleTurkish} ({Mathf.RoundToInt(h.CurrentHumanity)}/100)\n" +
                    $"Alınan Yara Sayısı: {h.TotalWoundsTaken}";
            }
        }

        private void HandleTragicVictory()
        {
            if (narrationPanel != null) narrationPanel.SetActive(false);
            if (choicePanel != null) choicePanel.SetActive(false);
            RefreshPanelsForState(GameState.TragicVictoryEnding);

            if (victorySummaryText != null && GameManager.Instance != null)
            {
                HumanitySystem h = GameManager.Instance.Humanity;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Kötü Kral yenildi; fakat şövalye de son savaşta aldığı ölümcül yaraya yenik düşerek asker arkadaşlarının yanında gözlerini yumdu.\n");
                sb.AppendLine($"Nihai Ruh Hâli: {h.GetModifiers().StageTitleTurkish} ({Mathf.RoundToInt(h.CurrentHumanity)}/100)");
                sb.AppendLine($"Merhametli Seçimler: {h.CompassionChoices}   |   Acımasız Seçimler: {h.RuthlessChoices}");

                if (GameManager.Instance.RunChoiceLog.Count > 0)
                {
                    sb.AppendLine("\nYolculukta Yaptığın Seçimler:");
                    for (int i = 0; i < GameManager.Instance.RunChoiceLog.Count; i++)
                    {
                        ChoiceRecord rec = GameManager.Instance.RunChoiceLog[i];
                        sb.AppendLine($"• {rec.ChoiceTitle}: {rec.ChosenOptionText}");
                    }
                }

                sb.AppendLine("\n“İnsanı iyi veya kötü yapan tarafı değil, yaptığı seçimlerdir.”");
                victorySummaryText.text = sb.ToString();
            }
        }

        private void BuildUI()
        {
            if (uiBuilt) return;
            uiBuilt = true;

            GameObject canvasObj = new GameObject("KullerinYolu_Canvas");
            canvasObj.transform.SetParent(transform, false);
            rootCanvas = canvasObj.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildHud(canvasObj.transform);
            BuildMainMenu(canvasObj.transform);
            BuildNarrationPanel(canvasObj.transform);
            BuildChoicePanel(canvasObj.transform);
            BuildPausePanel(canvasObj.transform);
            BuildGameOverPanel(canvasObj.transform);
            BuildVictoryPanel(canvasObj.transform);
        }

        private void BuildHud(Transform parent)
        {
            hudRoot = new GameObject("HUD");
            hudRoot.transform.SetParent(parent, false);
            RectTransform hudRt = hudRoot.AddComponent<RectTransform>();
            StretchFull(hudRt);

            // Subtle atmospheric Humanity Vignette tint
            GameObject vigObj = new GameObject("HumanityVignette");
            vigObj.transform.SetParent(hudRoot.transform, false);
            StretchFull(vigObj.AddComponent<RectTransform>());
            vignetteOverlay = vigObj.AddComponent<Image>();
            vignetteOverlay.raycastTarget = false;
            vignetteOverlay.color = new Color(0.55f, 0.04f, 0.08f, 0f);

            // Top-Left Stats Panel
            RectTransform statsPanel = CreatePanel(hudRoot.transform, "StatsPanel", new Vector2(24f, -24f), new Vector2(460f, 148f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(0.05f, 0.06f, 0.09f, 0.82f));

            hpFill = CreateBar(statsPanel, new Vector2(18f, -18f), new Vector2(424f, 24f), new Color(0.78f, 0.18f, 0.22f, 1f), out hpText, "CAN: 120 / 120");
            humanityFill = CreateBar(statsPanel, new Vector2(18f, -52f), new Vector2(424f, 22f), new Color(0.45f, 0.82f, 1f, 1f), out humanityText, "İNSANLIK: 100 / 100");
            humanityStageText = CreateText(statsPanel, "Saf Şövalye", 15, FontStyle.Italic, new Vector2(18f, -84f), new Vector2(424f, 24f), TextAnchor.MiddleLeft, new Color(0.85f, 0.88f, 0.95f, 1f));
            alliesCountText = CreateText(statsPanel, "Yoldaşlar: 0   |   ⚔ TEK CAN", 16, FontStyle.Bold, new Vector2(18f, -112f), new Vector2(424f, 24f), TextAnchor.MiddleLeft, new Color(0.96f, 0.82f, 0.42f, 1f));

            // Top-Center Chapter & Objective
            RectTransform bannerPanel = CreatePanel(hudRoot.transform, "ChapterBanner", new Vector2(0f, -24f), new Vector2(640f, 84f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Color(0.05f, 0.06f, 0.09f, 0.80f));
            chapterBannerText = CreateText(bannerPanel, "PROLOG – Köy Baskını", 24, FontStyle.Bold, new Vector2(0f, -10f), new Vector2(610f, 34f), TextAnchor.MiddleCenter, new Color(0.98f, 0.84f, 0.46f, 1f));
            AlignTopCenter(chapterBannerText.rectTransform, new Vector2(0f, -8f), new Vector2(610f, 34f));
            objectiveText = CreateText(bannerPanel, "Görev yükleniyor...", 16, FontStyle.Normal, new Vector2(0f, -44f), new Vector2(610f, 30f), TextAnchor.MiddleCenter, new Color(0.88f, 0.90f, 0.94f, 1f));
            AlignTopCenter(objectiveText.rectTransform, new Vector2(0f, -44f), new Vector2(610f, 30f));

            // Bottom Controls Strip
            RectTransform ctrlPanel = CreatePanel(hudRoot.transform, "ControlsStrip", new Vector2(0f, 16f), new Vector2(1060f, 36f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Color(0.04f, 0.05f, 0.08f, 0.78f));
            Text ctrlText = CreateText(ctrlPanel, "[A/D] Hareket  |  [Space/W] Zıpla  |  [Sol Tık/J] Kombo Saldırı  |  [Sağ Tık/K] Savunma & Savuşturma  |  [Shift] Atılma  |  [Esc] Duraklat", 14, FontStyle.Normal, Vector2.zero, new Vector2(1040f, 32f), TextAnchor.MiddleCenter, new Color(0.84f, 0.86f, 0.90f, 0.94f));
            StretchFull(ctrlText.rectTransform);

            // Dedicated Boss Health Bar (Bölüm 5 & Bölüm 6)
            RectTransform bossPanel = CreatePanel(hudRoot.transform, "BossBarPanel", new Vector2(0f, -118f), new Vector2(680f, 44f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Color(0.06f, 0.03f, 0.04f, 0.88f));
            bossBarRoot = bossPanel.gameObject;
            bossHpFill = CreateBar(bossPanel, new Vector2(12f, -10f), new Vector2(656f, 24f), new Color(0.76f, 0.14f, 0.18f, 1f), out bossNameText, "BOSS");
            bossBarRoot.SetActive(false);
        }

        private void BuildMainMenu(Transform parent)
        {
            mainMenuPanel = CreateFullscreenOverlay(parent, "MainMenuPanel", new Color(0.04f, 0.04f, 0.06f, 0.96f));

            Sprite menuBg = PixelSpriteLibrary.GetChapterBackground(ChapterId.Prolog_KoyBaskini);
            if (menuBg != null)
            {
                GameObject bgImgObj = new GameObject("MenuBackdropArt");
                bgImgObj.transform.SetParent(mainMenuPanel.transform, false);
                RectTransform bgRt = bgImgObj.AddComponent<RectTransform>();
                StretchFull(bgRt);
                Image bgImg = bgImgObj.AddComponent<Image>();
                bgImg.sprite = menuBg;
                bgImg.preserveAspect = false;
                bgImg.color = new Color(0.45f, 0.36f, 0.38f, 0.85f);
            }

            RectTransform card = CreatePanel(mainMenuPanel.transform, "MenuCard", Vector2.zero, new Vector2(760f, 430f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.06f, 0.06f, 0.09f, 0.90f));

            Text title = CreateText(card, "⚔️ KÜLLERİN YOLU", 46, FontStyle.Bold, Vector2.zero, new Vector2(700f, 70f), TextAnchor.MiddleCenter, new Color(0.96f, 0.78f, 0.38f, 1f));
            AlignTopCenter(title.rectTransform, new Vector2(0f, -38f), new Vector2(700f, 70f));

            Text sub = CreateText(card, "Tek Can • Aldığın Her Yara İnsanlığını Eksiltir\n\"İnsanı iyi veya kötü yapan tarafı değil, yaptığı seçimlerdir.\"", 20, FontStyle.Italic, Vector2.zero, new Vector2(680f, 72f), TextAnchor.MiddleCenter, new Color(0.84f, 0.86f, 0.90f, 1f));
            AlignTopCenter(sub.rectTransform, new Vector2(0f, -120f), new Vector2(680f, 72f));

            GameObject btnHolder = new GameObject("Buttons");
            btnHolder.transform.SetParent(card, false);
            RectTransform holderRt = btnHolder.AddComponent<RectTransform>();
            holderRt.anchorMin = new Vector2(0.5f, 0f);
            holderRt.anchorMax = new Vector2(0.5f, 0f);
            holderRt.pivot = new Vector2(0.5f, 0f);
            holderRt.anchoredPosition = new Vector2(0f, 48f);
            holderRt.sizeDelta = new Vector2(420f, 150f);

            VerticalLayoutGroup vlg = btnHolder.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            CreateButton(btnHolder.transform, "Yolculuğa Başla (Prolog) [Enter / 1]", new Vector2(440f, 56f), new Color(0.55f, 0.17f, 0.17f, 1f), () =>
            {
                if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
            });

            CreateButton(btnHolder.transform, "Bölüm 1'den Başla (Sessiz Sabah) [2]", new Vector2(440f, 48f), new Color(0.18f, 0.24f, 0.34f, 1f), () =>
            {
                if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(false);
            });
        }

        private void BuildNarrationPanel(Transform parent)
        {
            narrationPanel = new GameObject("NarrationPanel");
            narrationPanel.transform.SetParent(parent, false);
            RectTransform rt = narrationPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 68f);
            rt.sizeDelta = new Vector2(1020f, 175f);

            Image bg = narrationPanel.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.07f, 0.94f);

            narrationText = CreateText(rt, "", 22, FontStyle.Normal, Vector2.zero, new Vector2(960f, 100f), TextAnchor.MiddleCenter, new Color(0.94f, 0.94f, 0.96f, 1f));
            AlignTopCenter(narrationText.rectTransform, new Vector2(0f, -18f), new Vector2(960f, 100f));

            Button contBtn = CreateButton(rt, "Devam Et [Space / E]", new Vector2(240f, 38f), new Color(0.24f, 0.26f, 0.34f, 1f), AdvanceNarration);
            RectTransform btnRt = contBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 14f);

            narrationPanel.SetActive(false);
        }

        private void BuildChoicePanel(Transform parent)
        {
            choicePanel = CreateFullscreenOverlay(parent, "ChoicePanel", new Color(0.02f, 0.02f, 0.04f, 0.78f));
            RectTransform card = CreatePanel(choicePanel.transform, "ChoiceCard", Vector2.zero, new Vector2(780f, 400f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.08f, 0.09f, 0.12f, 0.98f));

            choiceSpeakerText = CreateText(card, "Konuşmacı", 24, FontStyle.Bold, Vector2.zero, new Vector2(720f, 36f), TextAnchor.MiddleCenter, new Color(0.96f, 0.80f, 0.42f, 1f));
            AlignTopCenter(choiceSpeakerText.rectTransform, new Vector2(0f, -24f), new Vector2(720f, 36f));

            choicePromptText = CreateText(card, "Seçim metni...", 20, FontStyle.Normal, Vector2.zero, new Vector2(710f, 110f), TextAnchor.MiddleCenter, new Color(0.92f, 0.93f, 0.96f, 1f));
            AlignTopCenter(choicePromptText.rectTransform, new Vector2(0f, -72f), new Vector2(710f, 110f));

            GameObject container = new GameObject("Options");
            container.transform.SetParent(card, false);
            RectTransform contRt = container.AddComponent<RectTransform>();
            contRt.anchorMin = new Vector2(0.5f, 0f);
            contRt.anchorMax = new Vector2(0.5f, 0f);
            contRt.pivot = new Vector2(0.5f, 0f);
            contRt.anchoredPosition = new Vector2(0f, 34f);
            contRt.sizeDelta = new Vector2(700f, 150f);

            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            choiceOptionsContainer = container.transform;
            choicePanel.SetActive(false);
        }

        private void BuildPausePanel(Transform parent)
        {
            pausePanel = CreateFullscreenOverlay(parent, "PausePanel", new Color(0.02f, 0.02f, 0.04f, 0.82f));
            RectTransform card = CreatePanel(pausePanel.transform, "PauseCard", Vector2.zero, new Vector2(460f, 310f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.08f, 0.08f, 0.12f, 0.98f));

            Text title = CreateText(card, "OYUN DURAKLATILDI", 30, FontStyle.Bold, Vector2.zero, new Vector2(420f, 46f), TextAnchor.MiddleCenter, new Color(0.96f, 0.80f, 0.42f, 1f));
            AlignTopCenter(title.rectTransform, new Vector2(0f, -24f), new Vector2(420f, 46f));

            GameObject holder = new GameObject("Buttons");
            holder.transform.SetParent(card, false);
            RectTransform hRt = holder.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 30f);
            hRt.sizeDelta = new Vector2(360f, 185f);

            VerticalLayoutGroup vlg = holder.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            CreateButton(holder.transform, "Devam Et [Esc]", new Vector2(340f, 46f), new Color(0.20f, 0.30f, 0.40f, 1f), () => SetPaused(false));
            CreateButton(holder.transform, "Baştan Başla (Prolog)", new Vector2(340f, 44f), new Color(0.45f, 0.17f, 0.17f, 1f), () =>
            {
                SetPaused(false);
                if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
            });
            CreateButton(holder.transform, "Ana Menü", new Vector2(340f, 44f), new Color(0.18f, 0.19f, 0.24f, 1f), () =>
            {
                SetPaused(false);
                if (GameManager.Instance != null) GameManager.Instance.SetGameState(GameState.MainMenu);
            });

            pausePanel.SetActive(false);
        }

        private void BuildGameOverPanel(Transform parent)
        {
            gameOverPanel = CreateFullscreenOverlay(parent, "GameOverPanel", new Color(0.07f, 0.02f, 0.02f, 0.94f));
            RectTransform card = CreatePanel(gameOverPanel.transform, "GameOverCard", Vector2.zero, new Vector2(720f, 390f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.11f, 0.05f, 0.06f, 0.98f));

            Text title = CreateText(card, "TEK CANIN SONA ERDİ", 38, FontStyle.Bold, Vector2.zero, new Vector2(660f, 54f), TextAnchor.MiddleCenter, new Color(0.95f, 0.30f, 0.30f, 1f));
            AlignTopCenter(title.rectTransform, new Vector2(0f, -34f), new Vector2(660f, 54f));

            gameOverSummaryText = CreateText(card, "", 20, FontStyle.Normal, Vector2.zero, new Vector2(640f, 160f), TextAnchor.MiddleCenter, new Color(0.90f, 0.88f, 0.88f, 1f));
            AlignTopCenter(gameOverSummaryText.rectTransform, new Vector2(0f, -106f), new Vector2(640f, 160f));

            Button retryBtn = CreateButton(card, "Yeni Yolculuğa Başla (Baştan)", new Vector2(360f, 54f), new Color(0.45f, 0.16f, 0.16f, 1f), () =>
            {
                if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
            });
            RectTransform retryRt = retryBtn.GetComponent<RectTransform>();
            retryRt.anchorMin = new Vector2(0.5f, 0f);
            retryRt.anchorMax = new Vector2(0.5f, 0f);
            retryRt.pivot = new Vector2(0.5f, 0f);
            retryRt.anchoredPosition = new Vector2(0f, 36f);

            gameOverPanel.SetActive(false);
        }

        private void BuildVictoryPanel(Transform parent)
        {
            victoryPanel = CreateFullscreenOverlay(parent, "VictoryPanel", new Color(0.03f, 0.03f, 0.05f, 0.96f));
            RectTransform card = CreatePanel(victoryPanel.transform, "VictoryCard", Vector2.zero, new Vector2(880f, 560f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.08f, 0.08f, 0.12f, 0.98f));

            Text title = CreateText(card, "KÜLLERİN ÜZERİNDE SON NEFES", 36, FontStyle.Bold, Vector2.zero, new Vector2(800f, 54f), TextAnchor.MiddleCenter, new Color(0.96f, 0.82f, 0.44f, 1f));
            AlignTopCenter(title.rectTransform, new Vector2(0f, -28f), new Vector2(800f, 54f));

            victorySummaryText = CreateText(card, "", 19, FontStyle.Normal, Vector2.zero, new Vector2(800f, 350f), TextAnchor.UpperCenter, new Color(0.90f, 0.91f, 0.94f, 1f));
            AlignTopCenter(victorySummaryText.rectTransform, new Vector2(0f, -96f), new Vector2(800f, 350f));

            Button replayBtn = CreateButton(card, "Tekrar Oyna", new Vector2(280f, 52f), new Color(0.22f, 0.28f, 0.38f, 1f), () =>
            {
                if (ChapterManager.Instance != null) ChapterManager.Instance.StartCampaign(true);
            });
            RectTransform replayRt = replayBtn.GetComponent<RectTransform>();
            replayRt.anchorMin = new Vector2(0.5f, 0f);
            replayRt.anchorMax = new Vector2(0.5f, 0f);
            replayRt.pivot = new Vector2(0.5f, 0f);
            replayRt.anchoredPosition = new Vector2(0f, 28f);

            victoryPanel.SetActive(false);
        }

        private GameObject CreateFullscreenOverlay(Transform parent, string name, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchFull(rt);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private Image CreateBar(Transform parent, Vector2 topLeftOffset, Vector2 size, Color fillColor, out Text label, string initialText)
        {
            GameObject bgObj = new GameObject("BarBG");
            bgObj.transform.SetParent(parent, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 1f);
            bgRt.anchorMax = new Vector2(0f, 1f);
            bgRt.pivot = new Vector2(0f, 1f);
            bgRt.anchoredPosition = topLeftOffset;
            bgRt.sizeDelta = size;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.14f, 0.14f, 0.18f, 1f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(bgObj.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            StretchFull(fillRt);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = fillColor;

            // Assign a solid white sprite so Image.Type.Filled renders properly!
            fillImg.sprite = Core.ProceduralSpriteFactory.GetRectSprite();

            label = CreateText(bgObj.transform, initialText, 14, FontStyle.Bold, Vector2.zero, size, TextAnchor.MiddleCenter, Color.white);
            StretchFull(label.rectTransform);
            return fillImg;
        }

        private Text CreateText(Transform parent, string content, int fontSize, FontStyle style, Vector2 topLeftOffset, Vector2 size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            Text t = go.AddComponent<Text>();
            t.font = uiFont;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.text = content;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        private Button CreateButton(Transform parent, string label, Vector2 size, Color bgColor, Action onClick)
        {
            GameObject go = new GameObject("Button_" + label);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = colors;
            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }

            Text t = CreateText(go.transform, label, 18, FontStyle.Bold, Vector2.zero, size, TextAnchor.MiddleCenter, Color.white);
            StretchFull(t.rectTransform);
            return btn;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AlignTopCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
