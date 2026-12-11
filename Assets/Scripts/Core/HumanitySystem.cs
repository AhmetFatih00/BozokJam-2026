using System;
using UnityEngine;

namespace KullerinYolu.Core
{
    [Serializable]
    public struct HumanityModifiers
    {
        public float DamageMultiplier;
        public float MoveSpeedMultiplier;
        public float BlockDamageReduction;
        public float SoldierTrustBias;
        public Color ArmorTint;
        public Color VisorTint;
        public Color SlashTint;
        public string StageTitleTurkish;
        public string StageDescriptionTurkish;
    }

    [Serializable]
    public class HumanitySystem
    {
        public const float MaxHumanity = 100f;

        [SerializeField] private float currentHumanity = MaxHumanity;
        [SerializeField] private int totalWoundsTaken;
        [SerializeField] private int compassionChoices;
        [SerializeField] private int ruthlessChoices;

        public float CurrentHumanity => currentHumanity;
        public float NormalizedHumanity => Mathf.Clamp01(currentHumanity / MaxHumanity);
        public int TotalWoundsTaken => totalWoundsTaken;
        public int CompassionChoices => compassionChoices;
        public int RuthlessChoices => ruthlessChoices;
        public HumanityStage CurrentStage => EvaluateStage(currentHumanity);

        public event Action<float, float, HumanityStage> OnHumanityChanged;
        public event Action<HumanityStage, HumanityStage> OnStageChanged;

        public void Reset()
        {
            HumanityStage prev = CurrentStage;
            currentHumanity = MaxHumanity;
            totalWoundsTaken = 0;
            compassionChoices = 0;
            ruthlessChoices = 0;

            if (prev != CurrentStage)
            {
                OnStageChanged?.Invoke(prev, CurrentStage);
            }
            OnHumanityChanged?.Invoke(currentHumanity, MaxHumanity, CurrentStage);
        }

        public void ApplyWound(float humanityLoss)
        {
            if (humanityLoss <= 0f)
            {
                humanityLoss = 5f;
            }

            totalWoundsTaken++;
            ModifyHumanity(-humanityLoss);
        }

        public void ApplyChoiceDelta(float humanityDelta, bool isCompassionate)
        {
            if (isCompassionate)
            {
                compassionChoices++;
            }
            else
            {
                ruthlessChoices++;
            }

            ModifyHumanity(humanityDelta);
        }

        private void ModifyHumanity(float delta)
        {
            HumanityStage oldStage = CurrentStage;
            currentHumanity = Mathf.Clamp(currentHumanity + delta, 0f, MaxHumanity);
            HumanityStage newStage = CurrentStage;

            if (oldStage != newStage)
            {
                OnStageChanged?.Invoke(oldStage, newStage);
            }

            OnHumanityChanged?.Invoke(currentHumanity, MaxHumanity, newStage);
        }

        public static HumanityStage EvaluateStage(float humanity)
        {
            if (humanity >= 75f) return HumanityStage.Pure;
            if (humanity >= 50f) return HumanityStage.Scarred;
            if (humanity >= 25f) return HumanityStage.Ashen;
            return HumanityStage.Hollow;
        }

        public HumanityModifiers GetModifiers()
        {
            switch (CurrentStage)
            {
                case HumanityStage.Pure:
                    return new HumanityModifiers
                    {
                        DamageMultiplier = 1.00f,
                        MoveSpeedMultiplier = 1.00f,
                        BlockDamageReduction = 0.75f,
                        SoldierTrustBias = 0.25f,
                        ArmorTint = new Color(0.76f, 0.85f, 0.96f, 1f),
                        VisorTint = new Color(0.55f, 0.85f, 1f, 1f),
                        SlashTint = new Color(0.88f, 0.94f, 1f, 0.95f),
                        StageTitleTurkish = "Saf Şövalye",
                        StageDescriptionTurkish = "Vicdanın berrak. Askerler gözlerindeki umudu görüyor."
                    };

                case HumanityStage.Scarred:
                    return new HumanityModifiers
                    {
                        DamageMultiplier = 1.12f,
                        MoveSpeedMultiplier = 1.04f,
                        BlockDamageReduction = 0.60f,
                        SoldierTrustBias = 0.00f,
                        ArmorTint = new Color(0.62f, 0.63f, 0.66f, 1f),
                        VisorTint = new Color(0.95f, 0.78f, 0.45f, 1f),
                        SlashTint = new Color(1f, 0.75f, 0.48f, 0.95f),
                        StageTitleTurkish = "Yaralı Ruh",
                        StageDescriptionTurkish = "Aldığın yaralar zırhına değil, ruhuna kazınıyor."
                    };

                case HumanityStage.Ashen:
                    return new HumanityModifiers
                    {
                        DamageMultiplier = 1.28f,
                        MoveSpeedMultiplier = 1.12f,
                        BlockDamageReduction = 0.35f,
                        SoldierTrustBias = -0.25f,
                        ArmorTint = new Color(0.42f, 0.27f, 0.27f, 1f),
                        VisorTint = new Color(1f, 0.42f, 0.22f, 1f),
                        SlashTint = new Color(0.95f, 0.38f, 0.18f, 0.95f),
                        StageTitleTurkish = "Kül Kalpli",
                        StageDescriptionTurkish = "Savunmayı bırakıp öfkeyle saldırıyorsun. Yoldaşların ürperiyor."
                    };

                case HumanityStage.Hollow:
                default:
                    return new HumanityModifiers
                    {
                        DamageMultiplier = 1.45f,
                        MoveSpeedMultiplier = 1.20f,
                        BlockDamageReduction = 0.15f,
                        SoldierTrustBias = -0.50f,
                        ArmorTint = new Color(0.20f, 0.12f, 0.14f, 1f),
                        VisorTint = new Color(0.95f, 0.12f, 0.16f, 1f),
                        SlashTint = new Color(0.82f, 0.08f, 0.14f, 0.98f),
                        StageTitleTurkish = "İnsanlıktan Kopmuş",
                        StageDescriptionTurkish = "Kral'dan farkın kalmıyor. Vuruşların ölümcül ama kalbin kül."
                    };
            }
        }
    }
}
