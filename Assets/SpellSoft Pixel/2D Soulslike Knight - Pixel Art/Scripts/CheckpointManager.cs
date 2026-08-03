using UnityEngine;

/// <summary>
/// Scene singleton that stores the active respawn point.
/// Place one in the scene (or it will be created at runtime).
/// </summary>
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    private Vector3 respawnPosition;
    private Checkpoint activeCheckpoint;
    private bool hasRespawnPosition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!hasRespawnPosition)
        {
            SoulslikeKnight player = FindObjectOfType<SoulslikeKnight>();
            if (player != null)
            {
                SetRespawnPosition(player.transform.position);
            }
        }
    }

    public void SetCheckpoint(Checkpoint checkpoint)
    {
        if (checkpoint == null)
        {
            return;
        }

        if (activeCheckpoint == checkpoint)
        {
            return;
        }

        if (activeCheckpoint != null)
        {
            activeCheckpoint.SetActiveVisual(false);
        }

        activeCheckpoint = checkpoint;
        SetRespawnPosition(checkpoint.RespawnPoint.position);
        activeCheckpoint.SetActiveVisual(true);
    }

    public void SetRespawnPosition(Vector3 position)
    {
        respawnPosition = position;
        hasRespawnPosition = true;
    }

    public Vector3 GetRespawnPosition()
    {
        if (hasRespawnPosition)
        {
            return respawnPosition;
        }

        SoulslikeKnight player = FindObjectOfType<SoulslikeKnight>();
        return player != null ? player.transform.position : Vector3.zero;
    }
}
