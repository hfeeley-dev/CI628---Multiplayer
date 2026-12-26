using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float GroundDistance = 1f;
    private bool IsGrounded;
    private bool jumpPressed;
    private Vector2 moveInput;
    private Rigidbody Player;
    private LobbyManager GameLobby;

    private void Awake()
    {
        Player = GetComponent<Rigidbody>();
        GameLobby = FindFirstObjectByType<LobbyManager>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        moveAction.action.Enable();
        jumpAction.action.Enable();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;

        moveAction.action.Disable();
        moveInput = Vector2.zero;
        jumpAction.action.Disable();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;

        moveInput = moveAction.action.ReadValue<Vector2>();
        if (jumpAction.action.WasPressedThisFrame())
        {
            jumpPressed = true;
            Debug.Log("Jump was pressed");
        }
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsOwner) return;

        if (GameLobby != null && GameLobby.IsMovementLocked())
        {
            moveInput = Vector2.zero;
            jumpPressed = false;
            return;
        }

        Vector3 movement = new Vector3(
            moveInput.x,
            0f,
            moveInput.y
        );

        if (jumpPressed && IsGrounded)
        {
            Player.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        jumpPressed = false;

        Player.MovePosition(
            Player.position + movement * moveSpeed * Time.fixedDeltaTime
        );

        IsGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            GroundDistance
        );
    }

}
