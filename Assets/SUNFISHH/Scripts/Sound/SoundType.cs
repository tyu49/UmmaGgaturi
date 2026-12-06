namespace SUNFISHH.Scripts.Sound
{
    public enum SoundType
    {
        None = 0,
        Click = 1,
        Error = 2,
        Warning = 3,
        Fear = 4,
        Attack = 5,
        EnemyKill = 6,
        PlayerHit = 7,
        Danger = 8,
        Dash = 9,
        Heal = 10,
        Debuff = 11,
        DebuffClear = 12,
        PlayerDead = 13,
        MemzAppear = 14,

        // 무기 / 전투 공통 (15 ~ 22)
        WeaponClonePlace = 15,
        WeaponCloneShot = 16,
        WeaponFirewallDeploy = 17,
        WeaponFirewallBlock = 18,
        WeaponBeam = 19,
        WeaponSpray = 20,
        EnemyHit = 21,
        EnemyHitWeak = 22,

        // 성장 / OS UI (23 ~ 29)
        LevelUp = 23,
        UpgradeOpen = 24,
        UpgradeSelect = 25,
        ChatSend = 26,
        ChatReceive = 27,
        DownloadComplete = 28,
        InstallComplete = 29,

        // Stage 1 MEMEZ (30 ~ 35)
        MemezTeleport = 30,
        NyanCat = 31,
        GlitchShort = 32,
        MemezGlitch = 33,
        BossSummon = 34,
        WindowDrift = 35,

        // Stage 2 Bonzi (36 ~ 40)
        BonziJump = 36,
        BonziLand = 37,
        BananaThrow = 38,
        HeyWarn = 39,
        HeyShockwave = 40,

        // Stage 3 ILOVEYOU (41 ~ 49)
        LoveLetterAim = 41,
        LoveLetterFire = 42,
        LoveLetterParry = 43,
        BubbleRush = 44,
        CorruptionActivate = 45,
        BubblePop = 46,
        TypingTick = 47,
        CloneCorrupt = 48,
        EnemyShot = 49,

        // 스테이지 클리어 (50)
        StageClear = 50
    }
}
