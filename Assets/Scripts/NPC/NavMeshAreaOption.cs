using System;
using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// human-readable NavMesh area flags mapped to NavMeshAgent area bitmasks
    /// </summary>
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