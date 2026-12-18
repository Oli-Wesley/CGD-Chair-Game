using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    // npcType is the npc build - ie "old bean" "jogger bean" "child bean" or "dumper truck" "car"
    [CreateAssetMenu(fileName = "NpcType", menuName = "Game/NPC/NPC Type")]
    public class NpcTypeSo : ScriptableObject
    {
        // pairs a fixed CoreMood enum slot with whichever mood SO should be used for it
        [Serializable]
        public struct MoodSlot
        {
            [Tooltip("Fixed CoreMood slot automatically populated from the CoreMood enum.")]
            public CoreMood Mood;

            [Tooltip("Mood asset used when this NPC type enters this mood (e.g. map Happy to BeanAngry for a grouchy NPC).")]
            public NpcMoodSo MoodAsset;
        }

        [Header("Default Movement")]
        [Tooltip("Base physical movement limits asset used when this NPC type moves unless overridden.")]
        [SerializeField] private NpcPhysicalLimitsSo _defaultPhysicalLimits;

        [Header("Moods")]
        [Tooltip("Automatically populated slots for every CoreMood value.")]
        [SerializeField] private List<MoodSlot> _moodSlots = new List<MoodSlot>();

        // public getter physical limits of the type (ie bean body)
        public NpcPhysicalLimitsSo DefaultPhysicalLimits
        {
            get
            {
                return _defaultPhysicalLimits;
            }
        }

        // public getter of configured mood slots
        public List<MoodSlot> MoodSlots
        {
            get
            {
                return _moodSlots;
            }
        }

        private void Reset()
        {
            SyncMoodSlots();
        }

        private void OnValidate()
        {
            SyncMoodSlots();
        }

        // ensures every CoreMood enum value has a single slot while preserving assigned mood assets
        private void SyncMoodSlots()
        {
            Dictionary<CoreMood, NpcMoodSo> existingLookup = new Dictionary<CoreMood, NpcMoodSo>();

            for (int i = 0; i < _moodSlots.Count; i++)
            {
                MoodSlot slot = _moodSlots[i];
                if (!existingLookup.ContainsKey(slot.Mood) && slot.MoodAsset != null)
                {
                    existingLookup[slot.Mood] = slot.MoodAsset;
                }
            }

            Array enumValues = Enum.GetValues(typeof(CoreMood));
            List<MoodSlot> syncedSlots = new List<MoodSlot>(enumValues.Length);

            for (int i = 0; i < enumValues.Length; i++)
            {
                CoreMood moodValue = (CoreMood)enumValues.GetValue(i);
                existingLookup.TryGetValue(moodValue, out NpcMoodSo assignedAsset);

                syncedSlots.Add(new MoodSlot
                {
                    Mood = moodValue,
                    MoodAsset = assignedAsset
                });
            }

            _moodSlots = syncedSlots;
        }

        // gets the mood asset mapped to the requested CoreMood enum value for this NPC type
        public NpcMoodSo GetMood(CoreMood mood)
        {
            for (int i = 0; i < _moodSlots.Count; i++)
            {
                if (_moodSlots[i].Mood == mood)
                {
                    return _moodSlots[i].MoodAsset;
                }
            }

            return null;
        }
    }
}