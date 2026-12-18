// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
namespace Rts.Sim.Core;

/// <summary>S67 #48: why a vehicle that deploys in place cannot deploy now (<see cref="Simulation.DeployRefusalOf"/>).</summary>
public enum DeployRefusal
{
    /// <summary>It can deploy (or is not a vehicle that deploys in place).</summary>
    None = 0,
    /// <summary>The vehicle has no building to deploy into, or it is not on the surface.</summary>
    NotADeployer = 1,
    /// <summary>The building store is full.</summary>
    StoreFull = 2,
    /// <summary>The footprint is blocked, off the map or on unbuildable ground.</summary>
    NoRoom = 3,
    /// <summary>A ship with free ground next to it, but none of it is a landing beach.</summary>
    NeedsBeach = 4,
    /// <summary>A ship with no buildable ground next to it at all.</summary>
    NoShore = 5,
}
