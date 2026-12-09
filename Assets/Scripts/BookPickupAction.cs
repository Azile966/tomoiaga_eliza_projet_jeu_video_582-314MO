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

        ColliderEvent colliderEvent = GetComponent<ColliderEvent>();
        if (colliderEvent != null)
        {
            colliderEvent.enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.transform.root.CompareTag("Player"))
        {
            return;
        }

        Execute();
    }

    public override void Execute()
    {
        if (counter == null)
        {
            Debug.LogError("BookPickupAction requires a BookCollectionCounter reference.", this);
            return;
        }

        bool collected = counter.RegisterPickup(gameObject);
        if (collected)
        {
            gameObject.SetActive(false);
        }
    }
}
