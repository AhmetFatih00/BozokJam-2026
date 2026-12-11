using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Soldiers
{
    [CreateAssetMenu(fileName = "SoldierData", menuName = "Küllerin Yolu/Soldier Data")]
    public class SoldierData : ScriptableObject
    {
        public string SoldierName = "Muhafız Asker";
        public SoldierBehaviorState InitialState = SoldierBehaviorState.Neutral;

        [Range(0f, 1f)] public float BaseLoyalty = 0.55f;
        [Range(0f, 1f)] public float BaseCourage = 0.50f;
        public float MaxHealth = 70f;
        public float MoveSpeed = 4.4f;
        public float AttackDamage = 14f;

        [Header("Dialogue Callouts")]
        public string JoinLine = "Kılıcım seninle, komutanım!";
        public string FleeLine = "Bu savaşı kazanamayız... Affet!";
        public string BetrayLine = "Kral bizi bağışlayacak! Bize engel olamazsın!";
        public string SacrificeLine = "Sen geç! Onları burada ben oyalayacağım!";

        public static SoldierData CreateRuntimePreset(
            string soldierName,
            SoldierBehaviorState initialState,
            float loyalty,
            float courage,
            float maxHealth = 70f,
            float damage = 14f)
        {
            SoldierData data = CreateInstance<SoldierData>();
            data.SoldierName = soldierName;
            data.InitialState = initialState;
            data.BaseLoyalty = loyalty;
            data.BaseCourage = courage;
            data.MaxHealth = maxHealth;
            data.AttackDamage = damage;
            return data;
        }
    }
}
