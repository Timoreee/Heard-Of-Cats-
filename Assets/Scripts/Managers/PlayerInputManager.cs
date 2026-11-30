using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputManager : MonoBehaviour
{
    //Properties
    public Vector2 MovementInput {get; private set;}
    public Vector2 LookInput {get; private set;}
    public bool IsSprintHeld {get; private set;}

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


    private void Start()
    {
        GetComponent<PlayerInput>().actions.FindActionMap("Player Interactions", true).Enable();
    }
    private void OnMove(InputValue value) => MovementInput = value.Get<Vector2>();
    private void OnLook(InputValue value) => LookInput = value.Get<Vector2>();
    private void OnSprint(InputValue value) => IsSprintHeld = value.isPressed;
    private void OnJump(InputValue value)
    {
        if (value.isPressed) OnJumpPressed?.Invoke();
        else OnJumpReleased?.Invoke();
    }

    private void OnDash(InputValue value) => FireIfPressed(value, OnDashPressed);
    private void OnInteract(InputValue value) => FireIfPressed(value, OnInteractPressed);
    private void OnAttack(InputValue value) => FireIfPressed(value, OnAttackPressed);
    private void OnMeow(InputValue value) => FireIfPressed(value, OnMeowPressed);
    private void OnHiss(InputValue value) => FireIfPressed(value, OnHissPressed);
    private void OnSat(InputValue value) => FireIfPressed(value, OnSitPressed);
    private void OnInventoryNext(InputValue value) => FireIfPressed(value, OnInventoryNextPressed);
    private void OnInventoryPrevious(InputValue value) => FireIfPressed(value, OnInventoryPreviousPressed);
    private void OnDrop(InputValue value) => FireIfPressed(value, OnDropPressed);

    private static void FireIfPressed(InputValue value, Action buttonEvent)
    {
        if (value.isPressed) buttonEvent?.Invoke();
    }
}
