using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BookCollectionCounter : MonoBehaviour
{
    [SerializeField] private GameObject[] bookPickups = Array.Empty<GameObject>();
    [SerializeField] private AudioClip pickupSound;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.75f;

    private readonly HashSet<GameObject> collectedPickups = new HashSet<GameObject>();
    private AudioSource pickupAudioSource;
    private int collectedCount;
    private int totalCount;

    public int CollectedCount
    {
        get { return collectedCount; }
    }

    public int TotalCount
    {
        get { return totalCount; }
    }

    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("BookCollectionCounter must be attached to the Niveau_2 HUD Canvas.", this);
            enabled = false;
            return;
        }

        canvas.enabled = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 10;
        canvas.transform.localScale = Vector3.one;

        if (bookPickups == null || bookPickups.Length == 0)
        {
            Debug.LogError("BookCollectionCounter requires references to the scene's book pickups.", this);
            enabled = false;
            return;
        }

        totalCount = bookPickups.Length;
        collectedCount = 0;
        collectedPickups.Clear();
        for (int i = 0; i < bookPickups.Length; i++)
        {
            if (bookPickups[i] == null)
            {
                Debug.LogError($"Book pickup reference {i} is missing.", this);
            }
        }

        pickupAudioSource = GetComponent<AudioSource>();
        if (pickupAudioSource == null)
        {
            pickupAudioSource = gameObject.AddComponent<AudioSource>();
        }

        pickupAudioSource.enabled = true;
        pickupAudioSource.playOnAwake = false;
        pickupAudioSource.loop = false;
        pickupAudioSource.volume = 1f;
        pickupAudioSource.mute = false;
        pickupAudioSource.spatialBlend = 0f;
        pickupAudioSource.outputAudioMixerGroup = null;
        pickupAudioSource.clip = pickupSound;
        if (pickupSound == null)
        {
            Debug.LogError("BookCollectionCounter requires an existing pickup sound clip.", this);
        }
    }

    public bool RegisterPickup(GameObject pickup)
    {
        if (pickup == null)
        {
            Debug.LogError("BookCollectionCounter received a null pickup.", this);
            return false;
        }

        bool isConfiguredPickup = false;
        for (int i = 0; i < bookPickups.Length; i++)
        {
            if (bookPickups[i] == pickup)
            {
                isConfiguredPickup = true;
                break;
            }
        }

        if (!isConfiguredPickup)
        {
            Debug.LogError($"BookCollectionCounter received unconfigured pickup '{pickup.name}'.", this);
            return false;
        }

        if (!collectedPickups.Add(pickup))
        {
            return false;
        }

        collectedCount++;
        ObjectiveDisplay objectiveDisplay = GetComponent<ObjectiveDisplay>();
        if (objectiveDisplay != null)
        {
            objectiveDisplay.RefreshBookProgress();
        }

        if (pickupSound == null)
        {
            Debug.LogError("BookCollectionCounter cannot play pickup audio because pickupSound is missing.", this);
        }
        else if (pickupAudioSource == null || !pickupAudioSource.isActiveAndEnabled)
        {
            Debug.LogError("BookCollectionCounter cannot play pickup audio because its AudioSource is inactive.", this);
        }
        else
        {
            pickupAudioSource.PlayOneShot(pickupSound, pickupVolume);
        }

        return true;
    }
}
