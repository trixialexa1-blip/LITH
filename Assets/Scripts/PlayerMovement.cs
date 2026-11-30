using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravityScale = 0.8f;
    [SerializeField] private float groundCheckDistance = 0.3f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private float moveInput;
    private bool jumpRequested;
    private bool isGrounded;
    private bool isJumping;
    private string currentAnimation;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        body.gravityScale = gravityScale;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        moveInput = 0f;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                moveInput -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                moveInput += 1f;

            jumpRequested |= keyboard.spaceKey.wasPressedThisFrame
                || keyboard.wKey.wasPressedThisFrame
                || keyboard.upArrowKey.wasPressedThisFrame;
        }

        if (moveInput != 0f)
            spriteRenderer.flipX = moveInput < 0f;

        if (isJumping)
        {
            PlayAnimation("jump");
        }
        else if (moveInput != 0f)
        {
            PlayAnimation("walk");
        }
        else
        {
            PlayAnimation("Idle");
        }
    }

    private void FixedUpdate()
    {
        body.linearVelocity = new Vector2(moveInput * moveSpeed, body.linearVelocity.y);

        bool touchingGround = CheckForGround();
        if (touchingGround && body.linearVelocity.y <= 0.05f)
        {
            isGrounded = true;
            isJumping = false;
        }
        else if (body.linearVelocity.y > 0.05f || body.linearVelocity.y < -0.1f)
            isGrounded = false;

        if (jumpRequested && isGrounded)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
            isGrounded = false;
            isJumping = true;
        }

        jumpRequested = false;
    }

    private bool CheckForGround()
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayers);
        filter.useTriggers = false;

        int hitCount = bodyCollider.Cast(Vector2.down, filter, groundHits, groundCheckDistance);
        for (int i = 0; i < hitCount; i++)
        {
            if (groundHits[i].collider != bodyCollider
                && groundHits[i].normal.y > 0.5f
                && groundHits[i].distance <= 0.25f)
                return true;
        }

        return false;
    }

    private void PlayAnimation(string animationName)
    {
        if (currentAnimation == animationName)
            return;

        animator.Play(animationName);
        currentAnimation = animationName;
    }
}
