using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BookCollectionCounter : MonoBehaviour
{
    [SerializeField] private GameObject[] bookPickups = Array.Empty<GameObject>();
    [SerializeField] private AudioClip pickupSound;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.75f;

    private readonly HashSet<GameObject> collectedPickups = new HashSet<GameObject>();
    private TextMeshProUGUI counterLabel;
    private AudioSource pickupAudioSource;
    private int collectedCount;
    private int totalCount;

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

        counterLabel = FindOrCreateCounterLabel(canvas);
        if (counterLabel == null)
        {
            enabled = false;
            return;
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
        else
        {
            Debug.Log(
                $"[BookPickup] Audio ready on '{pickupAudioSource.gameObject.name}': clip='{pickupSound.name}', " +
                $"enabled={pickupAudioSource.isActiveAndEnabled}, volume={pickupAudioSource.volume}, " +
                $"mute={pickupAudioSource.mute}, mixer={(pickupAudioSource.outputAudioMixerGroup == null ? "Default" : pickupAudioSource.outputAudioMixerGroup.name)}.",
                this);
        }

        RefreshDisplay();
        Debug.Log(
            $"[BookPickup] Objective UI ready: canvasEnabled={canvas.enabled}, renderMode={canvas.renderMode}, " +
            $"textEnabled={counterLabel.enabled}, font='{counterLabel.font.name}', text='{counterLabel.text}'.",
            this);
    }

    public bool RegisterPickup(GameObject pickup)
    {
        Debug.Log($"[BookPickup] RegisterPickup reached for '{(pickup != null ? pickup.name : "null")}'.", this);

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
            Debug.LogWarning($"[BookPickup] Ignored duplicate pickup '{pickup.name}'.", this);
            return false;
        }

        collectedCount++;
        RefreshDisplay();
        Debug.Log($"[BookPickup] Registered '{pickup.name}': {collectedCount}/{totalCount}.", this);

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
            string mixerRoute = pickupAudioSource.outputAudioMixerGroup == null
                ? "Default"
                : pickupAudioSource.outputAudioMixerGroup.name;
            Debug.Log(
                $"[BookPickup] PlayOneShot requested: clip='{pickupSound.name}', source='{pickupAudioSource.gameObject.name}', " +
                $"enabled={pickupAudioSource.isActiveAndEnabled}, volume={pickupAudioSource.volume}, " +
                $"pickupVolume={pickupVolume}, mute={pickupAudioSource.mute}, mixer={mixerRoute}, " +
                $"isPlaying={pickupAudioSource.isPlaying}.",
                this);
        }

        return true;
    }

    private TextMeshProUGUI FindOrCreateCounterLabel(Canvas canvas)
    {
        Transform existingTransform = canvas.transform.Find("BookCounterText");
        TextMeshProUGUI label;
        if (existingTransform != null)
        {
            label = existingTransform.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            GameObject labelObject = new GameObject(
                "BookCounterText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(canvas.transform, false);
            label = labelObject.GetComponent<TextMeshProUGUI>();
        }

        if (label == null)
        {
            Debug.LogError("BookCounterText must have a TextMeshProUGUI component.", this);
            return null;
        }

        if (label.font == null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        if (label.font == null)
        {
            Debug.LogError("Book counter UI requires a valid TextMeshPro font asset.", this);
            return null;
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.one;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = Vector2.one;
        labelRect.anchoredPosition = new Vector2(-24f, -24f);
        labelRect.sizeDelta = new Vector2(480f, 90f);
        label.gameObject.SetActive(true);
        label.enabled = true;
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.TopRight;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private void RefreshDisplay()
    {
        if (counterLabel != null)
        {
            counterLabel.text = collectedCount >= totalCount
                ? "ALL BOOKS COLLECTED!"
                : $"BOOKS COLLECTED: {collectedCount}/{totalCount}\nFind all {totalCount} books to continue.";
        }
    }
}
