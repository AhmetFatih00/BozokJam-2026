using UnityEngine;
using KullerinYolu.Core;

namespace KullerinYolu.Chapters
{
    [CreateAssetMenu(fileName = "ChapterData", menuName = "Küllerin Yolu/Chapter Data")]
    public class ChapterData : ScriptableObject
    {
        public ChapterId Id;
        public string ChapterNumberLabel;
        public string Title;
        public string Subtitle;
        public string ObjectiveText;
        public string ChoiceId;

        [TextArea(2, 5)] public string[] OpeningLines;
        [TextArea(2, 5)] public string[] ClosingLines;

        [Header("Atmosphere & Arena")]
        public Color SkyTopColor = new Color(0.08f, 0.09f, 0.14f, 1f);
        public Color GroundTint = new Color(0.22f, 0.21f, 0.24f, 1f);
        public float ArenaLength = 34f;
        public int EnemyCount = 3;
        public bool HasCommanderBoss;
        public bool HasEvilKingBoss;
        public bool IsPrologue;
        public bool IsFinalChapter;
    }
}
