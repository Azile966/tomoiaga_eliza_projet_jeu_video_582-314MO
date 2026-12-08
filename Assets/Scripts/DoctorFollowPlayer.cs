using ColliderEventSystem;
using StarterAssets;
using UnityEngine;

public sealed class DoctorFollowPlayer : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private BoolVariable doctorRescued;
    [SerializeField] private bool resetDoctorRescuedOnSceneEntry;
    [SerializeField, Min(0.1f)] private float followDistance = 2.25f;
    [SerializeField, Min(0.1f)] private float followSpeed = 3f;
    [SerializeField, Min(0.05f)] private float smoothTime = 0.25f;

    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private IntVariable playerHp;
    [SerializeField] private Transform visualSkeletonRoot;
    [SerializeField, Min(0f)] private float standingGroundOffset = 0.0981f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MotionSpeedHash = Animator.StringToHash("MotionSpeed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int FreeFallHash = Animator.StringToHash("FreeFall");

    private FirstPersonController playerMovement;
    private CharacterController playerCharacterController;
    private Animator animator;
    private bool isStanding;

    private Vector3 velocity;

    private void Awake()
    {
        if (doctorRescued == null)
        {
            Debug.LogError("DoctorFollowPlayer requires the doctor_rescued BoolVariable.", this);
        }

        if (resetDoctorRescuedOnSceneEntry && doctorRescued != null)
        {
            doctorRescued.RuntimeValue = false;
        }

        bool rescued = doctorRescued != null && doctorRescued.RuntimeValue;

        if (playerHp == null)
        {
            Debug.LogError("DoctorFollowPlayer requires the player_hp IntVariable.", this);
        }
        else
        {
            playerHp.RuntimeValue = 3;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        if (player != null)
        {
            playerMovement = player.GetComponent<FirstPersonController>();
            playerCharacterController = player.GetComponent<CharacterController>();
        }

        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("DoctorFollowPlayer requires an Animator.", this);
        }
        else
        {
            animator.applyRootMotion = false;
            animator.enabled = false;
            if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                Debug.LogError("Dr. Mara requires a valid Humanoid Avatar.", this);
            }

            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogError("Dr. Mara requires a standing and locomotion Animator Controller.", this);
            }
        }

        if (visualSkeletonRoot == null)
        {
            visualSkeletonRoot = transform.Find("Root");
        }

        isStanding = false;

        if (visualSkeletonRoot == null)
        {
            Debug.LogError("DoctorFollowPlayer requires the visual skeleton Root.", this);
        }
        else if (rescued)
        {
            StandUp();
        }
        else
        {
            visualSkeletonRoot.localPosition = new Vector3(0f, 0f, 0.86f);
            visualSkeletonRoot.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        if (player == null)
        {
            Debug.LogError("DoctorFollowPlayer requires a player Transform.", this);
        }
    }

    private void LateUpdate()
    {
        if (doctorRescued == null)
        {
            return;
        }

        if (doctorRescued.RuntimeValue)
        {
            if (interactionPrompt != null && interactionPrompt.activeSelf)
            {
                interactionPrompt.SetActive(false);
            }

            if (!isStanding)
            {
                StandUp();
            }
        }

        if (player == null || !doctorRescued.RuntimeValue)
        {
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance <= followDistance)
        {
            velocity = Vector3.zero;
            UpdateMovementAnimation(0f);
            return;
        }

        Vector3 destination = player.position - toPlayer.normalized * followDistance;
        float groundY;
        if (TryGetGroundY(destination, out groundY))
        {
            destination.y = groundY + standingGroundOffset;
        }
        else
        {
            destination.y = transform.position.y;
        }

        float maxFollowSpeed = GetMaxFollowSpeed();
        transform.position = Vector3.SmoothDamp(
            transform.position,
            destination,
            ref velocity,
            smoothTime,
            maxFollowSpeed,
            Time.deltaTime);

        Vector3 horizontalVelocity = velocity;
        horizontalVelocity.y = 0f;
        UpdateMovementAnimation(horizontalVelocity.magnitude);
    }

    private void StandUp()
    {
        if (visualSkeletonRoot == null)
        {
            return;
        }

        visualSkeletonRoot.localPosition = Vector3.zero;
        visualSkeletonRoot.localRotation = Quaternion.identity;

        if (animator == null
            || animator.runtimeAnimatorController == null
            || animator.avatar == null
            || !animator.avatar.isValid
            || !animator.avatar.isHuman)
        {
            Debug.LogError("Dr. Mara cannot stand without a valid Humanoid Avatar and Animator Controller.", this);
            return;
        }

        animator.applyRootMotion = false;
        animator.enabled = true;
        animator.Rebind();
        animator.SetBool(GroundedHash, true);
        animator.SetBool(JumpHash, false);
        animator.SetBool(FreeFallHash, false);
        animator.SetFloat(SpeedHash, 0f);
        animator.SetFloat(MotionSpeedHash, 0f);
        animator.Update(0f);

        float groundY;
        if (TryGetGroundY(transform.position, out groundY))
        {
            Vector3 position = transform.position;
            position.y = groundY + standingGroundOffset;
            transform.position = position;
        }
        else
        {
            Debug.LogError("DoctorFollowPlayer could not find ground beneath the doctor.", this);
        }

        isStanding = true;
    }

    private float GetMaxFollowSpeed()
    {
        float maxSpeed = playerMovement != null
            ? Mathf.Max(followSpeed, playerMovement.SprintSpeed)
            : followSpeed;

        float playerSpeed = followSpeed;
        if (playerCharacterController != null)
        {
            Vector3 horizontalVelocity = playerCharacterController.velocity;
            horizontalVelocity.y = 0f;
            playerSpeed = Mathf.Max(followSpeed, horizontalVelocity.magnitude);
        }
        else if (playerMovement != null)
        {
            playerSpeed = Mathf.Max(followSpeed, playerMovement.MoveSpeed);
        }

        return Mathf.Clamp(playerSpeed, followSpeed, maxSpeed);
    }

    private void UpdateMovementAnimation(float speed)
    {
        if (animator == null || !animator.enabled)
        {
            return;
        }

        animator.SetBool(GroundedHash, true);
        animator.SetBool(JumpHash, false);
        animator.SetBool(FreeFallHash, false);
        animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        animator.SetFloat(MotionSpeedHash, speed > 0.1f ? 1f : 0f, 0.1f, Time.deltaTime);
    }

    private bool TryGetGroundY(Vector3 position, out float groundY)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            position + Vector3.up * 2f,
            Vector3.down,
            12f,
            ~0,
            QueryTriggerInteraction.Ignore);

        float nearestDistance = float.PositiveInfinity;
        bool foundGround = false;
        groundY = 0f;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].collider.transform;
            if (hits[i].normal.y < 0.5f || hitTransform == transform || hitTransform.IsChildOf(transform))
            {
                continue;
            }

            if (hits[i].distance < nearestDistance)
            {
                nearestDistance = hits[i].distance;
                groundY = hits[i].point.y;
                foundGround = true;
            }
        }

        return foundGround;
    }


    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && doctorRescued != null && !doctorRescued.RuntimeValue && interactionPrompt != null)
        {
            interactionPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

}
