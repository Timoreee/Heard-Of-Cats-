using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerManager : MonoBehaviour
{
    //Properties
    private Vector2 _movementInput;
    private Vector2 _lookInput;
    private bool _sprintHeld;

    public Vector2 MovementInput => PauseMenu.IsPaused ? Vector2.zero : _movementInput;
    public Vector2 LookInput => PauseMenu.IsPaused ? Vector2.zero : _lookInput;
    public bool IsSprintHeld => !PauseMenu.IsPaused && _sprintHeld;

    //Jump and Dash actions
    public event Action OnJumpPressed;
    public event Action OnJumpReleased;
    public event Action OnDashPressed;
    //Interactable actions
    public event Action OnInteractPressed;
    public event Action OnAttackPressed;
    public event Action OnMeowPressed;
    public event Action OnHissPressed;
    public event Action OnSitPressed;
    //Inventory Management
    public event Action OnInventoryNextPressed;
    public event Action OnInventoryPreviousPressed;
    public event Action OnDropPressed;
    //Menu 
    public event Action OnPausePressed;


    private void Start()
    {
        GetComponent<PlayerInput>().actions.FindActionMap("Player Interactions", true).Enable();
    }
    private void OnMove(InputValue value) => _movementInput = value.Get<Vector2>();
    private void OnLook(InputValue value) => _lookInput = value.Get<Vector2>();
    private void OnSprint(InputValue value) => _sprintHeld = value.isPressed;
    private void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            if (!PauseMenu.IsPaused) OnJumpPressed?.Invoke();
        }
        else
        {
            OnJumpReleased?.Invoke();
        }
    }

    private void OnPause(InputValue value)
    {
        if (value.isPressed) OnPausePressed?.Invoke();
    }

    private void OnDash(InputValue value) => FireIfPressed(value, OnDashPressed);
    private void OnInteract(InputValue value) => FireIfPressed(value, OnInteractPressed);
    private void OnAttack(InputValue value) => FireIfPressed(value, OnAttackPressed);
    private void OnMeow(InputValue value) => FireIfPressed(value, OnMeowPressed);
    private void OnHiss(InputValue value) => FireIfPressed(value, OnHissPressed);
    private void OnSit(InputValue value) => FireIfPressed(value, OnSitPressed);
    private void OnInventoryNext(InputValue value) => FireIfPressed(value, OnInventoryNextPressed);
    private void OnInventoryPrevious(InputValue value) => FireIfPressed(value, OnInventoryPreviousPressed);
    private void OnDrop(InputValue value) => FireIfPressed(value, OnDropPressed);

    // Button presses are ignored while paused, so the cat can't meow, jump, attack, etc.
    private static void FireIfPressed(InputValue value, Action buttonEvent)
    {
        if (PauseMenu.IsPaused) return;
        if (value.isPressed) buttonEvent?.Invoke();
    }
}
