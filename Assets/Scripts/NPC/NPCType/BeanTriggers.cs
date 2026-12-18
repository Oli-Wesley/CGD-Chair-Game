using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// trigger logic for Bean NPC
    /// </summary>
    [RequireComponent(typeof(NPCBrain))]
    public class BeanTriggers : MonoBehaviour
    {
        private NPCBrain _brain;
        // TODO: some sort of trigger functionality for rats,
        // visible rubbish and collisions with players/another bean? or car?

        // this needs to be a list of npc types (From enum) a list of moods (from enum)
        // and then this creates an ability to pair them up - create this as a generic script,
        // this generic script can also have world triggers (amount of rubbish in the world)
        // and collision triggers (npc gets angry when collided with? car beeps horn?)

        private void Awake()
        {
            _brain = GetComponent<NPCBrain>();
        }

        private void Update()
        {
            CheckRatProximity();
            CheckVisibleRubbish();
        }

        private void CheckRatProximity()
        {

        }

        private void CheckVisibleRubbish()
        {

        }

    }
}