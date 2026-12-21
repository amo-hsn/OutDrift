// =============================================================
// GameTypes
// PURPOSE: The shared lists ("enums") every other script uses, so
//          names like Team.Enemy or PickupType.Shield mean the same thing everywhere.
// ATTACH TO: nothing. This file only holds type definitions.
// =============================================================

/// <summary>The game's title, shown on the Main Menu. Change it here once the name is chosen.</summary>
public static class GameInfo
{
    public const string Title = "OUTDRIFT";
    /// <summary>The boss of every 5th wave, shown on its health bar and wave banner.</summary>
    public const string BossName = "FLAGSHIP 2187";
    /// <summary>Copyright line shown on the Main Menu.</summary>
    public const string Copyright = "\u00A9 2026 amo-hsn. All rights reserved.";
}

/// <summary>Which side an object fights for. Neutral (meteors) can be hit by everyone.</summary>
public enum Team
{
    Player1,
    Player2,
    Enemy,
    Neutral
}

/// <summary>Every kind of pickup in the game. Crystal covers both the single
/// crystal (worth 1) and the crystal cluster (worth 5).</summary>
public enum PickupType
{
    Crystal,
    Repair,
    Shield,
    Laser,
    PowerShot,
    FireRate,
    Spread
}

/// <summary>Every ability. The order matters: HUD icon arrays follow it.</summary>
public enum AbilityType
{
    None,
    LaserEyes,
    ClusterBomb,
    HunterDrones,
    Wingman,
    Shield,
    Magnet,
    HomingMissiles,
    Mines,
    Overdrive
}

/// <summary>The four normal enemy behaviours. The boss has its own script.</summary>
public enum EnemyType
{
    Drone,
    Fighter,
    Kamikaze,
    Gunship
}

/// <summary>Permanent upgrades bought with crystals in the Shop.</summary>
public enum UpgradeType
{
    Hull,
    Weapon,
    PowerUpTime
}

/// <summary>What happens to an object when its Health reaches zero.</summary>
public enum DeathMode
{
    ReturnToPool,   // enemies, meteors: recycled by the ObjectPool
    Deactivate,     // boss weak points
    StayActive      // players: the GameManager or DuelManager decides what happens
}

/// <summary>Music tracks. AudioManager maps each one to a looping clip.</summary>
public enum Music
{
    None,
    Menu,
    Run,
    Boss,
    Duel,
    Story
}

/// <summary>Names of every sound effect. AudioManager maps each one to a clip.</summary>
public enum Sfx
{
    None,
    BlasterShot,
    CannonShot,
    EnemyShot,
    Hit,
    ExplosionSmall,
    ExplosionLarge,
    CrystalPickup,
    PickupChime,
    AbilityActivate,
    ShieldUp,
    Boost,
    MeteorHit,
    CountdownBeep,
    Go,
    UiClick,
    ShutterMove,
    ShutterSlam,
    Warning,
    VictorySting,
    WaveStart,
    GameOver,
    RoundWin,
    TypeTick,
    UiHover
}
