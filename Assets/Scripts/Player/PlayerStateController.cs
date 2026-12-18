using System;
using UnityEngine;
namespace Player
{
public class PlayerStateController : MonoBehaviour
{
    // animator that reads the current state parameter
    [SerializeField] private Animator _animator;

    // current state visible in the inspector
    [SerializeField] private PlayerStateEnum _currentState = PlayerStateEnum.Idle;

    // animator parameter name
    [SerializeField] private string _stateIntParameter = "State";

    // fires whenever state changes so other systems can react if needed
    public event Action<PlayerStateEnum, PlayerStateEnum> OnStateChanged;

    // public exposed state with change detection
    public PlayerStateEnum CurrentState
    {
        get => _currentState;
        private set
        {
            if (_currentState == value)
                return;

            PlayerStateEnum previous = _currentState;
            _currentState = value;
            ApplyStateToAnimator(_currentState);
            OnStateChanged?.Invoke(previous, _currentState);
        }
    }

    private void Awake()
    {
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        ApplyStateToAnimator(_currentState);
    }

    // call this from movement or other controllers
    public void SetState(PlayerStateEnum newState)
    {
        CurrentState = newState;
    }

    // this is for moods - maybe use for player mood or falling, try set to the state if xstate is
    public bool TrySetState(PlayerStateEnum newState, PlayerStateEnum requiredCurrentState)
    {
        if (_currentState != requiredCurrentState)
            return false;

        CurrentState = newState;
        return true;
    }

    private void ApplyStateToAnimator(PlayerStateEnum state)
    {
        if (_animator == null || string.IsNullOrEmpty(_stateIntParameter))
            return;

        // sends the enum integer value (Idle = 0, Moving = 1) to the animator
        _animator.SetInteger(_stateIntParameter, (int)state);
    }
}
}