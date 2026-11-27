using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class Playercontroller : MonoBehaviour
{
    public float speed = 5f;
    [FormerlySerializedAs("jumpSpeed")]
    [SerializeField] private float jumpForce = 7f;

    private static readonly int IsMoving = Animator.StringToHash("isMoving");
    private static readonly int IsJumping = Animator.StringToHash("isJumping");

    private GroundCheck groundCheck;
    private Rigidbody2D rb;
    private Animator animator;
    private float moveInput;
    private bool jumpRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        groundCheck = GetComponentInChildren<GroundCheck>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        bool left = keyboard != null && (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
        bool right = keyboard != null && (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
        moveInput = (right ? 1f : 0f) - (left ? 1f : 0f);
        jumpRequested |= keyboard != null && keyboard.spaceKey.wasPressedThisFrame;

        if (moveInput != 0f)
        {
            transform.localScale = new Vector3(moveInput, 1f, 1f);
        }
    }

    private void FixedUpdate()
    {
        bool isGrounded = groundCheck != null && groundCheck.IsGrounded;
        bool jumping = jumpRequested && isGrounded && rb.linearVelocity.y <= 0f;
        jumpRequested = false;

        float verticalSpeed = jumping ? jumpForce : rb.linearVelocity.y;
        rb.linearVelocity = new Vector2(moveInput * speed, verticalSpeed);

        if (animator != null)
        {
            animator.SetBool(IsMoving, moveInput != 0f);
            animator.SetBool(IsJumping, jumping || !isGrounded);
        }
    }
}
