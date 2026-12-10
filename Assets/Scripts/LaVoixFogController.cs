using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class LaVoixFogController : MonoBehaviour
{
    [SerializeField, Min(0f)] private float targetFogDensity = 0.06f;
    [SerializeField, Min(0f)] private float targetFogStartDistance = 3f;
    [SerializeField, Min(0.1f)] private float targetFogEndDistance = 26f;
    [SerializeField, Min(0.1f)] private float transitionDuration = 7f;
    [SerializeField] private bool beginOnSceneStart;
    [SerializeField, Min(0f)] private float rescueHoldFogDensity = 0.04f;
    [SerializeField, Min(0f)] private float rescueHoldFogStartDistance = 2f;
    [SerializeField, Min(0.1f)] private float rescueHoldFogEndDistance = 32f;
    [SerializeField, Min(0.1f)] private float rescueHoldFogReturnDuration = 0.4f;

    private Coroutine fogTransition;
    private FogMode initialFogMode;
    private float initialFogDensity;
    private float initialFogStartDistance;
    private float initialFogEndDistance;
    private float rescueHoldProgress;
    private bool rescueHoldActive;
    private bool rescueHoldCompleted;
    private bool manifestationTransitionStarted;

    private void Awake()
    {
        initialFogMode = RenderSettings.fogMode;
        initialFogDensity = RenderSettings.fogDensity;
        initialFogStartDistance = RenderSettings.fogStartDistance;
        initialFogEndDistance = RenderSettings.fogEndDistance;
    }

    private void Start()
    {
        if (beginOnSceneStart)
        {
            BeginFogTransition();
        }
    }

    private void Update()
    {
        if (manifestationTransitionStarted || rescueHoldCompleted)
        {
            return;
        }

        if (rescueHoldActive)
        {
            rescueHoldProgress = Mathf.Max(rescueHoldProgress, requestedRescueHoldProgress);
        }
        else
        {
            rescueHoldProgress = Mathf.MoveTowards(
                rescueHoldProgress,
                0f,
                Time.deltaTime / rescueHoldFogReturnDuration);
        }

        ApplyRescueHoldFog(rescueHoldProgress);
    }

    private float requestedRescueHoldProgress;

    public void SetRescueHoldProgress(float progress)
    {
        if (manifestationTransitionStarted || rescueHoldCompleted)
        {
            return;
        }

        requestedRescueHoldProgress = Mathf.Clamp01(progress);
        rescueHoldActive = requestedRescueHoldProgress > 0f;
    }

    public void CompleteRescueHold()
    {
        if (manifestationTransitionStarted)
        {
            return;
        }

        rescueHoldCompleted = true;
        rescueHoldProgress = 1f;
        ApplyRescueHoldFog(rescueHoldProgress);
    }

    public void BeginFogTransition()
    {
        manifestationTransitionStarted = true;
        rescueHoldCompleted = true;

        if (fogTransition != null)
        {
            StopCoroutine(fogTransition);
        }

        RenderSettings.fog = true;
        fogTransition = StartCoroutine(TransitionFogSettings());
    }

    private void ApplyRescueHoldFog(float progress)
    {
        if (initialFogMode == FogMode.Linear)
        {
            RenderSettings.fogStartDistance = Mathf.Lerp(
                initialFogStartDistance,
                rescueHoldFogStartDistance,
                progress);
            RenderSettings.fogEndDistance = Mathf.Lerp(
                initialFogEndDistance,
                rescueHoldFogEndDistance,
                progress);
        }
        else
        {
            RenderSettings.fogDensity = Mathf.Lerp(
                initialFogDensity,
                rescueHoldFogDensity,
                progress);
        }
    }

    private IEnumerator TransitionFogSettings()
    {
        float startDensity = RenderSettings.fogDensity;
        float startDistance = RenderSettings.fogStartDistance;
        float endDistance = RenderSettings.fogEndDistance;
        FogMode fogMode = RenderSettings.fogMode;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / transitionDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            if (fogMode == FogMode.Linear)
            {
                RenderSettings.fogStartDistance = Mathf.Lerp(
                    startDistance,
                    targetFogStartDistance,
                    easedProgress);
                RenderSettings.fogEndDistance = Mathf.Lerp(
                    endDistance,
                    targetFogEndDistance,
                    easedProgress);
            }
            else
            {
                RenderSettings.fogDensity = Mathf.Lerp(
                    startDensity,
                    targetFogDensity,
                    easedProgress);
            }

            yield return null;
        }

        if (fogMode == FogMode.Linear)
        {
            RenderSettings.fogStartDistance = targetFogStartDistance;
            RenderSettings.fogEndDistance = targetFogEndDistance;
        }
        else
        {
            RenderSettings.fogDensity = targetFogDensity;
        }

        fogTransition = null;
    }
}
