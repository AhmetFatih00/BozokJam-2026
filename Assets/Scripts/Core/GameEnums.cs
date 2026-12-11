namespace KullerinYolu.Core
{
    public enum GameState
    {
        MainMenu,
        Prologue,
        Playing,
        ChoiceActive,
        Cutscene,
        PermadeathGameOver,
        TragicVictoryEnding
    }

    public enum Faction
    {
        KnightAndAllies,
        KingsArmy,
        Betrayers,
        Neutral
    }

    public enum HumanityStage
    {
        Pure,       // 75 - 100
        Scarred,    // 50 - 74
        Ashen,      // 25 - 49
        Hollow      // 0 - 24
    }

    public enum SoldierBehaviorState
    {
        Neutral,
        Ally,
        Fleeing,
        Betrayed,
        Sacrificing,
        Dead
    }

    public enum ChapterId
    {
        Prolog_KoyBaskini = 0,
        Bolum1_SessizSabah = 1,
        Bolum2_KayipAskerler = 2,
        Bolum3_Ihanet = 3,
        Bolum4_Fedakarlik = 4,
        Bolum5_SonKale = 5,
        Bolum6_SonSavas = 6
    }

    public enum ChoiceSoldierEffect
    {
        None,
        RallyNearby,
        TriggerSacrifice,
        SpareEnemy,
        ProvokeBetrayal
    }
}
