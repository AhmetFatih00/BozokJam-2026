using System;
using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Audio;
using KullerinYolu.Core;
using KullerinYolu.Player;
using KullerinYolu.Soldiers;
using KullerinYolu.UI;

namespace KullerinYolu.Choices
{
    public class ChoiceManager : MonoBehaviour
    {
        public static ChoiceManager Instance { get; private set; }

        [SerializeField] private List<ChoiceEventData> configuredChoices = new List<ChoiceEventData>();

        private ChoiceEventData activeChoice;
        private Action onChoiceCompleted;
        private ChapterId activeChapter = ChapterId.Bolum1_SessizSabah;

        public bool IsChoiceActive => activeChoice != null;

        public event Action<ChoiceEventData> OnChoicePresented;
        public event Action<ChoiceOption> OnChoiceResolved;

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

        public void SetConfiguredChoices(List<ChoiceEventData> choices)
        {
            if (choices != null && choices.Count > 0)
            {
                configuredChoices = choices;
            }
        }

        public ChoiceEventData GetChoiceById(string choiceId)
        {
            if (configuredChoices == null || configuredChoices.Count == 0)
            {
                configuredChoices = ChoiceCatalog.CreateDefaultChoices();
            }

            for (int i = 0; i < configuredChoices.Count; i++)
            {
                if (configuredChoices[i] != null && configuredChoices[i].ChoiceId == choiceId)
                {
                    return configuredChoices[i];
                }
            }
            return null;
        }

        public void PresentChoice(ChoiceEventData choiceData, ChapterId chapterId, Action onCompleted = null)
        {
            if (choiceData == null || choiceData.Options == null || choiceData.Options.Length == 0)
            {
                onCompleted?.Invoke();
                return;
            }

            activeChoice = choiceData;
            activeChapter = chapterId;
            onChoiceCompleted = onCompleted;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.ChoiceActive);
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlayChoice();
            OnChoicePresented?.Invoke(choiceData);
        }

        public void SelectOption(int optionIndex)
        {
            if (activeChoice == null || activeChoice.Options == null) return;
            if (optionIndex < 0 || optionIndex >= activeChoice.Options.Length) return;

            ChoiceOption chosen = activeChoice.Options[optionIndex];

            if (GameManager.Instance != null)
            {
                GameManager.Instance.Humanity.ApplyChoiceDelta(chosen.HumanityDelta, chosen.IsCompassionate);
                GameManager.Instance.RecordChoice(new ChoiceRecord
                {
                    Chapter = activeChapter,
                    ChoiceTitle = activeChoice.SpeakerName,
                    ChosenOptionText = chosen.OptionText,
                    IsCompassionate = chosen.IsCompassionate,
                    HumanityDelta = chosen.HumanityDelta
                });
            }

            KnightController2D knight = FindAnyObjectByType<KnightController2D>();
            if (knight != null && chosen.HealAmount > 0f)
            {
                knight.Health.Heal(chosen.HealAmount);
            }

            ApplySoldierEffect(chosen.SoldierEffect, knight);

            if (knight != null && !string.IsNullOrEmpty(chosen.ResultNarration))
            {
                Color c = chosen.IsCompassionate ? new Color(0.55f, 0.9f, 1f, 1f) : new Color(1f, 0.45f, 0.35f, 1f);
                FloatingText2D.Spawn(knight.transform.position + Vector3.up * 3.1f, chosen.ResultNarration, c, 2.5f);
            }

            ChoiceEventData resolved = activeChoice;
            Action callback = onChoiceCompleted;
            activeChoice = null;
            onChoiceCompleted = null;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameState(GameState.Playing);
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlayChoice();
            OnChoiceResolved?.Invoke(chosen);
            callback?.Invoke();
        }

        private void ApplySoldierEffect(ChoiceSoldierEffect effect, KnightController2D knight)
        {
            if (effect == ChoiceSoldierEffect.None) return;

            SoldierAI2D[] soldiers = FindObjectsByType<SoldierAI2D>();
            for (int i = 0; i < soldiers.Length; i++)
            {
                SoldierAI2D s = soldiers[i];
                if (s == null || !s.IsAlive) continue;

                switch (effect)
                {
                    case ChoiceSoldierEffect.RallyNearby:
                        if (s.CurrentState == SoldierBehaviorState.Neutral || s.CurrentState == SoldierBehaviorState.Fleeing)
                        {
                            s.ForceRally();
                        }
                        break;

                    case ChoiceSoldierEffect.TriggerSacrifice:
                        if (s.CurrentState == SoldierBehaviorState.Neutral || s.CurrentState == SoldierBehaviorState.Ally)
                        {
                            s.ForceSacrifice();
                            return; // One hero steps forward to hold the line
                        }
                        break;

                    case ChoiceSoldierEffect.ProvokeBetrayal:
                        if (s.CurrentState == SoldierBehaviorState.Neutral)
                        {
                            s.ForceBetray();
                        }
                        break;
                }
            }
        }
    }
}
