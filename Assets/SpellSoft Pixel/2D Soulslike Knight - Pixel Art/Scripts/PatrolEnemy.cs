using UnityEngine;

/// <summary>
/// Left-right patrol enemy with walk animation.
/// Moves via transform so physics cannot cancel displacement.
/// Overlap with the player kills them.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PatrolEnemy : MonoBehaviour
{
    [SerializeField] float moveSpeed = 2f;
    [SerializeField] float patrolDistance = 2f;
    [SerializeField] bool faceMoveDirection = true;
    [SerializeField] string walkStateName = "Enemy_Skeleton_Walk";

    private Vector3 startPosition;
    private float moveDirection = 1f;
    private Rigidbody2D rb2D;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool hasKilled;

    private void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        startPosition = transform.position;

        // Kinematic trigger body; movement is done via transform (reliable).
        rb2D.bodyType = RigidbodyType2D.Kinematic;
        rb2D.simulated = true;
        rb2D.gravityScale = 0f;
        rb2D.useFullKinematicContacts = true;
        rb2D.velocity = Vector2.zero;
        rb2D.angularVelocity = 0f;
        rb2D.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb2D.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (bodyCollider != null)
        {
            bodyCollider.isTrigger = true;
        }
    }

    private void Start()
    {
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);

            if (HasAnimatorParameter("Move"))
            {
                animator.SetBool("Move", true);
            }

            if (!string.IsNullOrEmpty(walkStateName))
            {
                animator.Play(walkStateName, 0, 0f);
            }
        }
    }

    private void Update()
    {
        float offsetX = transform.position.x - startPosition.x;
        if (offsetX >= patrolDistance)
        {
            moveDirection = -1f;
        }
        else if (offsetX <= -patrolDistance)
        {
            moveDirection = 1f;
        }

        Vector3 next = transform.position;
        next.x += moveDirection * moveSpeed * Time.deltaTime;
        next.y = startPosition.y;
        transform.position = next;

        // Sync the trigger body for kill events without letting physics drive position.
        if (rb2D != null && rb2D.simulated)
        {
            rb2D.position = next;
        }

        if (faceMoveDirection && spriteRenderer != null)
        {
            spriteRenderer.flipX = moveDirection < 0f;
        }
    }

    private bool HasAnimatorParameter(string parameterName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName)
            {
                return true;
            }
        }

        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKill(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryKill(other.gameObject);
    }

    private void TryKill(GameObject target)
    {
        if (hasKilled)
        {
            return;
        }

        SoulslikeKnight player = target.GetComponent<SoulslikeKnight>();
        if (player == null)
        {
            player = target.GetComponentInParent<SoulslikeKnight>();
        }

        if (player == null)
        {
            return;
        }

        hasKilled = true;
        player.Kill();
        Invoke(nameof(ResetKillFlag), 1.5f);
    }

    private void ResetKillFlag()
    {
        hasKilled = false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying ? startPosition : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);
    }
#endif
}
