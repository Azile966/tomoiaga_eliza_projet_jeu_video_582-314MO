using ColliderEventSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boss controller for La Voix in Niveau_3:
/// 1) Summoned by the 4 Resonants at scene start.
/// 2) Waits menacingly until the player presses E to rescue Dr. Mara Vellin (doctor_rescued == true).
/// 3) Once awakened, chases the player, attacks with arms, screams periodically, and one-shots at close range.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class LaVoixBoss : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IntVariable playerHp;
    [SerializeField] private BoolVariable doctorRescued;
    [SerializeField] private PlayerHealthBar playerHealthBar;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Animator animator;

    [Header("Summoning & Awakening")]
    [SerializeField] private int requiredSummoners = 4;
    [SerializeField] private bool hideUntilSummoned = true;

    [Header("Combat & Screams")]
    [SerializeField] private float chaseSpeed = 4.6f;
    [SerializeField] private float armAttackRange = 3.2f;
    [SerializeField] private float oneShotRange = 1.9f;
    [SerializeField] private float attackAnimationCooldown = 1.0f;
    [SerializeField] private float minScreamInterval = 5f;
    [SerializeField] private float maxScreamInterval = 9f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private Renderer[] cachedRenderers;
    private Light auraLight;
    private ParticleSystem auraParticles;
    private AudioSource audioSource;
    private AudioClip screamClip;

    private Transform player;
    private int summonCount;
    private bool isSummoned;
    private bool isAwakened;
    private float nextAttackTime;
    private float nextScreamTime;
    private float screamFlashEndTime;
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
        }

        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        SetupAtmosphereAndAudio();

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
    }

    private void Update()
    {
        if (hasKilledPlayer || !isSummoned || characterController == null)
        {
            return;
        }

        UpdateAuraVisuals();

        if (player == null)
        {
            characterController.SimpleMove(Vector3.zero);
            UpdateSpeedAnimation(0f);
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer / distance, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }

        if (!isAwakened)
        {
            characterController.SimpleMove(Vector3.zero);
            UpdateSpeedAnimation(0f);

            if (doctorRescued != null && doctorRescued.RuntimeValue)
            {
                AwakenLaVoix();
            }
            return;
        }

        if (Time.time >= nextScreamTime)
        {
            TriggerScream();
        }

        if (distance <= oneShotRange)
        {
            OneShotPlayer();
            return;
        }

        if (distance <= armAttackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackAnimationCooldown;
            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }
        }

        Vector3 velocity = distance > 0.1f ? (toPlayer / distance) * chaseSpeed : Vector3.zero;
        characterController.SimpleMove(velocity);
        UpdateSpeedAnimation(velocity.magnitude);
    }

    /// <summary>
    /// Called by each Resonant upon completing its summoning ritual.
    /// </summary>
    public void RegisterSummonContribution()
    {
        if (isSummoned)
        {
            return;
        }

        summonCount++;
        if (summonCount >= Mathf.Max(1, requiredSummoners))
        {
            SetSummonedState(true);
            TriggerScream();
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
        screamFlashEndTime = Time.time + 1.1f;

        if (audioSource != null && screamClip != null)
        {
            audioSource.PlayOneShot(screamClip, 1f);
        }

        if (auraParticles != null)
        {
            auraParticles.Emit(24);
        }
    }

    private void OneShotPlayer()
    {
        hasKilledPlayer = true;
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        if (audioSource != null && screamClip != null)
        {
            audioSource.PlayOneShot(screamClip, 1f);
        }

        if (playerHp != null)
        {
            playerHp.RuntimeValue = 0;
        }

        if (playerHealthBar != null)
        {
            playerHealthBar.RefreshDisplay();
        }

        if (doctorRescued != null)
        {
            doctorRescued.RuntimeValue = false;
        }

        SceneManager.LoadScene("Acceuil");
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
        auraLight.color = new Color(0.75f, 0.05f, 0.15f);
        auraLight.range = 10f;
        auraLight.intensity = 2.5f;

        auraParticles = auraObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = auraParticles.main;
        main.startLifetime = 1.2f;
        main.startSpeed = 1.5f;
        main.startSize = 0.25f;
        main.startColor = new Color(0.25f, 0.02f, 0.08f, 0.85f);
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

        screamClip = CreateHorrorScreamClip();
    }

    private static AudioClip CreateHorrorScreamClip()
    {
        const int sampleRate = 22050;
        const float duration = 1.35f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float progress = i / (float)sampleCount;
            float envelope = Mathf.Clamp01(t / 0.08f) * Mathf.Pow(1f - progress, 1.4f);

            float f1 = Mathf.Lerp(520f, 260f, progress) + Mathf.Sin(t * 42f) * 35f;
            float f2 = f1 * 1.49f;
            float noise = (Mathf.PerlinNoise(t * 180f, 0.5f) * 2f - 1f) * 0.45f;

            float wave = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.35f
                       + noise;

            // Echo tail
            int echoDelay = (int)(sampleRate * 0.18f);
            float echo = i >= echoDelay ? samples[i - echoDelay] * 0.4f : 0f;

            samples[i] = Mathf.Clamp((wave * envelope + echo) * 0.8f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("LaVoix_Scream", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }
}
