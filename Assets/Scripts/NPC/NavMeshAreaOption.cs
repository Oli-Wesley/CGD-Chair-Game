using System;
using UnityEngine;

namespace Game.NpcNavigation
{
    // navmesh Enum
    [Flags]
    public enum NavMeshAreaOption
    {
        None = 0,
        Walkable = 1 << 0,
        NotWalkable = 1 << 1,
        Jump = 1 << 2,
        Pavement = 1 << 3,
        Road = 1 << 4,
        Grass = 1 << 5
    }
}