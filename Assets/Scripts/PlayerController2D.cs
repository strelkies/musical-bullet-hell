using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 9f;
    public float jumpForce = 12f;
    public float ascentMultiplier = 2.0f;
    public float fallMultiplier = 3.0f;

    [Header("Ground Check")]
    public Transform groundCheckPoint; // Empty child object placed at player's feet
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;

    void Awake()
    {
        rb = (Rigidbody2D)GetComponent(typeof(Rigidbody2D));
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Read A/D or Left/Right arrow keys
        moveInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput += 1f;

        // Jump on Space, W, or Up Arrow
        bool jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame ||
        Keyboard.current.wKey.wasPressedThisFrame ||
        Keyboard.current.upArrowKey.wasPressedThisFrame;

        bool jumpReleased = Keyboard.current.spaceKey.wasReleasedThisFrame ||
        Keyboard.current.wKey.wasReleasedThisFrame ||
        Keyboard.current.upArrowKey.wasReleasedThisFrame;

        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        // Variable jump height when button is released early
        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
        }
    }

    void FixedUpdate()
    {
         // horizontal
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        // vertical
        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
        else if (rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (ascentMultiplier - 1f) * Time.fixedDeltaTime;
        }

    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Ground")) return;

        // Check that the contact normal points upward (standing on top, not hitting a wall)
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                isGrounded = true;
                return;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = false;
        }
    }

}
