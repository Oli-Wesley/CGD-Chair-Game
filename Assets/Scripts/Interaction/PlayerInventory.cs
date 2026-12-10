using System;
using UnityEngine;
using System.Collections.Generic;
using InteractionTypes;

namespace Interaction
{
    public class PlayerInventory : MonoBehaviour
    {
        public enum InventoryCapacityMode
        {
            TotalItems,
            PerItemType,
            Infinite
        }
        
        [Header("Inventory Settings")]
    
        [Tooltip("Total Items - Limits the inventory to hold this number TOTAL. \n" +
                 "Per Item Type - Limits the inventory to hold this much of each item. \n" +
                 "Infinite - Does what it says on the tin")]
        [SerializeField] private InventoryCapacityMode capacityMode = InventoryCapacityMode.TotalItems;
        [SerializeField][Min(0)] private int capacity = 100;

        #region Variables

        private Dictionary<RubbishType, int> _inventory = new Dictionary<RubbishType, int>();

        private int _rubbishPickedUp = 0;
        private int _rubbishDroppedOff = 0;
        private bool _isFull = false;

        #endregion
    
        #region Setup

        private void Start()
        {
            // Initialise the Dictionary
            foreach (RubbishType type in Enum.GetValues(typeof(RubbishType)))
            {
                _inventory.Add(type, 0);
            }
        }
    
        #endregion

        #region Public Getters
    
        /// <summary>
        /// Resets all the inventory values to 0
        /// </summary>
        public void ResetInventory()
        {
            foreach (var kvp in _inventory)
            {
                _inventory[kvp.Key] = 0;
            }
        
            _rubbishPickedUp = 0;
            _rubbishDroppedOff = 0;
            _isFull = false;
        }

        /// <summary>
        /// Returns the current capacity mode of the inventory
        /// </summary>
        /// <returns>InventoryCapacityMode</returns>
        public InventoryCapacityMode GetInventoryCapacityMode() => capacityMode;

        /// <summary>
        /// Returns the current max capacity of the inventory
        /// Ignored if InventoryCapacityMode = Infinite
        /// </summary>
        /// <returns>int</returns>
        /// <remarks>Previously 'GetMaxInventory'</remarks>
        public int GetInventoryCapacity() => capacity;

        /// <summary>
        /// Returns the total number of items in the inventory
        /// </summary>
        /// <returns>int</returns>
        /// <remarks>Previously 'GetRubbishCount'</remarks>
        public int GetTotalRubbishCount()
        {
            int cap = 0;
            foreach (var kvp in _inventory)
            {
                cap += kvp.Value;
            }
            return cap;
        }  

        /// <summary>
        /// Returns the total number of items for specified type
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <returns>int</returns>
        public int GetRubbishCountForType(RubbishType type)
        {
            return _inventory[type];
        }
   
        /// <summary>
        /// Returns the total amount of rubbish that this player picked up, in this game
        /// This is different to GetRubbishCount 
        /// </summary>
        /// <returns>int</returns>
        public int GetTotalRubbishPickedUp() => _rubbishPickedUp;
    
        /// <summary>
        /// Returns the total number of rubbish that this player dropped off, in this game
        /// </summary>
        /// <returns>int</returns>
        public int GetTotalRubbishDroppedOff() => _rubbishDroppedOff;
    
        #endregion

        #region Inventory Manipulators

        /// <summary>
        /// Adds Rubbish to the inventory
        /// </summary>
        /// <param name="rubbishType">Type to add</param>
        /// <param name="amount">Amount to add (default = 1)</param>
        /// <returns>bool - Did it successfully add all</returns>
        public bool AddToInventory(RubbishType rubbishType, int amount = 1)
        {
            if (amount <= 0) return false;
            _inventory.TryGetValue(rubbishType, out int currentCount);

            switch (capacityMode)
            {
                case InventoryCapacityMode.TotalItems:
                {
                    int spaceLeft = Mathf.Max(0, capacity - GetTotalRubbishCount());
                    if (spaceLeft <= 0) return false;
                
                    int amtToAdd = Mathf.Min(spaceLeft, amount);
                    _inventory[rubbishType] = currentCount + amtToAdd;
                    _rubbishPickedUp += amtToAdd;
                    return amtToAdd == amount;
                }

                case InventoryCapacityMode.PerItemType:
                {
                    int spaceLeft = Mathf.Max(0, capacity - currentCount);
                    if (spaceLeft <= 0) return false;
                
                    int amtToAdd = Mathf.Min(spaceLeft, amount);
                    _inventory[rubbishType] = currentCount + amtToAdd;
                    _rubbishPickedUp += amtToAdd;
                    return amtToAdd == amount;
                }

                case InventoryCapacityMode.Infinite:
                {
                    _inventory[rubbishType] = currentCount + amount;
                    _rubbishPickedUp += amount;
                    return true;
                }
            
                default: return false;
            }
        }

        /// <summary>
        /// Removes Rubbish from the inventory
        /// </summary>
        /// <param name="rubbishType">Type to remove</param>
        /// <param name="amount">Amount to remove (default = 1)</param>
        /// <returns>bool - Did it successfully remove all</returns>
        public bool RemoveFromInventory(RubbishType rubbishType, int amount = 1)
        {
            if (amount <= 0)
                return false;

            if (!_inventory.TryGetValue(rubbishType, out int currentCount) || currentCount <= 0)
                return false;

            _inventory[rubbishType] = Mathf.Max(0, currentCount - amount);
            return true;
        }

        #endregion
    }
}
