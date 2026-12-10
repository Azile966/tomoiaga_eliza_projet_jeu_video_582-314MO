using System.Collections;
using ColliderEventSystem;
using StarterAssets;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Handles La Voix's Niveau_3 manifestation and Niveau_2 après 3 house-exit pursuit.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class LaVoixBoss : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IntVariable playerHp;
    [SerializeField] private BoolVariable doctorRescued;
    [SerializeField] private PlayerHealthBar playerHealthBar;
    [SerializeField] private Transform doctor;
    [SerializeField] private CinemachineBasicMultiChannelPerlin cameraNoise;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform ritualBook;
    [SerializeField] private ResonantRitual[] resonants;
    [SerializeField, Min(0.1f)] private float bookFloatDuration = 3f;
    [SerializeField, Min(0f)] private float bookFloatHeight = 1.4f;
    [SerializeField, Min(0f)] private float revealDuration = 0.8f;

    [Header("House-exit pursuit")]
    [SerializeField] private bool waitForHouseExit;
    [SerializeField] private Collider startingHouseFloor;
    [SerializeField] private bool matchPlayerMovementSpeed;

    [Header("Summoning & Awakening")]
    [SerializeField] private int requiredSummoners = 4;
    [SerializeField] private bool hideUntilSummoned = true;

    [Header("Combat & Screams")]
    [SerializeField] private float chaseSpeed = 4.6f;
    [SerializeField] private float armAttackRange = 3.2f;
    [SerializeField] private float oneShotRange = 1.9f;
    [SerializeField] private float screamRange = 12f;
    [SerializeField] private float screamShakeAmplitude = 5f;
    [SerializeField] private float screamShakeFrequency = 3.5f;
    [SerializeField] private float screamShakeDuration = 1.2f;
    [SerializeField] private float closeScreamShakeAmplitude = 10f;
    [SerializeField] private float closeScreamShakeFrequency = 7f;
    [SerializeField] private float closeScreamShakeDuration = 1f;
    [SerializeField, Min(0.1f)] private float screamDisorientationDuration = 1f;
    [SerializeField, Range(0f, 1f)] private float screamMovementSpeedMultiplier = 0.35f;
    [SerializeField] private float appearanceShakeAmplitude = 12f;
    [SerializeField] private float appearanceShakeFrequency = 6f;
    [SerializeField] private float appearanceShakeDuration = 0.85f;
    [SerializeField] private float attackAnimationCooldown = 1.0f;
    [SerializeField] private float minScreamInterval = 5f;
    [SerializeField] private float maxScreamInterval = 9f;
    [SerializeField] private AudioClip screamClip;
    [SerializeField, Range(0f, 1f)] private float screamSourceVolume = 0.2f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private Renderer[] cachedRenderers;
    private Light auraLight;
    private ParticleSystem auraParticles;
    private AudioSource audioSource;
    private CinemachineBrain cameraBrain;
    private LaVoixFogController fogController;

    private Transform player;
    private FirstPersonController playerMovement;
    private CharacterController playerCharacterController;
    private int summonCount;
    private bool isSummoned;
    private bool isAwakened;
    private float nextAttackTime;
    private float nextScreamTime;
    private float screamFlashEndTime;
    private float baseCameraNoiseAmplitude;
    private float baseCameraNoiseFrequency;
    private bool baseCameraBrainIgnoreTimeScale;
    private Coroutine cameraShakeCoroutine;
    private Coroutine damageDisorientationCoroutine;
    private Vector3 damageDisplacement;
    private float originalMovementSpeedMultiplier = 1f;
    private bool hasMovementSpeedOverride;
    private bool manifestationSequenceStarted;
    private bool pursuitStarted;
    private bool houseExitPursuitStarted;
    private bool appearanceEffectTriggered;
    private Material bookEmissionMaterial;
    private Light bookGlowLight;

    public bool IsManifested
    {
        get { return isSummoned; }
    }
    private bool hasKilledPlayer;

    private void Awake()
    {
        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.fireEvents = false;
        }

        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        fogController = GetComponent<LaVoixFogController>();
        SetupAtmosphereAndAudio();

        if (cameraNoise != null)
        {
            baseCameraNoiseAmplitude = cameraNoise.AmplitudeGain;
            baseCameraNoiseFrequency = cameraNoise.FrequencyGain;

            cameraBrain = FindObjectOfType<CinemachineBrain>();
            if (cameraBrain != null)
            {
                baseCameraBrainIgnoreTimeScale = cameraBrain.IgnoreTimeScale;
            }
        }
        else
        {
            Debug.LogError("LaVoixBoss requires the player's Cinemachine noise component.", this);
        }

        if (hideUntilSummoned && requiredSummoners > 0)
        {
            SetSummonedState(false);
        }
        else
        {
            SetSummonedState(true);
        }
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerMovement = playerObject.GetComponent<FirstPersonController>();
            playerCharacterController = playerObject.GetComponent<CharacterController>();
        }
        else
        {
            Debug.LogError("LaVoixBoss could not find a GameObject tagged Player.", this);
        }

        if (doctor == null)
        {
            DoctorFollowPlayer doctorFollow = FindObjectOfType<DoctorFollowPlayer>();
            if (doctorFollow != null)
            {
                doctor = doctorFollow.transform;
            }
            else
            {
                Debug.LogError("LaVoixBoss could not find Dr. Mara Vellin.", this);
            }
        }

        if (waitForHouseExit && startingHouseFloor == null)
        {
            Debug.LogError("LaVoixBoss requires the starting house floor to detect the house exit.", this);
        }
    }

    private void CheckForHouseExit()
    {
        if (player == null || doctor == null || doctorRescued == null ||
            !doctorRescued.RuntimeValue || startingHouseFloor == null)
        {
            return;
        }

        Bounds houseBounds = startingHouseFloor.bounds;
        if (ContainsHorizontalPoint(houseBounds, player.position) ||
            ContainsHorizontalPoint(houseBounds, doctor.position))
        {
            return;
        }

        houseExitPursuitStarted = true;
        doctor = null;
        SetSummonedState(true);
        BeginPursuit();
    }

    private static bool ContainsHorizontalPoint(Bounds bounds, Vector3 position)
    {
        return position.x >= bounds.min.x && position.x <= bounds.max.x &&
               position.z >= bounds.min.z && position.z <= bounds.max.z;
    }

    private void Update()
    {
        if (waitForHouseExit && !houseExitPursuitStarted)
        {
            CheckForHouseExit();
        }

        if (!waitForHouseExit && !manifestationSequenceStarted && doctorRescued != null && doctorRescued.RuntimeValue)
        {
            manifestationSequenceStarted = true;
            if (ritualBook == null)
            {
                Debug.LogError("LaVoixBoss requires the ritual book Transform.", this);
                return;
            }

            if (resonants == null || resonants.Length != Mathf.Max(1, requiredSummoners))
            {
                Debug.LogError("LaVoixBoss requires references to all ritual Resonants.", this);
                return;
            }

            StartCoroutine(PerformManifestationSequence());
        }

        if (hasKilledPlayer || !isSummoned || characterController == null)
        {
            return;
        }

        UpdateAuraVisuals();

        if (!pursuitStarted)
        {
            UpdateSpeedAnimation(0f);
            return;
        }

        Transform target = GetClosestPursuitTarget();
        if (target == null)
        {
            characterController.SimpleMove(Vector3.zero);
            UpdateSpeedAnimation(0f);
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toTarget / distance, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }

        if (Time.time >= nextScreamTime)
        {
            TriggerScream();
            if (hasKilledPlayer)
            {
                return;
            }
        }

        float playerDistance = GetDistanceTo(player);
        if (playerDistance <= oneShotRange)
        {
            OneShotPlayer();
            return;
        }

        if (playerDistance <= armAttackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackAnimationCooldown;
            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }
        }

        Vector3 velocity = distance > 0.1f ? (toTarget / distance) * GetPursuitSpeed() : Vector3.zero;
        characterController.SimpleMove(velocity);
        UpdateSpeedAnimation(velocity.magnitude);
    }

    private float GetPursuitSpeed()
    {
        if (!matchPlayerMovementSpeed || playerMovement == null || playerCharacterController == null)
        {
            return chaseSpeed;
        }

        Vector3 playerVelocity = playerCharacterController.velocity;
        playerVelocity.y = 0f;
        float currentPlayerSpeed = playerVelocity.magnitude;
        if (currentPlayerSpeed < 0.1f)
        {
            currentPlayerSpeed = playerMovement.MoveSpeed;
        }

        return Mathf.Min(chaseSpeed, playerMovement.SprintSpeed, currentPlayerSpeed);
    }

    private Transform GetClosestPursuitTarget()
    {
        if (player == null)
        {
            return doctor;
        }

        if (doctor == null)
        {
            return player;
        }

        return GetHorizontalDistanceTo(doctor) < GetHorizontalDistanceTo(player) ? doctor : player;
    }

    private float GetHorizontalDistanceTo(Transform target)
    {
        if (target == null)
        {
            return float.PositiveInfinity;
        }

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private float GetDistanceTo(Transform target)
    {
        return target == null ? float.PositiveInfinity : Vector3.Distance(transform.position, target.position);
    }

    /// <summary>
    /// Called by each Resonant upon completing its summoning ritual.
    /// </summary>
    public void RegisterSummonContribution()
    {
        if (isSummoned || manifestationSequenceStarted)
        {
            return;
        }

        summonCount++;
        if (summonCount >= Mathf.Max(1, requiredSummoners) && doctorRescued != null && doctorRescued.RuntimeValue)
        {
            manifestationSequenceStarted = true;
            StartCoroutine(PerformManifestationSequence());
        }
    }

    private IEnumerator PerformManifestationSequence()
    {
        Renderer bookRenderer = ritualBook.GetComponent<Renderer>();
        if (bookRenderer == null)
        {
            Debug.LogError("The ritual book requires a Renderer.", this);
            yield break;
        }

        bookEmissionMaterial = bookRenderer.material;
        if (bookEmissionMaterial != null && bookEmissionMaterial.HasProperty("_EmissionColor"))
        {
            bookEmissionMaterial.EnableKeyword("_EMISSION");
            bookEmissionMaterial.SetColor("_EmissionColor", Color.black);
        }
        else
        {
            Debug.LogError("The ritual book material does not support emission.", this);
        }

        GameObject glowObject = new GameObject("RitualBookBlueGlow");
        glowObject.transform.SetParent(ritualBook, false);
        bookGlowLight = glowObject.AddComponent<Light>();
        bookGlowLight.type = LightType.Point;
        bookGlowLight.color = new Color(0.1f, 0.45f, 1f);
        bookGlowLight.range = 3f;
        bookGlowLight.intensity = 0f;

        Vector3 startPosition = ritualBook.position;
        Vector3 finalPosition = startPosition + Vector3.up * bookFloatHeight;
        Quaternion startRotation = ritualBook.rotation;
        Quaternion finalRotation = startRotation * Quaternion.Euler(0f, 22f, 0f);
        float elapsed = 0f;

        while (elapsed < bookFloatDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / bookFloatDuration);
            float easedT = t * t * (3f - 2f * t);
            ritualBook.position = Vector3.Lerp(startPosition, finalPosition, easedT);
            ritualBook.rotation = Quaternion.Slerp(startRotation, finalRotation, easedT);
            UpdateBookGlow(easedT);
            yield return null;
        }

        ritualBook.position = finalPosition;
        ritualBook.rotation = finalRotation;
        UpdateBookGlow(1f);
        ManifestAt(finalPosition);

        yield return new WaitForSeconds(revealDuration);

        for (int i = 0; i < resonants.Length; i++)
        {
            if (resonants[i] == null)
            {
                Debug.LogError("LaVoixBoss has a missing Resonant reference at index " + i + ".", this);
                continue;
            }

            resonants[i].BeginCollapse();
        }

        bool resonantsRemainActive = true;
        while (resonantsRemainActive)
        {
            resonantsRemainActive = false;
            for (int i = 0; i < resonants.Length; i++)
            {
                if (resonants[i] != null && resonants[i].gameObject.activeInHierarchy)
                {
                    resonantsRemainActive = true;
                    break;
                }
            }

            if (resonantsRemainActive)
            {
                yield return null;
            }
        }

        BeginPursuit();
    }

    private void UpdateBookGlow(float strength)
    {
        if (bookEmissionMaterial != null && bookEmissionMaterial.HasProperty("_EmissionColor"))
        {
            Color emission = new Color(0.08f, 0.35f, 1f) * (strength * 2.5f);
            bookEmissionMaterial.SetColor("_EmissionColor", emission);
        }

        if (bookGlowLight != null)
        {
            bookGlowLight.intensity = strength * 2f;
        }
    }

    public void ManifestAt(Vector3 position)
    {
        if (isSummoned || appearanceEffectTriggered)
        {
            return;
        }

        appearanceEffectTriggered = true;
        transform.position = position;
        SetSummonedState(true);
        if (fogController != null)
        {
            fogController.BeginFogTransition();
        }

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        PlayAppearanceEffect();
    }

    public void BeginPursuit()
    {
        if (!isSummoned)
        {
            Debug.LogError("La Voix cannot pursue before manifesting.", this);
            return;
        }

        pursuitStarted = true;
        isAwakened = true;
        if (characterController != null)
        {
            characterController.enabled = true;
        }

        nextScreamTime = Time.time + Random.Range(minScreamInterval, maxScreamInterval);
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }
    }


    private void AwakenLaVoix()
    {
        isAwakened = true;
        TriggerScream();
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }
    }

    private void SetSummonedState(bool active)
    {
        isSummoned = active;
        if (characterController != null)
        {
            characterController.enabled = active;
        }

        if (cachedRenderers != null)
        {
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null)
                {
                    cachedRenderers[i].enabled = active;
                }
            }
        }

        if (auraLight != null)
        {
            auraLight.enabled = active;
        }

        if (auraParticles != null)
        {
            if (active) auraParticles.Play();
            else auraParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void TriggerScream()
    {
        nextScreamTime = Time.time + Random.Range(minScreamInterval, maxScreamInterval);

        if (GetDistanceTo(player) > screamRange)
        {
            PlayScreamAndShake();
            StartScreamDisorientation(screamDisorientationDuration, 2.5f, 4f, 0.08f, 0.15f);
        }

        if (auraParticles != null)
        {
            auraParticles.Emit(24);
        }

    }

    private void OneShotPlayer()
    {
        if (hasKilledPlayer)
        {
            return;
        }

        CompleteOneShotAttack();
    }

    private void CompleteOneShotAttack()
    {
        if (hasKilledPlayer)
        {
            return;
        }

        hasKilledPlayer = true;
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        PlayScreamAndShake(closeScreamShakeAmplitude, closeScreamShakeFrequency, closeScreamShakeDuration);
        StartScreamDisorientation(screamDisorientationDuration, 5f, 8f, 0.2f, 0.3f);

        if (playerHp != null)
        {
            playerHp.RuntimeValue = 0;
        }

        if (playerHealthBar != null)
        {
            playerHealthBar.RefreshDisplay();
            playerHealthBar.ShowGameOver();
            playerHealthBar.ApplyLaVoixAppearanceDamage();
        }
        else
        {
            Debug.LogError("LaVoixBoss requires a PlayerHealthBar to show the death screen.", this);
        }

        if (doctorRescued != null)
        {
            doctorRescued.RuntimeValue = false;
        }
    }

    private void PlayScreamAndShake()
    {
        PlayScreamAndShake(screamShakeAmplitude, screamShakeFrequency, screamShakeDuration);
    }

    private void StartScreamDisorientation(
        float duration,
        float minTilt,
        float maxTilt,
        float minOffset,
        float maxOffset)
    {
        if (damageDisorientationCoroutine != null)
        {
            StopCoroutine(damageDisorientationCoroutine);
            RestoreDamageDisorientation();
        }

        damageDisorientationCoroutine = StartCoroutine(
            DamageDisorientation(duration, minTilt, maxTilt, minOffset, maxOffset));
    }

    private IEnumerator DamageDisorientation(
        float duration,
        float minTilt,
        float maxTilt,
        float minOffset,
        float maxOffset)
    {
        damageDisplacement = Vector3.zero;
        if (playerMovement != null)
        {
            originalMovementSpeedMultiplier = playerMovement.TemporaryMovementSpeedMultiplier;
            hasMovementSpeedOverride = true;
            playerMovement.TemporaryMovementSpeedMultiplier =
                originalMovementSpeedMultiplier * screamMovementSpeedMultiplier;
        }

        Vector3 side = player != null ? player.right : transform.right;
        side.y = 0f;
        side.Normalize();
        float sideSign = Random.value < 0.5f ? -1f : 1f;
        side *= sideSign;
        float displacement = Random.Range(minOffset, maxOffset);
        float tilt = Random.Range(minTilt, maxTilt) * sideSign;
        const float slowdownRecoveryStart = 0.75f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            float envelope = Mathf.Sin(progress * Mathf.PI);
            if (playerMovement != null)
            {
                playerMovement.CameraRollOffset = tilt * envelope;
                if (screamMovementSpeedMultiplier > 0f && progress >= slowdownRecoveryStart)
                {
                    float recoveryProgress = (progress - slowdownRecoveryStart) / (1f - slowdownRecoveryStart);
                    playerMovement.TemporaryMovementSpeedMultiplier = Mathf.Lerp(
                        originalMovementSpeedMultiplier * screamMovementSpeedMultiplier,
                        originalMovementSpeedMultiplier,
                        Mathf.SmoothStep(0f, 1f, recoveryProgress));
                }
            }

            if (player != null && playerCharacterController != null && playerCharacterController.enabled)
            {
                float displacementProgress = progress < 0.25f
                    ? Mathf.SmoothStep(0f, 1f, progress / 0.25f)
                    : 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.25f) / 0.75f);
                float currentOffset = Vector3.Dot(damageDisplacement, side);
                Vector3 positionBeforeMove = player.position;
                playerCharacterController.Move(side * (displacement * displacementProgress - currentOffset));
                damageDisplacement += player.position - positionBeforeMove;
            }

            elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            yield return null;
        }

        RestoreDamageDisorientation();
        damageDisorientationCoroutine = null;
    }

    private void RestoreDamageDisorientation()
    {
        if (playerMovement != null)
        {
            playerMovement.CameraRollOffset = 0f;
            if (hasMovementSpeedOverride)
            {
                playerMovement.TemporaryMovementSpeedMultiplier = originalMovementSpeedMultiplier;
                hasMovementSpeedOverride = false;
            }
        }

        if (player != null && playerCharacterController != null &&
            playerCharacterController.enabled && damageDisplacement.sqrMagnitude > 0.000001f)
        {
            Vector3 positionBeforeMove = player.position;
            playerCharacterController.Move(-damageDisplacement);
            damageDisplacement += player.position - positionBeforeMove;
        }

        damageDisplacement = Vector3.zero;
    }

    private void PlayAppearanceEffect()
    {
        PlayScreamAndShake(appearanceShakeAmplitude, appearanceShakeFrequency, appearanceShakeDuration);
    }

    private void PlayScreamAndShake(float amplitude, float frequency, float duration)
    {
        screamFlashEndTime = Time.time + duration;

        if (audioSource != null && screamClip != null)
        {
            audioSource.Stop();
            audioSource.PlayOneShot(screamClip, 1f);
        }
        else
        {
            Debug.LogError("LaVoixBoss requires an AudioSource and assigned scream clip.", this);
        }

        if (cameraNoise == null)
        {
            return;
        }

        if (cameraShakeCoroutine != null)
        {
            StopCoroutine(cameraShakeCoroutine);
        }

        duration = Mathf.Max(0.01f, duration);
        if (cameraBrain != null)
        {
            cameraBrain.IgnoreTimeScale = true;
        }

        cameraShakeCoroutine = StartCoroutine(ShakeCameraForScream(amplitude, frequency, duration));
    }

    private IEnumerator ShakeCameraForScream(float amplitude, float frequency, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            float strength = 1f - easedProgress;
            cameraNoise.AmplitudeGain = Mathf.Lerp(baseCameraNoiseAmplitude, amplitude, strength);
            cameraNoise.FrequencyGain = Mathf.Lerp(baseCameraNoiseFrequency, frequency, strength);
            elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            yield return null;
        }

        cameraNoise.AmplitudeGain = baseCameraNoiseAmplitude;
        cameraNoise.FrequencyGain = baseCameraNoiseFrequency;
        if (cameraBrain != null)
        {
            cameraBrain.IgnoreTimeScale = baseCameraBrainIgnoreTimeScale;
        }

        cameraShakeCoroutine = null;
    }

    private void UpdateSpeedAnimation(float speed)
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        }
    }

    private void UpdateAuraVisuals()
    {
        if (auraLight == null)
        {
            return;
        }

        float baseIntensity = isAwakened ? 4.5f : 2.0f;
        float pulse = Mathf.Sin(Time.time * (isAwakened ? 9f : 3f)) * 1.2f;
        float screamBoost = Time.time < screamFlashEndTime ? 4.5f : 0f;
        auraLight.intensity = baseIntensity + pulse + screamBoost;
    }

    private void SetupAtmosphereAndAudio()
    {
        GameObject auraObj = new GameObject("LaVoix_DistortionAura");
        auraObj.transform.SetParent(transform, false);
        auraObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);

        auraLight = auraObj.AddComponent<Light>();
        auraLight.type = LightType.Point;
        auraLight.color = new Color(0.1f, 0.4f, 1f);
        auraLight.range = 10f;
        auraLight.intensity = 2.5f;

        auraParticles = auraObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = auraParticles.main;
        main.startLifetime = 1.2f;
        main.startSpeed = 1.5f;
        main.startSize = 0.25f;
        main.startColor = new Color(0.08f, 0.35f, 1f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.ShapeModule shape = auraParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.7f;

        ParticleSystemRenderer particleRenderer = auraObj.GetComponent<ParticleSystemRenderer>();
        if (particleRenderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Particles/Standard Unlit");
            }
            if (shader != null)
            {
                particleRenderer.sharedMaterial = new Material(shader);
            }
        }

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.volume = screamSourceVolume;
        audioSource.spatialBlend = 0.75f;
        audioSource.minDistance = 4f;
        audioSource.maxDistance = 45f;
        audioSource.playOnAwake = false;

        if (screamClip == null)
        {
            Debug.LogError("LaVoixBoss requires an assigned scream clip.", this);
        }
    }

    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }
}
