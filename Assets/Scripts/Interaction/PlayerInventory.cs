using System;
using System.Collections.Generic;
using UnityEngine;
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

        private readonly Dictionary<RubbishType, int> _inventory = new Dictionary<RubbishType, int>();

        private int _invPlayerID = -1;
        private int _rubbishPickedUp = 0;
        private int _rubbishDroppedOff = 0;

        #endregion
    
        #region Events

        /// <summary>
        /// Event called every time rubbish is added to the player inventory
        /// Carries: RubbishType and PlayerInventory id
        /// </summary>
        public static event Action<RubbishType, int> OnRubbishCollected;
        
        #endregion
        
        #region Setup

        private void Awake()
        {
            // Initialise the Dictionary
            foreach (RubbishType type in Enum.GetValues(typeof(RubbishType)))
            {
                _inventory.Add(type, 0);
            }
        }

        private void Start()
        {
            // Fallback
            if (RubbishManager.Instance != null)
            {
                RubbishManager.Instance.RegisterPlayer(transform, this);
            }
        }
        
        private void OnEnable()
        {
            if (RubbishManager.Instance != null)
            {
                RubbishManager.Instance.RegisterPlayer(transform, this);
            }
        }

        private void OnDisable()
        {
            if (RubbishManager.Instance != null)
            {
                RubbishManager.Instance.UnregisterPlayer(transform);
            }
        }

        #endregion
        
        #region Public Getters
    
        /// <summary>
        /// Resets all the inventory values to 0
        /// </summary>
        public void ResetInventory()
        {
            foreach (RubbishType type in Enum.GetValues(typeof(RubbishType)))
            {
                _inventory[type] = 0;
            }
            
            _rubbishPickedUp = 0;
            _rubbishDroppedOff = 0;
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
        /// <remarks>Previously 'GetMaxInventory' and 'GetMaxRubbishCount'</remarks>
        public int GetInventoryCapacity() => 
            capacityMode == InventoryCapacityMode.Infinite ? -1 : capacity;
        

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
            return _inventory.TryGetValue(type, out int count) ? count : 0;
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

        /// <summary>
        /// Checks whether rubbish can be added to the inventory
        /// </summary>
        /// <param name="type">Type of rubbish to be queried</param>
        /// <param name="amount">Amount of rubbish to be queried</param>
        /// <returns>bool - Can it be added or not</returns>
        public bool CanAdd(RubbishType type, int amount = 1)
        {
            if (amount <= 0)
            {
                return false;
            }

            switch (capacityMode)
            {
                case InventoryCapacityMode.TotalItems:
                    return GetTotalRubbishCount() + amount <= capacity;
                
                case InventoryCapacityMode.PerItemType:
                    _inventory.TryGetValue(type, out int currCount);
                    return currCount + amount <= capacity;
                
                case InventoryCapacityMode.Infinite: return true;
                
                default: return false;
            }
        }

        /// <summary>
        /// Checks if the inventory is full
        /// </summary>
        /// <returns>bool - Full or not</returns>
        public bool IsFull()
        {
            switch (capacityMode)
            {
                case InventoryCapacityMode.TotalItems:
                    return GetTotalRubbishCount() >= capacity;
                
                case InventoryCapacityMode.PerItemType:
                    foreach (var kvp in _inventory)
                    {
                        if (kvp.Value < capacity)
                        {
                            return false;
                        }
                    }
                    return true;
                
                case InventoryCapacityMode.Infinite:
                default:
                    return false;
            }
        }
        
        #endregion

        #region ID
        // This can be removed but is here for now for support of existing features
        
        public int GetInventoryPlayerID() => _invPlayerID;

        public void SetInventoryPlayerID(int id) => _invPlayerID = id;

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
            if (amount <= 0)
            {
                return false;
            }
            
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
                    OnRubbishCollected?.Invoke(rubbishType, _invPlayerID);
                    return amtToAdd == amount;
                }

                case InventoryCapacityMode.PerItemType:
                {
                    int spaceLeft = Mathf.Max(0, capacity - currentCount);
                    if (spaceLeft <= 0)
                    {
                        return false;
                    }
                
                    int amtToAdd = Mathf.Min(spaceLeft, amount);
                    _inventory[rubbishType] = currentCount + amtToAdd;
                    _rubbishPickedUp += amtToAdd;
                    OnRubbishCollected?.Invoke(rubbishType, _invPlayerID);
                    return amtToAdd == amount;
                }

                case InventoryCapacityMode.Infinite:
                {
                    _inventory[rubbishType] = currentCount + amount;
                    _rubbishPickedUp += amount;
                    OnRubbishCollected?.Invoke(rubbishType, _invPlayerID);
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
            {
                return false;
            }

            if (!_inventory.TryGetValue(rubbishType, out int currentCount) || currentCount <= 0)
            {
                return false;
            }

            _inventory[rubbishType] = Mathf.Max(0, currentCount - amount);
            return true;
        }

        /// <summary>
        /// Removes a random selection of rubbish from the inventory upto the amount specified
        /// </summary>
        /// <param name="amount">Amount to remove</param>
        /// <returns>List of removed types</returns>
        public List<RubbishType> RemoveRandomFromInventory(int amount = 1)
        {
            List<RubbishType> removedItems = new List<RubbishType>();
            if (amount <= 0)
            {
                return removedItems;
            }
            
            // Get types present in inv
            List<RubbishType> availableTypes = new List<RubbishType>();
            foreach (RubbishType type in _inventory.Keys)
            {
                if (GetRubbishCountForType(type) > 0)
                {
                    availableTypes.Add(type);
                }
            }

            if (availableTypes.Count == 0)
            {
                return removedItems;
            }
            
            int remainingToRemove = Mathf.Min(GetTotalRubbishCount(), amount);
            
            while (remainingToRemove > 0 && availableTypes.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, availableTypes.Count);
                RubbishType chosenType = availableTypes[randomIndex];
                int availableCount = _inventory[chosenType];

                int maxForThisStep = Mathf.Min(availableCount, remainingToRemove);
                int removeCount = UnityEngine.Random.Range(1, maxForThisStep + 1);

                if (RemoveFromInventory(chosenType, removeCount))
                {
                    remainingToRemove -= removeCount;

                    for (int i = 0; i < removeCount; i++)
                    {
                        removedItems.Add(chosenType);
                    }
                }
                
                if (GetRubbishCountForType(chosenType) <= 0)
                {
                    int last = availableTypes.Count - 1;
                    availableTypes[randomIndex] = availableTypes[last];
                    availableTypes.RemoveAt(last);
                }
            }

            return removedItems;
        }

        public bool DropOffItem(RubbishType rubbishType, int amount = 1)
        {
            if (!RemoveFromInventory(rubbishType, amount))
            {
                return false;
            }
            
            _rubbishDroppedOff += amount;
            return true;
        }

        #endregion
    }
}
