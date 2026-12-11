using System;
using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Choices
{
    [Serializable]
    public class ChoiceOption
    {
        public string OptionText;
        [TextArea(2, 4)] public string ResultNarration;
        public float HumanityDelta;
        public bool IsCompassionate;
        public ChoiceSoldierEffect SoldierEffect = ChoiceSoldierEffect.None;
        public float HealAmount;
    }

    [CreateAssetMenu(fileName = "ChoiceEvent", menuName = "Küllerin Yolu/Choice Event")]
    public class ChoiceEventData : ScriptableObject
    {
        public string ChoiceId;
        public string SpeakerName;
        [TextArea(2, 4)] public string PromptText;
        public ChoiceOption[] Options;
    }

    [Serializable]
    public struct ChoiceRecord
    {
        public ChapterId Chapter;
        public string ChoiceTitle;
        public string ChosenOptionText;
        public bool IsCompassionate;
        public float HumanityDelta;
    }

    public static class ChoiceCatalog
    {
        public static List<ChoiceEventData> CreateDefaultChoices()
        {
            List<ChoiceEventData> list = new List<ChoiceEventData>();

            // Chapter 1: Wounded royal scout
            ChoiceEventData ch1 = ScriptableObject.CreateInstance<ChoiceEventData>();
            ch1.ChoiceId = "ch1_wounded_scout";
            ch1.SpeakerName = "Yaralı Kraliyet Gözcüsü";
            ch1.PromptText = "Çalılıkların arasında silahını düşürmüş genç bir düşman gözcüsü yatıyor. Gözlerinde korku var: \"Emre uymak zorundaydım...\"";
            ch1.Options = new ChoiceOption[]
            {
                new ChoiceOption
                {
                    OptionText = "Yarasını sar ve serbest bırak (+10 İnsanlık, +15 Can)",
                    ResultNarration = "Gözcü şaşkınlıkla başını eğdi: \"Belki de kralın anlattığı canavar değilmişsin...\"",
                    HumanityDelta = 10f,
                    IsCompassionate = true,
                    SoldierEffect = ChoiceSoldierEffect.SpareEnemy,
                    HealAmount = 15f
                },
                new ChoiceOption
                {
                    OptionText = "Köyün intikamı için sessizce sustur (-15 İnsanlık)",
                    ResultNarration = "Kılıcın kana bulandı. Köyün çığlıkları kulaklarından silinmedi, aksine ağırlaştı.",
                    HumanityDelta = -15f,
                    IsCompassionate = false,
                    SoldierEffect = ChoiceSoldierEffect.None,
                    HealAmount = 0f
                }
            };
            list.Add(ch1);

            // Chapter 2: Lost uniformed soldiers
            ChoiceEventData ch2 = ScriptableObject.CreateInstance<ChoiceEventData>();
            ch2.ChoiceId = "ch2_lost_soldiers";
            ch2.SpeakerName = "Kayıp Birlik Askerleri";
            ch2.PromptText = "Seninle aynı üniformayı taşıyan bitkin askerler titriyor. \"Kralın ordusu çok büyük, geri dönsek daha iyi olmaz mı?\"";
            ch2.Options = new ChoiceOption[]
            {
                new ChoiceOption
                {
                    OptionText = "\"Korkmakta haklısınız ama birlikte direnebiliriz.\" (+10 İnsanlık, Askerleri Topla)",
                    ResultNarration = "Sözlerin soğuk sabahı ısıttı. Kararsız askerler kılıçlarını yeniden kavradı.",
                    HumanityDelta = 10f,
                    IsCompassionate = true,
                    SoldierEffect = ChoiceSoldierEffect.RallyNearby,
                    HealAmount = 10f
                },
                new ChoiceOption
                {
                    OptionText = "\"Korkaklar gölgemde durmasın, çekilin yolumdan!\" (-14 İnsanlık)",
                    ResultNarration = "Sert bakışların karşısında askerler geri çekildi. Yalnızlığın bir zırh gibi üstüne çöktü.",
                    HumanityDelta = -14f,
                    IsCompassionate = false,
                    SoldierEffect = ChoiceSoldierEffect.None,
                    HealAmount = 0f
                }
            };
            list.Add(ch2);

            // Chapter 3: Betrayal by former comrade
            ChoiceEventData ch3 = ScriptableObject.CreateInstance<ChoiceEventData>();
            ch3.ChoiceId = "ch3_betrayal";
            ch3.SpeakerName = "Eski Yoldaş — Demir";
            ch3.PromptText = "Bir zamanlar omuz omuza savaştığın askerler Kral'ın sancağına geçmiş: \"Hayatta kalmak için taraf değiştirdik! Sen de pes et!\"";
            ch3.Options = new ChoiceOption[]
            {
                new ChoiceOption
                {
                    OptionText = "\"Sizi buna zorlayan korkuyu anlıyorum, ama ben köyümüzü satmam.\" (+8 İnsanlık)",
                    ResultNarration = "Sesindeki acı, hainlerin bile bir an tereddüt etmesine yol açtı. Kılıçlar çekildi.",
                    HumanityDelta = 8f,
                    IsCompassionate = true,
                    SoldierEffect = ChoiceSoldierEffect.None,
                    HealAmount = 0f
                },
                new ChoiceOption
                {
                    OptionText = "\"Hainlere merhamet yok! Hepiniz küle döneceksiniz!\" (-16 İnsanlık)",
                    ResultNarration = "Öfken insanlığını biraz daha kemirdi. Kılıcın artık kurtarmak için değil, yok etmek için kalkıyor.",
                    HumanityDelta = -16f,
                    IsCompassionate = false,
                    SoldierEffect = ChoiceSoldierEffect.ProvokeBetrayal,
                    HealAmount = 0f
                }
            };
            list.Add(ch3);

            // Chapter 4: Sacrifice
            ChoiceEventData ch4 = ScriptableObject.CreateInstance<ChoiceEventData>();
            ch4.ChoiceId = "ch4_sacrifice";
            ch4.SpeakerName = "Kıdemli Asker — Kaan";
            ch4.PromptText = "Kralın akıncıları geçidi kuşattı! Kaan öne atılıyor: \"Komutanım, saraya ulaşmalısın. Geçidi ben tutacağım, ilerle!\"";
            ch4.Options = new ChoiceOption[]
            {
                new ChoiceOption
                {
                    OptionText = "\"Adın ve fedakârlığın asla unutulmayacak, yoldaşım.\" (+12 İnsanlık, +20 Can)",
                    ResultNarration = "Kaan gülümseyerek kalkanını kaldırdı ve düşman hattının üzerine yürüdü.",
                    HumanityDelta = 12f,
                    IsCompassionate = true,
                    SoldierEffect = ChoiceSoldierEffect.TriggerSacrifice,
                    HealAmount = 20f
                },
                new ChoiceOption
                {
                    OptionText = "\"Zaman kaybetme, geçidi tut ki ben Kral'ı alayım.\" (-15 İnsanlık)",
                    ResultNarration = "Yoldaşının bakışlarındaki hayal kırıklığını görmezden gelip ileri atıldın.",
                    HumanityDelta = -15f,
                    IsCompassionate = false,
                    SoldierEffect = ChoiceSoldierEffect.TriggerSacrifice,
                    HealAmount = 0f
                }
            };
            list.Add(ch4);

            return list;
        }
    }
}
