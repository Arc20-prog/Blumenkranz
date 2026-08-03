/*
 * Author: Dimitrios Gkaltsidis
 * Date: 3 Sept 2023
 * Disclaimer: This code is not fully optimized. For production-level 2D character functionality, consider crafting your own.
 * Note: Simplified for side-scrolling platformer (move / jump / roll).
 * Version: 1.1.0
 */

using System.Collections;
using UnityEngine;

public class SoulslikeKnight : MonoBehaviour
{
    private Rigidbody2D rb2D;
    private Animator animator;

    private string idleAnim = "Idle";
    private string runAnim = "Run";
    private string jumpAnim = "Jump";
    private string rollAnim = "Roll";
    private string hurtAnim = "Hurt";
    private string deathAnim = "Death";

    [SerializeField] float moveSpeed = 2f;
    private bool isRunningLeft;
    private bool isRunningRight;

    [SerializeField] float jumpForce = 2.5f;
    [SerializeField] float wallJumpForceX = 3f;
    [SerializeField] float wallJumpForceY = 2.5f;
    [SerializeField] float wallCheckDistance = 0.08f;
    [SerializeField] float wallJumpControlLock = 0.12f;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] Transform groundCheckTransform;
    [SerializeField] float groundCheckRadius = 0.2f;

    [SerializeField] float rollForce = 5f;
    [SerializeField] float respawnDelay = 1f;

    private bool isGrounded;
    private bool isJumping;
    private bool isTouchingLeftWall;
    private bool isTouchingRightWall;
    // 0 = unused, -1 = left wall already used, 1 = right wall already used
    private int wallJumpSideUsed;
    private float wallJumpControlLockUntil;
    private bool isDead;
    private bool isRolling;
    private float inputUnlockTime = float.PositiveInfinity;

    private bool canReceiveInput;
    private Collider2D bodyCollider;
    private float preservedAirVelocityY;

    private void Start()
    {
        rb2D = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        bodyCollider = GetComponent<Collider2D>();
        canReceiveInput = true;
        isDead = false;
        isRolling = false;
        inputUnlockTime = float.PositiveInfinity;
        wallJumpSideUsed = 0;
        wallJumpControlLockUntil = 0f;

        // No wall friction so jumping while scraping a wall keeps upward speed.
        PhysicsMaterial2D noFriction = new PhysicsMaterial2D("RuntimeNoFriction")
        {
            friction = 0f,
            bounciness = 0f
        };
        if (bodyCollider != null)
        {
            bodyCollider.sharedMaterial = noFriction;
        }
        rb2D.sharedMaterial = noFriction;
        rb2D.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        EnsureCheckpointManager();
        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.SetRespawnPosition(transform.position);
        }
    }

    private static void EnsureCheckpointManager()
    {
        if (CheckpointManager.Instance != null)
        {
            return;
        }

        CheckpointManager existing = FindObjectOfType<CheckpointManager>();
        if (existing != null)
        {
            return;
        }

        GameObject go = new GameObject("CheckpointManager");
        go.AddComponent<CheckpointManager>();
    }

    private void Update()
    {
        if (!canReceiveInput && !isDead && Time.time >= inputUnlockTime)
        {
            ReEnableInput();
        }

        GetMoveInput();
        GetJumpInput();
        GetRollInput();
        GetGetHitInput();
        GetDeadInput();
        FlipSprite();
    }

    private void FixedUpdate()
    {
        CheckIfGrounded();
        CheckWalls();
        Run();
        PreserveJumpVelocityAgainstWalls();
    }

    #region INPUTS
    private void GetMoveInput()
    {
        if (!canReceiveInput)
        {
            return;
        }

        float moveForce = Input.GetAxis("Horizontal");

        if (moveForce < 0)
        {
            isRunningLeft = true;
            isRunningRight = false;
        }
        else if (moveForce > 0)
        {
            isRunningRight = true;
            isRunningLeft = false;
        }

        if (!Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D))
        {
            StopMovement();
        }
    }

    private void GetJumpInput()
    {
        // Jump can cancel an active roll even while other input is locked.
        if (!canReceiveInput && !isRolling)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        if (isGrounded)
        {
            Jump();
            return;
        }

        // One jump per wall side. Opposite wall is still allowed (for climbing).
        if (isTouchingLeftWall && wallJumpSideUsed != -1)
        {
            WallJump(1);
        }
        else if (isTouchingRightWall && wallJumpSideUsed != 1)
        {
            WallJump(-1);
        }
    }

    private void GetRollInput()
    {
        if (!canReceiveInput)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            Roll();
        }
    }

    private void GetGetHitInput()
    {
        if (!canReceiveInput)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            GetHit();
        }
    }

    private void GetDeadInput()
    {
        if (canReceiveInput && Input.GetKeyDown(KeyCode.Y))
        {
            Die();
        }
        else if (!canReceiveInput && isDead && Input.GetKeyDown(KeyCode.Y))
        {
            ResetDeath();
        }
    }

    private void ReEnableInput()
    {
        canReceiveInput = true;
        isRolling = false;
        inputUnlockTime = float.PositiveInfinity;
    }
    #endregion

    #region IDLE & RUN LOGIC
    private void Run()
    {
        // Keep wall-jump push for a short time so move input cannot cancel it immediately.
        if (Time.time < wallJumpControlLockUntil)
        {
            return;
        }

        // Preserve roll momentum until jump cancel or roll end.
        if (isRolling)
        {
            return;
        }

        if (isRunningLeft)
        {
            // Don't keep pushing into a wall while airborne — that kills upward velocity.
            float xSpeed = (!isGrounded && isTouchingLeftWall) ? 0f : -moveSpeed;
            rb2D.velocity = new Vector2(xSpeed, rb2D.velocity.y);
            if (canReceiveInput && !isJumping)
            {
                animator.Play(runAnim);
            }
        }
        else if (isRunningRight)
        {
            float xSpeed = (!isGrounded && isTouchingRightWall) ? 0f : moveSpeed;
            rb2D.velocity = new Vector2(xSpeed, rb2D.velocity.y);
            if (canReceiveInput && !isJumping)
            {
                animator.Play(runAnim);
            }
        }
        else if (canReceiveInput && !isJumping)
        {
            animator.Play(idleAnim);
        }
    }

    private void PreserveJumpVelocityAgainstWalls()
    {
        if (isGrounded || isDead)
        {
            preservedAirVelocityY = rb2D.velocity.y;
            return;
        }

        bool scrapingWall = isTouchingLeftWall || isTouchingRightWall;
        float gravityStep = Physics2D.gravity.y * rb2D.gravityScale * Time.fixedDeltaTime;
        float expectedY = preservedAirVelocityY + gravityStep;

        // Only fight sudden wall clamps, not normal gravity.
        if (scrapingWall && preservedAirVelocityY > 0f && rb2D.velocity.y < expectedY - 0.05f)
        {
            rb2D.velocity = new Vector2(rb2D.velocity.x, expectedY);
        }

        preservedAirVelocityY = rb2D.velocity.y;
    }

    private void StopMovement()
    {
        if (isRunningLeft || isRunningRight)
        {
            rb2D.velocity = new Vector2(0, rb2D.velocity.y);
        }

        isRunningLeft = false;
        isRunningRight = false;
    }
    #endregion

    #region JUMPING LOGIC
    private void Jump()
    {
        CancelRollForJump();

        isJumping = true;
        wallJumpSideUsed = 0;
        // Keep current horizontal speed (including roll momentum) for a smoother cancel.
        rb2D.velocity = new Vector2(rb2D.velocity.x, jumpForce);
        preservedAirVelocityY = jumpForce;
        animator.Play(jumpAnim);
        CancelInvoke(nameof(EndJump));
        InvokeRepeating(nameof(EndJump), 0.1f, 0.1f);
    }

    private void WallJump(int pushDirection)
    {
        CancelRollForJump();

        // pushDirection: 1 = off left wall to the right, -1 = off right wall to the left
        wallJumpSideUsed = -pushDirection;
        isJumping = true;
        isTouchingLeftWall = false;
        isTouchingRightWall = false;
        wallJumpControlLockUntil = Time.time + wallJumpControlLock;

        rb2D.velocity = new Vector2(pushDirection * wallJumpForceX, wallJumpForceY);
        preservedAirVelocityY = wallJumpForceY;
        animator.Play(jumpAnim);

        Vector3 scale = transform.localScale;
        float absX = Mathf.Abs(scale.x);
        scale.x = absX * pushDirection;
        transform.localScale = scale;

        isRunningRight = pushDirection > 0;
        isRunningLeft = pushDirection < 0;

        CancelInvoke(nameof(EndJump));
        InvokeRepeating(nameof(EndJump), 0.1f, 0.1f);
    }

    private void EndJump()
    {
        if (isGrounded)
        {
            isJumping = false;
            wallJumpSideUsed = 0;
            CancelInvoke(nameof(EndJump));
        }
    }

    private void CheckIfGrounded()
    {
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider == null)
            {
                isGrounded = false;
                return;
            }
        }

        Bounds bounds = bodyCollider.bounds;

        // Wide foot box: even a small edge contact under either foot counts as grounded.
        float footWidth = Mathf.Max(bounds.size.x * 0.95f, 0.08f);
        Vector2 boxSize = new Vector2(footWidth, 0.06f);
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + boxSize.y * 0.5f);
        float distance = Mathf.Max(groundCheckRadius * 0.35f, 0.08f);

        RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, boxSize, 0f, Vector2.down, distance, groundLayer);

        bool wasGrounded = isGrounded;
        isGrounded = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;
            if (hit == null || hit.gameObject == gameObject || hit == bodyCollider)
            {
                continue;
            }

            // Ignore walls; accept any mostly-upward surface, including platform edges.
            if (hits[i].normal.y < 0.1f)
            {
                continue;
            }

            isGrounded = true;
            break;
        }

        if (isGrounded && !wasGrounded)
        {
            wallJumpSideUsed = 0;
        }
    }

    private void CheckWalls()
    {
        isTouchingLeftWall = false;
        isTouchingRightWall = false;

        if (isGrounded || bodyCollider == null)
        {
            return;
        }

        Bounds bounds = bodyCollider.bounds;
        Vector2 origin = bounds.center;
        Vector2 boxSize = new Vector2(0.05f, bounds.size.y * 0.6f);
        float distance = bounds.extents.x + wallCheckDistance;

        RaycastHit2D leftHit = Physics2D.BoxCast(origin, boxSize, 0f, Vector2.left, distance, groundLayer);
        RaycastHit2D rightHit = Physics2D.BoxCast(origin, boxSize, 0f, Vector2.right, distance, groundLayer);

        if (IsValidWallHit(leftHit))
        {
            isTouchingLeftWall = true;
        }

        if (IsValidWallHit(rightHit))
        {
            isTouchingRightWall = true;
        }
    }

    private bool IsValidWallHit(RaycastHit2D hit)
    {
        if (hit.collider == null || hit.collider.gameObject == gameObject || hit.collider == bodyCollider)
        {
            return false;
        }

        // Wall normals are mostly horizontal.
        return Mathf.Abs(hit.normal.x) > 0.5f;
    }
    #endregion

    #region ROLLING LOGIC
    private void Roll()
    {
        if (isRolling || isDead)
        {
            return;
        }

        isRolling = true;
        canReceiveInput = false;
        inputUnlockTime = Time.time + 0.6f;

        float direction = GetPlayerDirection();
        if (isRunningLeft)
        {
            direction = -1f;
        }
        else if (isRunningRight)
        {
            direction = 1f;
        }

        // Keep facing/move intent for a possible jump cancel mid-roll.
        isRunningLeft = direction < 0f;
        isRunningRight = direction > 0f;

        rb2D.velocity = new Vector2(rollForce * direction, rb2D.velocity.y);
        animator.Play(rollAnim);
    }

    private void CancelRollForJump()
    {
        if (!isRolling)
        {
            return;
        }

        isRolling = false;
        canReceiveInput = true;
        inputUnlockTime = float.PositiveInfinity;
        // Jump animation immediately overrides roll clip.
    }
    #endregion

    #region GETHIT LOGIC
    private void GetHit()
    {
        canReceiveInput = false;
        inputUnlockTime = Time.time + 0.5f;
        StopMovement();
        animator.Play(hurtAnim);
    }
    #endregion

    #region DEATH LOGIC
    public void Kill()
    {
        if (isDead)
        {
            return;
        }

        Die();
    }

    private void Die()
    {
        isDead = true;
        isRolling = false;
        canReceiveInput = false;
        inputUnlockTime = float.PositiveInfinity;
        isJumping = false;
        CancelInvoke(nameof(EndJump));
        StopMovement();
        rb2D.velocity = Vector2.zero;
        animator.Play(deathAnim);
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);
        RespawnAtCheckpoint();
    }

    private void RespawnAtCheckpoint()
    {
        EnsureCheckpointManager();

        Vector3 spawnPos = transform.position;
        if (CheckpointManager.Instance != null)
        {
            spawnPos = CheckpointManager.Instance.GetRespawnPosition();
        }

        transform.position = spawnPos;
        rb2D.velocity = Vector2.zero;
        isJumping = false;
        isRolling = false;
        isTouchingLeftWall = false;
        isTouchingRightWall = false;
        wallJumpSideUsed = 0;
        preservedAirVelocityY = 0f;
        CancelInvoke(nameof(EndJump));

        ResetDeath();
        animator.Play(idleAnim);
    }

    private void ResetDeath()
    {
        isDead = false;
        ReEnableInput();
    }
    #endregion

    private float GetPlayerDirection()
    {
        return Mathf.Sign(transform.localScale.x);
    }

    private void FlipSprite()
    {
        Vector3 scale = transform.localScale;
        float absX = Mathf.Abs(scale.x);

        if (isRunningLeft)
        {
            scale.x = -absX;
            transform.localScale = scale;
        }
        else if (isRunningRight)
        {
            scale.x = absX;
            transform.localScale = scale;
        }
    }
}
