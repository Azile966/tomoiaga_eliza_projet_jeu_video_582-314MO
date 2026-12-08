using System.Collections;
using ColliderEventSystem;
using UnityEngine;

/// <summary>
/// Controls a Resonant cultist that channels from level start and collapses after La Voix manifests.
/// </summary>
public sealed class ResonantRitual : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private LaVoixBoss laVoix;
    [SerializeField, Min(0.1f)] private float ritualDuration = 1.6f;
    [SerializeField, Min(0.1f)] private float deathDuration = 2.0f;

    [SerializeField] private BoolVariable doctorRescued;

    private static readonly int RitualHash = Animator.StringToHash("Ritual");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private Light ritualLight;
    private bool collapseRequested;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        if (doctorRescued == null)
        {
            Debug.LogError("ResonantRitual requires the doctor_rescued BoolVariable.", this);
        }
    }

    private void Start()
    {
        if (laVoix != null)
        {
            Vector3 lookTarget = laVoix.transform.position - transform.position;
            lookTarget.y = 0f;
            if (lookTarget.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(lookTarget.normalized, Vector3.up);
            }
        }

        CreateRitualGlow();
        StartCoroutine(PerformSummonAndDie());
    }

    public void BeginCollapse()
    {
        if (collapseRequested)
        {
            return;
        }

        if (laVoix == null || !laVoix.IsManifested)
        {
            Debug.LogError("A Resonant can collapse only after La Voix has manifested.", this);
            return;
        }

        collapseRequested = true;
    }


    private void CreateRitualGlow()
    {
        GameObject lightObj = new GameObject("RitualGlow");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.5f, 0.35f);
        ritualLight = lightObj.AddComponent<Light>();
        ritualLight.type = LightType.Point;
        ritualLight.color = new Color(0.85f, 0.1f, 0.25f);
        ritualLight.range = 6f;
        ritualLight.intensity = 3f;
    }

    private IEnumerator PerformSummonAndDie()
    {
        if (animator != null)
        {
            animator.SetBool(RitualHash, true);
        }

        float elapsed = 0f;
        while (!collapseRequested)
        {
            elapsed += Time.deltaTime;
            if (ritualLight != null)
            {
                ritualLight.intensity = 2.5f + Mathf.Sin(elapsed * 12f) * 1.5f;
            }
            yield return null;
        }

        if (animator != null)
        {
            animator.SetBool(RitualHash, false);
            animator.SetTrigger(DieHash);
        }

        Collider[] colliders = GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        if (ritualLight != null)
        {
            ritualLight.enabled = false;
        }

        yield return new WaitForSeconds(deathDuration);
        gameObject.SetActive(false);
    }

    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }
}
