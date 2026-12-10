using UnityEngine;
using InteractionTypes;
using System.Collections.Generic;

namespace Interaction
{
    [System.Serializable]
    public class RubbishModelEntry
    {
        public RubbishType type;
        public GameObject model;
        public Vector3 localScale = Vector3.one;
    }

    
    [CreateAssetMenu(fileName="RubbishVisualConfig", menuName="Interaction/New Rubbish Visual Config")]
    public class RubbishVisualConfig : ScriptableObject
    {
        public List<RubbishModelEntry> models = new List<RubbishModelEntry>();
        
        public bool TryGetDefinition(RubbishType type, out RubbishModelEntry definition)
        {
            for (int i = 0; i < models.Count; i++)
            {
                if (models[i].type == type)
                {
                    definition = models[i];
                    return true;
                }
            }

            definition = null;
            return false;
        }
    }
}


