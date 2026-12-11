using System.Collections.Generic;
using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Chapters
{
    public static class ChapterCatalog
    {
        public static List<ChapterData> CreateDefaultChapters()
        {
            List<ChapterData> chapters = new List<ChapterData>();

            // Prolog – Köy Baskını
            ChapterData prolog = ScriptableObject.CreateInstance<ChapterData>();
            prolog.Id = ChapterId.Prolog_KoyBaskini;
            prolog.ChapterNumberLabel = "PROLOG";
            prolog.Title = "Köy Baskını";
            prolog.Subtitle = "Alevlerin arasında başlayan gece";
            prolog.ObjectiveText = "Köyü savun ve Kral'ın akıncılarını durdur.";
            prolog.ChoiceId = string.Empty;
            prolog.OpeningLines = new string[]
            {
                "Gece yarısı, Kral'ın demir botları huzurlu köyün taşlarını ezdi.",
                "Evler tutuştu; şövalye ve silah arkadaşları son nefeslerine kadar köyü savundu.",
                "Ama karanlık kalabalıktı... Ve tepeden yankılanan bir kahkaha geceyi yırttı."
            };
            prolog.ClosingLines = new string[]
            {
                "Köy düşerken, Kral küllerin üzerinde kahkahalarla atını geri çevirdi.",
                "Dostlarının çoğu artık nefes almıyordu. Ama şafak hâlâ doğacaktı..."
            };
            prolog.SkyTopColor = new Color(0.18f, 0.07f, 0.07f, 1f);
            prolog.GroundTint = new Color(0.24f, 0.16f, 0.14f, 1f);
            prolog.ArenaLength = 28f;
            prolog.EnemyCount = 3;
            prolog.IsPrologue = true;
            chapters.Add(prolog);

            // Bölüm 1 – Sessiz Sabah
            ChapterData b1 = ScriptableObject.CreateInstance<ChapterData>();
            b1.Id = ChapterId.Bolum1_SessizSabah;
            b1.ChapterNumberLabel = "BÖLÜM 1";
            b1.Title = "Sessiz Sabah";
            b1.Subtitle = "Küllerin ardından yola çıkış";
            b1.ObjectiveText = "Keşif birliğini aş ve doğudaki geçide ulaş.";
            b1.ChoiceId = "ch1_wounded_scout";
            b1.OpeningLines = new string[]
            {
                "Ertesi sabah dumanlar arasından ağır bir sessizlik yükseldi.",
                "Şövalye kırık miğferini taktı ve Kral'ı durdurmak için saraya doğru yola çıktı."
            };
            b1.ClosingLines = new string[]
            {
                "İlk adımlar atıldı. Her yara izi, önünde uzanan uzun yolun bedeliydi."
            };
            b1.SkyTopColor = new Color(0.16f, 0.19f, 0.25f, 1f);
            b1.GroundTint = new Color(0.23f, 0.24f, 0.22f, 1f);
            b1.ArenaLength = 34f;
            b1.EnemyCount = 3;
            chapters.Add(b1);

            // Bölüm 2 – Kayıp Askerler
            ChapterData b2 = ScriptableObject.CreateInstance<ChapterData>();
            b2.Id = ChapterId.Bolum2_KayipAskerler;
            b2.ChapterNumberLabel = "BÖLÜM 2";
            b2.Title = "Kayıp Askerler";
            b2.Subtitle = "Aynı üniforma, farklı kalpler";
            b2.ObjectiveText = "Kayıp askerlerle buluş, düşman devriyesini temizle ve ilerle.";
            b2.ChoiceId = "ch2_lost_soldiers";
            b2.OpeningLines = new string[]
            {
                "Sisin içinde kendi sancağının rengini taşıyan askerler göründü.",
                "Kimi umudunu kaybetmişti, kimi ise son bir komut bekliyordu."
            };
            b2.ClosingLines = new string[]
            {
                "Bazıları yanında kaldı, bazıları karanlığa karıştı. Korku da cesaret kadar insancaydı."
            };
            b2.SkyTopColor = new Color(0.14f, 0.17f, 0.21f, 1f);
            b2.GroundTint = new Color(0.20f, 0.22f, 0.23f, 1f);
            b2.ArenaLength = 38f;
            b2.EnemyCount = 4;
            chapters.Add(b2);

            // Bölüm 3 – İhanet
            ChapterData b3 = ScriptableObject.CreateInstance<ChapterData>();
            b3.Id = ChapterId.Bolum3_Ihanet;
            b3.ChapterNumberLabel = "BÖLÜM 3";
            b3.Title = "İhanet";
            b3.Subtitle = "Eski dostların gölgesi";
            b3.ObjectiveText = "Saf değiştiren eski dostlarla ve kraliyet muhafızlarıyla yüzleş.";
            b3.ChoiceId = "ch3_betrayal";
            b3.OpeningLines = new string[]
            {
                "Geçidin ucunda tanıdık yüzler belirdi — ama kılıçları artık sana dönüktü.",
                "Kral'ın altını ve korku, eski dostlukları kül etmişti."
            };
            b3.ClosingLines = new string[]
            {
                "Aynı üniformayı giyenlerin bile seçimleri yollarını ayırmıştı."
            };
            b3.SkyTopColor = new Color(0.17f, 0.11f, 0.14f, 1f);
            b3.GroundTint = new Color(0.22f, 0.17f, 0.19f, 1f);
            b3.ArenaLength = 38f;
            b3.EnemyCount = 3;
            chapters.Add(b3);

            // Bölüm 4 – Fedakârlık
            ChapterData b4 = ScriptableObject.CreateInstance<ChapterData>();
            b4.Id = ChapterId.Bolum4_Fedakarlik;
            b4.ChapterNumberLabel = "BÖLÜM 4";
            b4.Title = "Fedakârlık";
            b4.Subtitle = "Zaman kazandıran son duruş";
            b4.ObjectiveText = "Yoldaşların düşmanı oyalarken saray surlarına doğru geçidi aş.";
            b4.ChoiceId = "ch4_sacrifice";
            b4.OpeningLines = new string[]
            {
                "Saray duvarları göründüğünde Kral'ın ağır süvarileri arkadan yetişti.",
                "Bir asker öne çıktı: 'Komutanım, sen ilerle. Bu geçidi canımız pahasına tutacağız!'"
            };
            b4.ClosingLines = new string[]
            {
                "Arkanda kalan çarpışma sesleri yavaşça sustu... Onların fedakârlığı seni saray kapısına taşıdı."
            };
            b4.SkyTopColor = new Color(0.20f, 0.12f, 0.09f, 1f);
            b4.GroundTint = new Color(0.25f, 0.19f, 0.15f, 1f);
            b4.ArenaLength = 42f;
            b4.EnemyCount = 5;
            chapters.Add(b4);

            // Bölüm 5 – Son Kale
            ChapterData b5 = ScriptableObject.CreateInstance<ChapterData>();
            b5.Id = ChapterId.Bolum5_SonKale;
            b5.ChapterNumberLabel = "BÖLÜM 5";
            b5.Title = "Son Kale";
            b5.Subtitle = "Başkomutanın eşiği";
            b5.ObjectiveText = "Kral'ın Başkomutanını yen ve taht odasına gir.";
            b5.ChoiceId = string.Empty;
            b5.OpeningLines = new string[]
            {
                "Demir kapıların ardında Kral'ın en sadık kılıcı — Başkomutan — bekliyordu.",
                "Saraya ulaşmak için bu son engeli aşmak zorundasın."
            };
            b5.ClosingLines = new string[]
            {
                "Başkomutan diz çöktü. Taht odasının ağır kapıları senin için aralandı."
            };
            b5.SkyTopColor = new Color(0.11f, 0.09f, 0.14f, 1f);
            b5.GroundTint = new Color(0.19f, 0.18f, 0.22f, 1f);
            b5.ArenaLength = 34f;
            b5.EnemyCount = 2;
            b5.HasCommanderBoss = true;
            chapters.Add(b5);

            // Bölüm 6 – Son Savaş
            ChapterData b6 = ScriptableObject.CreateInstance<ChapterData>();
            b6.Id = ChapterId.Bolum6_SonSavas;
            b6.ChapterNumberLabel = "BÖLÜM 6";
            b6.Title = "Son Savaş";
            b6.Subtitle = "Küller ve taç";
            b6.ObjectiveText = "Kötü Kral ile yüzleş ve onu alt et.";
            b6.ChoiceId = string.Empty;
            b6.OpeningLines = new string[]
            {
                "Kızıl tahtın üzerinde oturan Kral soğukça gülümsedi: 'Köyünden kalan tek kül parçası da buraya kadar gelebildi demek.'",
                "Son düello başlıyor. Tek bir canın var."
            };
            b6.ClosingLines = new string[]
            {
                "Kral dizlerinin üzerine yıkıldı ve tacı taş zemine yuvarlandı...",
                "Fakat Kral'ın son darbesi zırhını delmişti. Şövalye ölümcül yarasıyla diz çöktü.",
                "Hayatta kalan asker arkadaşları etrafında toplandı. Şövalye, onların yanında son nefesini verdi."
            };
            b6.SkyTopColor = new Color(0.14f, 0.05f, 0.07f, 1f);
            b6.GroundTint = new Color(0.18f, 0.13f, 0.15f, 1f);
            b6.ArenaLength = 28f;
            b6.EnemyCount = 0;
            b6.HasEvilKingBoss = true;
            b6.IsFinalChapter = true;
            chapters.Add(b6);

            return chapters;
        }
    }
}
