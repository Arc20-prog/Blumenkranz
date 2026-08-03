using UnityEngine;

/// <summary>
/// Kill the player on contact. Put this on a trap GameObject with a Collider2D
/// (Is Trigger recommended). Can kill again after the player respawns.
/// </summary>
public class Trap : MonoBehaviour
{
    [SerializeField] float killCooldown = 1.5f;

    private float nextKillTime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKill(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryKill(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryKill(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryKill(collision.gameObject);
    }

    private void TryKill(GameObject target)
    {
        if (Time.time < nextKillTime)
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

        nextKillTime = Time.time + killCooldown;
        player.Kill();
    }
}
