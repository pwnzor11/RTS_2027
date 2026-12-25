// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Game.Ui.Alerts;

/// <summary>What an on-screen alert says (M11-10d, audit F1).</summary>
public enum AlertKind
{
    /// <summary>One of the local player's buildings was hit.</summary>
    BaseUnderAttack,
    /// <summary>One of the local player's combat units was hit.</summary>
    UnitUnderAttack,
    /// <summary>One of the local player's harvesters was hit.</summary>
    HarvesterUnderAttack,
    /// <summary>A structure finished and waits to be placed.</summary>
    ConstructionComplete,
    /// <summary>A new unit left its factory.</summary>
    UnitReady,
    /// <summary>Power use exceeds output.</summary>
    LowPower,
    /// <summary>A building of the local player was destroyed.</summary>
    BuildingLost,
    /// <summary>A unit of the local player was destroyed.</summary>
    UnitLost,
    /// <summary>The local player's superweapon is charged.</summary>
    SuperweaponReady,
    /// <summary>The local player's superweapon went off.</summary>
    SuperweaponLaunched,
    /// <summary>S67 #52: an enemy superweapon was fired (its target cell is the alert's place), told to the target's side even under fog.</summary>
    EnemySuperweaponLaunched,
    /// <summary>M13-15: a research finished.</summary>
    UpgradeComplete,
    /// <summary>S67 #64: the front item of a queue is on hold because the building that unlocked it is gone (its progress and the credits already paid are kept).</summary>
    ProductionOnHold,
    /// <summary>M13-15: a unit lane stood empty for a while with a factory standing.</summary>
    ProductionIdle,
    /// <summary>M13-15: production is stalled (the sound for it already exists).</summary>
    ProductionBlocked,
    /// <summary>M13-15: a harvester has been idle for a while.</summary>
    HarvesterIdle,
    /// <summary>S47 cnc#33: an enemy unit came into view near one of your buildings.</summary>
    EnemySpotted,
    /// <summary>S66 U-13: the stored credits reached the storage cap (once, until they fall below 90 percent).</summary>
    StorageFull,
    /// <summary>PT-47 / PT-8 (D-426, D-423): the no-rebuild clock started: the player has nothing that can build again and loses in 2 minutes.</summary>
    NoRebuildClock,
    /// <summary>PT-53 (D-424): some of the player's units stand in fallout from the player's own superweapon.</summary>
    OwnFallout,
    /// <summary>S74 (D-456): an enemy gave up; his base and units are gone.</summary>
    EnemySurrendered,
}
