using UnityEngine;

/// <summary>
/// One-shot trigger zone that advances a ProgressiveEnemySpawner when the player enters.
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class ProgressionTriggerZone : MonoBehaviour
{
    [SerializeField] private ProgressiveEnemySpawner spawner;

    private bool hasTriggered;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered || !other.CompareTag("Player"))
        {
            return;
        }

        hasTriggered = true;
        if (spawner != null)
        {
            spawner.AdvanceWave();
        }
        else
        {
            Debug.LogError("ProgressionTriggerZone is missing a ProgressiveEnemySpawner reference.", this);
        }

        enabled = false;
    }
}
