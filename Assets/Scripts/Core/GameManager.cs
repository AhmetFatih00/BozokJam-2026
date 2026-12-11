using System;
using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Choices;

namespace KullerinYolu.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Campaign Rules")]
        [SerializeField] private bool singleLifeEnabled = true;
        [SerializeField] private GameState currentState = GameState.MainMenu;
        [SerializeField] private HumanitySystem humanity = new HumanitySystem();

        private readonly List<ChoiceRecord> runChoiceLog = new List<ChoiceRecord>();

        public bool SingleLifeEnabled => singleLifeEnabled;
        public GameState CurrentState => currentState;
        public HumanitySystem Humanity => humanity;
        public IReadOnlyList<ChoiceRecord> RunChoiceLog => runChoiceLog;

        public ChapterId HighestChapterReached { get; private set; } = ChapterId.Prolog_KoyBaskini;

        public event Action<GameState> OnGameStateChanged;
        public event Action OnPermadeathTriggered;
        public event Action OnTragicVictoryTriggered;
        public event Action OnRunRestarted;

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

        public void SetGameState(GameState newState)
        {
            if (currentState == newState)
            {
                return;
            }

            currentState = newState;
            OnGameStateChanged?.Invoke(currentState);
        }

        public void RegisterChapterReached(ChapterId chapterId)
        {
            if ((int)chapterId > (int)HighestChapterReached)
            {
                HighestChapterReached = chapterId;
            }
        }

        public void RecordChoice(ChoiceRecord record)
        {
            runChoiceLog.Add(record);
        }

        public void HandleKnightDeath()
        {
            if (currentState == GameState.PermadeathGameOver || currentState == GameState.TragicVictoryEnding)
            {
                return;
            }

            if (singleLifeEnabled)
            {
                SetGameState(GameState.PermadeathGameOver);
                OnPermadeathTriggered?.Invoke();
            }
        }

        public void TriggerTragicVictory()
        {
            if (currentState == GameState.PermadeathGameOver)
            {
                return;
            }

            SetGameState(GameState.TragicVictoryEnding);
            OnTragicVictoryTriggered?.Invoke();
        }

        public void ResetRunState()
        {
            humanity.Reset();
            runChoiceLog.Clear();
            HighestChapterReached = ChapterId.Prolog_KoyBaskini;
            OnRunRestarted?.Invoke();
        }
    }
}
