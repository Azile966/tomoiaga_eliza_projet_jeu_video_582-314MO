using System.Collections;
using ColliderEventSystem;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Boss controller for La Voix in Niveau_3:
/// The book floats after Dr. Mara is rescued, then La Voix manifests, waits for the Resonants to collapse,
/// and pursues the player and doctor.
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
    [SerializeField] private float appearanceShakeAmplitude = 12f;
    [SerializeField] private float appearanceShakeFrequency = 6f;
    [SerializeField] private float appearanceShakeDuration = 0.85f;
    [SerializeField] private float attackAnimationCooldown = 1.0f;
    [SerializeField] private float minScreamInterval = 5f;
    [SerializeField] private float maxScreamInterval = 9f;
    [SerializeField] private AudioClip screamClip;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private Renderer[] cachedRenderers;
    private Light auraLight;
    private ParticleSystem auraParticles;
    private AudioSource audioSource;
    private CinemachineBrain cameraBrain;

    private Transform player;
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
    private bool manifestationSequenceStarted;
    private bool pursuitStarted;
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
    }

    private void Update()
    {
        if (!manifestationSequenceStarted && doctorRescued != null && doctorRescued.RuntimeValue)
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

        float playerDistance = GetHorizontalDistanceTo(player);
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

        Vector3 velocity = distance > 0.1f ? (toTarget / distance) * chaseSpeed : Vector3.zero;
        characterController.SimpleMove(velocity);
        UpdateSpeedAnimation(velocity.magnitude);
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
        screamFlashEndTime = Time.time + screamShakeDuration;

        if (GetHorizontalDistanceTo(player) > screamRange)
        {
            PlayScreamAndShake();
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

        PlayScreamAndShake();

        if (playerHp != null)
        {
            playerHp.RuntimeValue = 0;
        }

        if (playerHealthBar != null)
        {
            playerHealthBar.RefreshDisplay();
            playerHealthBar.ShowGameOver();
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

    private void PlayAppearanceEffect()
    {
        PlayScreamAndShake(appearanceShakeAmplitude, appearanceShakeFrequency, appearanceShakeDuration);

        if (playerHealthBar != null)
        {
            playerHealthBar.ApplyLaVoixAppearanceDamage();
        }
        else
        {
            Debug.LogError("LaVoixBoss requires a PlayerHealthBar for the appearance hit effect.", this);
        }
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
