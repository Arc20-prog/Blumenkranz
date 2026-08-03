using UnityEngine;

/// <summary>
/// Checkpoint trigger. Add a Collider2D with Is Trigger enabled.
/// Optional child SpriteRenderer is tinted when this checkpoint becomes active.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] Transform respawnPoint;
    [SerializeField] SpriteRenderer visual;
    [SerializeField] Color inactiveColor = Color.white;
    [SerializeField] Color activeColor = new Color(0.4f, 1f, 0.45f, 1f);

    public Transform RespawnPoint => respawnPoint != null ? respawnPoint : transform;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        if (visual == null)
        {
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        if (respawnPoint == null)
        {
            respawnPoint = transform;
        }
    }

    private void Awake()
    {
        if (respawnPoint == null)
        {
            respawnPoint = transform;
        }

        if (visual == null)
        {
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        SetActiveVisual(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        SoulslikeKnight player = other.GetComponent<SoulslikeKnight>();
        if (player == null)
        {
            player = other.GetComponentInParent<SoulslikeKnight>();
        }

        if (player == null)
        {
            return;
        }

        EnsureManagerExists();
        CheckpointManager.Instance.SetCheckpoint(this);
    }

    public void SetActiveVisual(bool active)
    {
        if (visual == null)
        {
            return;
        }

        visual.color = active ? activeColor : inactiveColor;
    }

    private static void EnsureManagerExists()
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
}
