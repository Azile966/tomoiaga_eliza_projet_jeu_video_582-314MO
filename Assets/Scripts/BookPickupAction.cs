using ColliderEventSystem;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BookPickupAction : ActionBase
{
    [SerializeField] private BookCollectionCounter counter;

    private void Awake()
    {
        BoxCollider interactionCollider = GetComponent<BoxCollider>();
        if (interactionCollider == null)
        {
            Debug.LogError("BookPickupAction requires a BoxCollider interaction trigger.", this);
            enabled = false;
            return;
        }

        interactionCollider.enabled = true;
        interactionCollider.isTrigger = true;

        MeshCollider legacyCubeCollider = GetComponent<MeshCollider>();
        if (legacyCubeCollider != null)
        {
            legacyCubeCollider.enabled = false;
        }

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = true;
        body.useGravity = false;
        body.detectCollisions = true;
        Debug.Log(
            $"[BookPickup] Trigger ready on '{name}': enabled={interactionCollider.enabled}, " +
            $"isTrigger={interactionCollider.isTrigger}, rigidbodyKinematic={body.isKinematic}, " +
            $"bounds={interactionCollider.bounds}.",
            this);
    }

    public override void Execute()
    {
        Debug.Log($"[BookPickup] CES Execute reached for '{name}'.", this);

        if (counter == null)
        {
            Debug.LogError("BookPickupAction requires a BookCollectionCounter reference.", this);
            return;
        }

        if (counter.RegisterPickup(gameObject))
        {
            Debug.Log($"[BookPickup] Hiding collected book '{name}'.", this);
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning($"[BookPickup] '{name}' was not collected by the configured counter.", this);
        }
    }
}
