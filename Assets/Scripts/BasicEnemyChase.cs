using ColliderEventSystem;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class BasicEnemyChase : MonoBehaviour
{
    [SerializeField] private IntVariable playerHp;
    [SerializeField] private PlayerHealthBar playerHealthBar;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Animator animator;
    [SerializeField] private AudioClip walkingFootstepClip;
    [SerializeField, Range(0f, 1f)] private float walkingFootstepVolume = 0.18f;
    [SerializeField] private float detectionDistance = 12f;
    [SerializeField] private float attackDistance = 1.5f;
    [SerializeField] private float moveSpeed = 2.2f;
    [SerializeField] private float attackCooldown = 1f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private Transform player;
    private AudioSource walkingAudioSource;
    private bool canPlayFootsteps;
    private float nextAttackTime;

    private void Awake()
    {
        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        if (characterController == null)
        {
            Debug.LogError("BasicEnemyChase requires a CharacterController.", this);
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
        else
        {
            Debug.LogError("BasicEnemyChase requires an Animator for footstep animation events.", this);
        }

        InitializeFootstepAudio();
    }

    private void Start()
    {
        if (playerHp == null)
        {
            Debug.LogError("BasicEnemyChase requires the player_hp IntVariable.", this);
        }

        if (playerHealthBar == null)
        {
            Debug.LogError("BasicEnemyChase requires the PlayerHealthBar component.", this);
        }

        FindPlayer();
    }

    private void Update()
    {
        if (characterController == null)
        {
            StopFootstepAudio();
            return;
        }

        if (player == null)
        {
            characterController.SimpleMove(Vector3.zero);
            UpdateMovementAnimation(0f);
            UpdateFootstepAudio(0f);
            return;
        }

        Vector3 directionToPlayer = player.position - transform.position;
        directionToPlayer.y = 0f;
        float distanceToPlayer = directionToPlayer.magnitude;
        Vector3 horizontalVelocity = Vector3.zero;

        if (distanceToPlayer <= detectionDistance)
        {
            if (distanceToPlayer > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(directionToPlayer / distanceToPlayer, Vector3.up);
            }

            if (distanceToPlayer > attackDistance)
            {
                Vector3 direction = directionToPlayer / distanceToPlayer;
                horizontalVelocity = direction * moveSpeed;
            }
            else
            {
                TryAttack();
            }
        }

        characterController.SimpleMove(horizontalVelocity);
        Vector3 actualVelocity = characterController.velocity;
        actualVelocity.y = 0f;
        UpdateMovementAnimation(horizontalVelocity.magnitude);
        UpdateFootstepAudio(actualVelocity.magnitude);
    }

    private void OnDisable()
    {
        StopFootstepAudio();
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("BasicEnemyChase could not find a GameObject tagged Player.", this);
            return;
        }

        player = playerObject.transform;
    }

    private void TryAttack()
    {
        if (playerHp == null || playerHealthBar == null || Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        playerHp.RuntimeValue = Mathf.Max(0, playerHp.RuntimeValue - 1);
        playerHealthBar.RefreshDisplay();

        if (playerHp.RuntimeValue == 0)
        {
            playerHealthBar.ShowGameOver();
        }
    }

    private void UpdateMovementAnimation(float speed)
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        }
    }

    private void InitializeFootstepAudio()
    {
        AudioSource[] existingSources = GetComponents<AudioSource>();
        for (int i = 0; i < existingSources.Length; i++)
        {
            if (existingSources[i].clip == walkingFootstepClip && walkingFootstepClip != null)
            {
                walkingAudioSource = existingSources[i];
                break;
            }
        }

        if (walkingAudioSource == null)
        {
            for (int i = 0; i < existingSources.Length; i++)
            {
                if (existingSources[i].clip == null)
                {
                    walkingAudioSource = existingSources[i];
                    break;
                }
            }
        }

        if (walkingAudioSource == null)
        {
            walkingAudioSource = gameObject.AddComponent<AudioSource>();
        }

        if (walkingFootstepClip == null)
        {
            Debug.LogError("BasicEnemyChase requires a walking footstep clip.", this);
            return;
        }

        EntityId entityId = GetEntityId();
        System.Random variation = new System.Random(entityId.GetHashCode());
        walkingAudioSource.enabled = true;
        walkingAudioSource.clip = walkingFootstepClip;
        walkingAudioSource.playOnAwake = false;
        walkingAudioSource.loop = true;
        walkingAudioSource.spatialBlend = 1f;
        walkingAudioSource.dopplerLevel = 0f;
        walkingAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        walkingAudioSource.minDistance = 1f;
        walkingAudioSource.maxDistance = 18f;
        walkingAudioSource.pitch = 0.92f + (float)variation.NextDouble() * 0.16f;
        walkingAudioSource.volume = walkingFootstepVolume * (0.9f + (float)variation.NextDouble() * 0.2f);
        walkingAudioSource.Stop();
    }

    public void OnFootstep()
    {
        if (!canPlayFootsteps || walkingAudioSource == null || walkingAudioSource.isPlaying)
        {
            return;
        }

        walkingAudioSource.Play();
    }

    private void UpdateFootstepAudio(float horizontalSpeed)
    {
        if (walkingAudioSource == null)
        {
            return;
        }

        bool shouldPlay = horizontalSpeed > 0.1f
            && characterController != null
            && characterController.isGrounded
            && Time.timeScale > 0f;
        canPlayFootsteps = shouldPlay;

        if (shouldPlay)
        {
            if (!walkingAudioSource.isPlaying)
            {
                walkingAudioSource.Play();
            }
        }
        else
        {
            StopFootstepAudio();
        }
    }

    private void StopFootstepAudio()
    {
        canPlayFootsteps = false;
        if (walkingAudioSource != null && walkingAudioSource.isPlaying)
        {
            walkingAudioSource.Stop();
        }
    }

    private void OnLand(AnimationEvent animationEvent) { }
}
