/*
 * Author: Dimitrios Gkaltsidis
 * Date: 3 Sept 2023
 * Disclaimer: This code is not fully optimized. For production-level 2D character functionality, consider crafting your own.
 * Note: The speed of each animation has been modified inside the animator called 'Soulslike Knight'.
 * Version: 1.0.0
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoulslikeKnight : MonoBehaviour
{
    private Rigidbody2D rb2D;
    private Animator animator;

    // Animation names for animator
    private string idleAnim = "Idle";
    private string runAnim = "Run";
    private string jumpAnim = "Jump";
    private string rollAnim = "Roll";
    private string hurtAnim = "Hurt";
    private string blockAnim = "Block";
    private string deathAnim = "Death";
    private string attack1Anim = "Attack1";
    private string attack2Anim = "Attack2";
    private string attack3Anim = "Attack3";
    private string runAttackAnim = "RunAttack";
    private string healAnim = "Heal";

    // Movement variables
    [SerializeField] float moveSpeed = 2f;
    private bool isRunningLeft;
    private bool isRunningRight;

    // Jumping variables
    [SerializeField] float jumpForce = 2.5f;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] Transform groundCheckTransform;
    [SerializeField] float groundCheckRadius = 0.2f;

    // Rolling variables
    [SerializeField] float rollForce = 5f;

    // Other variables
    private bool isGrounded;
    private bool isJumping;
    private bool isHoldingBlock;
    private bool isDead;
    private bool canContinueAttackCombo;
    private bool isAttackingMove;
    private int currentAttackAnim;

    // Can receive input
    private bool canReceiveInput;

    private void Start()
    {
        rb2D = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        canReceiveInput = true;
        isHoldingBlock = false;
        isDead = false;
        canContinueAttackCombo = false;
        currentAttackAnim = 0;
    }

    private void Update()
    {
        GetMoveInput();
        GetJumpInput();
        GetRollInput();
        GetGetHitInput();
        GetHoldBlockInput();
        GetDeadInput();
        GetAttackInput();
        GetHealInput();
        FlipSprite();
    }

    private void FixedUpdate()
    {
        Run();
        CheckIfGrounded();
    }

    #region INPUTS
    private void GetMoveInput()
    {
        // Allow steering during run-attack; standing attack still locks movement.
        if (!canReceiveInput && !isAttackingMove)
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
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (isGrounded && !isJumping)
                {
                    Jump();
                }
            }
        }
    }
    private void GetRollInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                Roll();
            }
        }
    }
    private void GetGetHitInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                GetHit();
            }
        }
    }
    private void GetHoldBlockInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                HoldBlock();
            }
        }
        else
        {
            if (isHoldingBlock && Input.GetKeyUp(KeyCode.Q))
            {
                EndBlocking();
            }
        }
    }
    private void GetDeadInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.Y))
            {
                Die();
            }
        }
        else if (!canReceiveInput && isDead)
        {
            if (Input.GetKeyDown(KeyCode.Y))
            {
                ResetDeath();
            }
        }
    }
    private void GetAttackInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.P))
            {
                isAttackingMove = (isRunningLeft || isRunningRight) && isGrounded && !isJumping;
                Attack();
            }
        }
        else if (Input.GetKeyDown(KeyCode.P) && canContinueAttackCombo)
        {
            Attack();
        }
    }
    private void GetHealInput()
    {
        if (canReceiveInput)
        {
            if (Input.GetKeyDown(KeyCode.O))
            {
                Heal();
            }
        }
    }

    private void ReEnableInput()
    {
        canReceiveInput = true;
        isAttackingMove = false;
    }
    #endregion

    #region IDLE & RUN LOGIC
    private void Run()
    {
        if (isRunningLeft)
        {
            rb2D.velocity = new Vector2(-moveSpeed, rb2D.velocity.y);
            if (canReceiveInput && !isJumping)
            {
                animator.Play(runAnim);
            }
        }
        else if (isRunningRight)
        {
            rb2D.velocity = new Vector2(moveSpeed, rb2D.velocity.y);
            if (canReceiveInput && !isJumping)
            {
                animator.Play(runAnim);
            }
        }
        else if (!isRunningLeft && !isRunningRight && canReceiveInput && !isJumping)
        {
            animator.Play(idleAnim);
        }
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
        isJumping = true;
        rb2D.velocity = new Vector2(rb2D.velocity.x, jumpForce);
        animator.Play(jumpAnim);
        InvokeRepeating(nameof(EndJump), 0.1f, 0.1f);
    }
    private void EndJump()
    {
        if (isGrounded)
        {
            isJumping = false;
            CancelInvoke(nameof(EndJump));
        }
    }
    private void CheckIfGrounded()
    {
        Transform checkPoint = groundCheckTransform != null ? groundCheckTransform : transform;
        Collider2D[] hits = Physics2D.OverlapCircleAll(checkPoint.position, groundCheckRadius, groundLayer);

        isGrounded = false;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].gameObject != gameObject)
            {
                isGrounded = true;
                break;
            }
        }
    }
    #endregion

    #region ROLLING LOGIC
    private void Roll()
    {
        canReceiveInput = false;
        StopMovement();
        rb2D.velocity = new Vector2(rollForce * GetPlayerDirection(), rb2D.velocity.y);
        animator.Play(rollAnim);
    }
    #endregion

    #region GETHIT LOGIC
    private void GetHit()
    {
        canReceiveInput = false;
        StopMovement();
        animator.Play(hurtAnim);
    }
    #endregion

    #region HOLDBLOCK LOGIC
    private void HoldBlock()
    {
        isHoldingBlock = true;
        canReceiveInput = false;
        StopMovement();
        animator.Play(blockAnim);
    }
    private void EndBlocking()
    {
        ReEnableInput();
        isHoldingBlock = false;
    }
    #endregion

    #region DEATH LOGIC
    private void Die()
    {
        isDead = true;
        canReceiveInput = false;
        StopMovement();
        animator.Play(deathAnim);
    }
    private void ResetDeath()
    {
        isDead = false;
        ReEnableInput();
    }
    #endregion

    #region ATTACK LOGIC
    private void Attack()
    {
        if (!canContinueAttackCombo)
        {
            canReceiveInput = false;
            if (!isAttackingMove)
            {
                StopMovement();
            }

            currentAttackAnim = 0;
            DisableCanContinueAttackCombo();
            animator.Play(isAttackingMove ? runAttackAnim : attack1Anim);
            currentAttackAnim++;
        }
        else
        {
            if (currentAttackAnim == 0)
            {
                DisableCanContinueAttackCombo();
                animator.Play(attack1Anim);
                currentAttackAnim++;
            }
            else if (currentAttackAnim == 1)
            {
                DisableCanContinueAttackCombo();
                animator.Play(attack2Anim);
                currentAttackAnim++;
            }
            else if (currentAttackAnim == 2)
            {
                DisableCanContinueAttackCombo();
                animator.Play(attack3Anim);
                currentAttackAnim = 0;
            }
        }
    }
    private void EnableCanContinueAttackCombo()
    {
        canContinueAttackCombo = true;
    }
    private void DisableCanContinueAttackCombo()
    {
        canContinueAttackCombo = false;
    }
    #endregion

    #region HEAL LOGIC
    private void Heal()
    {
        canReceiveInput = false;
        StopMovement();
        animator.Play(healAnim);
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

        // Face based on input so wall collision / attack velocity won't flip the sprite.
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
