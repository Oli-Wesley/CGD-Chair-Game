using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using Unity.AppUI.UI;
using UnityEditor;
using UnityEngine.Serialization;

namespace Player
{
    public class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private CinemachineTargetGroup targetGroup;
        [SerializeField] public Color[] Colors;

        [Header("CINEMACHINE SETTINGS")] [SerializeField]
        private float playerWeight = 1f;

        [SerializeField] private float playerRadius = 1f;

        [Header("PLAYER LIMITS")]
        // num of max players
        [SerializeField]
        private int maxPlayers = 4;

        [Header("UI")] [SerializeField] private bool willDisablePlayButton = true;
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private PlayerStatusUI playerStatusUI;


        [Header("Other")] [SerializeField] private CrownController _winnerCrownPrefab = null;

        private CrownController _crownController = null;

        private readonly List<PlayerManager> _players = new List<PlayerManager>();
        private int _mplayerCount = 0;

        //TODO: handle on player leave, currently if a controller disconnects everything breaks.
        public void OnPlayerJoined(PlayerInput playerInput)
        {
            // check if we have already reached the maximum player limit
            if (_mplayerCount >= maxPlayers)
            {
                // NOT NEEDED FOR UI?
                print("Max player limit reached (" + maxPlayers + "). Ignoring extra join request.");
                // destroy the extra player input object
                Destroy(playerInput.gameObject);
                return;
            }

            // configure player color and ID
            var playerManager = playerInput.transform.GetComponent<PlayerManager>();
            var colourHelper = playerInput.transform.GetComponent<PlayerColourHelper>();
            //TODO: in future allow player to customise these.
            colourHelper.BackColor = Colors[_mplayerCount];
            colourHelper.SeatColor = Colors[_mplayerCount];
            colourHelper.BeanColor = Colors[_mplayerCount];
            
            playerManager.PlayerCount = _mplayerCount;
            _players.Add(playerManager);

            // add the player to the CINEMACHINE TARGET GROUP
            if (targetGroup != null)
            {
                targetGroup.AddMember(playerInput.transform, playerWeight, playerRadius);
            }

            //SCOREMANAGER
            PlayerScoreManager scoreManager = FindAnyObjectByType<PlayerScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.RegisterPlayer(_mplayerCount);
            }

            if (playerStatusUI != null)
            {
                playerStatusUI.UpdatePlayerStatusUI(_mplayerCount);
            }

            _mplayerCount++;
            playerManager.SetPlayerActive(false);

            //TODO: manage this on the button itself (or some UI manager), once again alpha jank. 
            if (_mplayerCount == maxPlayers || !willDisablePlayButton)
            {
                playButton.interactable = true;
            }

            return;
        }

        public void SpawnAllPlayers()
        {
            if (!_crownController)
                _crownController = Instantiate(_winnerCrownPrefab);
            print("Spawning all players (" + _players.Count + ")");
            foreach (var player in _players)
            {
                player.SpawnPlayer();
            }

            //TODO: Move this to just sent a signal to the rubbish pool, jank fix for alpha 
            var rubbish = GameObject.Find("@ RubbishParent").transform;
            var count = 0;
            while (rubbish.childCount != 0)
            {
                Destroy(rubbish.GetChild(count++).gameObject);
            }
        }

        public void DeSpawnAllPlayers()
        {
            foreach (var player in _players)
                player.SetPlayerActive(false); 
        }

        // Return players in join order.
        public List<PlayerManager> GetAllPlayers()
        {
            return _players;
        }


        // Return All players in order with the highest score first (ties are not handled here)
        public List<PlayerManager> GetAllPlayersInScoreOrder() 
        {
            return _players.OrderByDescending(p => p.GetPlayerScore()).ToList();
        }
    }
}