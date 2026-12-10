using System.Reflection;
using ColliderEventSystem;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(ColliderEvent))]
public sealed class DoctorRescueProgressBar : MonoBehaviour
{
    // CES exposes the configured duration but keeps its live hold timer private.
    private static readonly FieldInfo HoldTimerField = typeof(ColliderEventBase).GetField(
        "m_HoldTimer",
        BindingFlags.Instance | BindingFlags.NonPublic);

    [SerializeField] private Image progressFill;
    [SerializeField] private BoolVariable doctorRescued;
    [SerializeField] private LaVoixFogController fogController;

    private ColliderEvent rescueEvent;
    private RectTransform progressRect;
    private RectTransform trackRect;

    private void Awake()
    {
        rescueEvent = GetComponent<ColliderEvent>();
        if (rescueEvent == null)
        {
            Debug.LogError("DoctorRescueProgressBar requires a CES ColliderEvent.", this);
            enabled = false;
            return;
        }

        if (HoldTimerField == null)
        {
            Debug.LogError("DoctorRescueProgressBar could not find the CES hold timer.", this);
            enabled = false;
            return;
        }

        if (progressFill == null)
        {
            Debug.LogError("DoctorRescueProgressBar requires a progress fill Image.", this);
            enabled = false;
            return;
        }

        if (doctorRescued == null)
        {
            Debug.LogError("DoctorRescueProgressBar requires the doctor rescued variable.", this);
        }

        if (fogController == null)
        {
            Debug.LogError("DoctorRescueProgressBar requires the La Voix fog controller.", this);
        }

        progressRect = progressFill.rectTransform;
        trackRect = progressRect.parent as RectTransform;
        if (trackRect == null)
        {
            Debug.LogError("DoctorRescueProgressBar requires a RectTransform parent for its fill Image.", this);
            enabled = false;
            return;
        }

        progressFill.type = Image.Type.Simple;
        progressFill.raycastTarget = false;
        progressRect.anchorMin = new Vector2(0f, 0f);
        progressRect.anchorMax = new Vector2(0f, 1f);
        progressRect.pivot = new Vector2(0f, 0.5f);
        progressRect.anchoredPosition = new Vector2(2f, 0f);
        progressRect.sizeDelta = new Vector2(0f, -4f);
    }

    private void LateUpdate()
    {
        if (rescueEvent == null || rescueEvent.holdTime <= 0f || progressFill == null || trackRect == null)
        {
            return;
        }

        float holdTimer = (float)HoldTimerField.GetValue(rescueEvent);
        float progress = Mathf.Clamp01(holdTimer / rescueEvent.holdTime);
        float fillWidth = Mathf.Max(0f, trackRect.rect.width - 4f) * progress;
        progressRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fillWidth);

        if (fogController != null)
        {
            if ((doctorRescued != null && doctorRescued.RuntimeValue) || holdTimer >= rescueEvent.holdTime)
            {
                fogController.CompleteRescueHold();
            }
            else
            {
                fogController.SetRescueHoldProgress(progress);
            }
        }
    }
}
