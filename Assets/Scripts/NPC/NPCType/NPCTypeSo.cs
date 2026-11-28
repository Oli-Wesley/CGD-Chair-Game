using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// defines an NPC its default physical movement limits and its supported moods
    /// </summary>
    [CreateAssetMenu(fileName = "NpcType", menuName = "Game/NPC/NPC Type")]
    public class NpcTypeSo : ScriptableObject
    {
        [Header("Default Movement")]
        [Tooltip("Base physical movement limits asset used when this NPC type moves unless overridden.")]
        [SerializeField] private NpcPhysicalLimitsSo _defaultPhysicalLimits;

        [Header("Moods")]
        [Tooltip("Mood assets available to this NPC type.")]
        [SerializeField] private List<NpcMoodSo> _moods = new List<NpcMoodSo>();

        public NpcPhysicalLimitsSo DefaultPhysicalLimits
        {
            get
            {
                return _defaultPhysicalLimits;
            }
        }

        public List<NpcMoodSo> Moods
        {
            get
            {
                return _moods;
            }
        }

        /// <summary>
        /// finds the configured mood asset matching the requested core mood
        /// </summary>
        /// <param name="mood">core mood category to look up</param>
        /// <returns>natching NpcMoodSo if found or null</returns>
        public NpcMoodSo GetMood(CoreMood mood)
        {
            for (int i = 0; i < _moods.Count; i++)
            {
                if (_moods[i] != null && _moods[i].CoreMood == mood)
                {
                    return _moods[i];
                }
            }

            return null;
        }
    }
}