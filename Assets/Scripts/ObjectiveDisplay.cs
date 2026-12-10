using ColliderEventSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ObjectiveDisplay : MonoBehaviour
{
    private enum ObjectiveType
    {
        FindKey,
        CollectBooks,
        RescueDoctor,
        Escape
    }

    [SerializeField] private ObjectiveType objectiveType;
    [SerializeField] private BoolVariable objectiveVariable;
    [SerializeField] private BookCollectionCounter bookCounter;
    [SerializeField] private TMP_FontAsset objectiveFont;

    private TextMeshProUGUI objectiveLabel;
    private string displayedObjective;

    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("ObjectiveDisplay must be attached to an existing HUD Canvas.", this);
            enabled = false;
            return;
        }

        canvas.enabled = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 10;
        canvas.transform.localScale = Vector3.one;

        if ((objectiveType == ObjectiveType.FindKey || objectiveType == ObjectiveType.RescueDoctor)
            && objectiveVariable == null)
        {
            Debug.LogError("ObjectiveDisplay requires the scene's objective BoolVariable.", this);
            enabled = false;
            return;
        }

        if (objectiveType == ObjectiveType.CollectBooks && bookCounter == null)
        {
            Debug.LogError("ObjectiveDisplay requires the Niveau_2 BookCollectionCounter.", this);
            enabled = false;
            return;
        }

        GameObject panelObject = new GameObject(
            "ObjectivePanel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        panelObject.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -250f);
        panelRect.sizeDelta = new Vector2(560f, 112f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.025f, 0.035f, 0.055f, 0.82f);
        panelImage.raycastTarget = false;

        GameObject labelObject = new GameObject(
            "ObjectiveText",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(panelObject.transform, false);

        objectiveLabel = labelObject.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = objectiveFont != null ? objectiveFont : TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            Debug.LogError("ObjectiveDisplay requires an objective or default TextMeshPro font asset.", this);
            enabled = false;
            return;
        }

        objectiveLabel.font = font;
        objectiveLabel.fontSize = 24f;
        objectiveLabel.fontStyle = FontStyles.Bold;
        objectiveLabel.alignment = TextAlignmentOptions.TopLeft;
        objectiveLabel.color = Color.white;
        objectiveLabel.raycastTarget = false;

        RectTransform labelRect = objectiveLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 12f);
        labelRect.offsetMax = new Vector2(-16f, -12f);
    }

    private void Start()
    {
        RefreshObjective();
    }

    private void Update()
    {
        RefreshObjective();
    }

    private void RefreshObjective()
    {
        string objective = GetObjectiveText();
        if (objective == displayedObjective)
        {
            return;
        }

        objectiveLabel.text = objective;
        displayedObjective = objective;
    }

    public void RefreshBookProgress()
    {
        if (objectiveType == ObjectiveType.CollectBooks)
        {
            RefreshObjective();
        }
    }

    private string GetObjectiveText()
    {
        switch (objectiveType)
        {
            case ObjectiveType.FindKey:
                return objectiveVariable.RuntimeValue
                    ? "OBJECTIF : Ouvrir la grille."
                    : "OBJECTIF : Trouver la clé dans la cabane.";

            case ObjectiveType.CollectBooks:
                int collected = bookCounter.CollectedCount;
                int total = bookCounter.TotalCount;
                return collected >= total
                    ? $"OBJECTIF : Entrer dans la cabane pour accéder au niveau 3.\nLIVRES TROUVÉS : {total}/{total}"
                    : $"OBJECTIF : Trouver les 3 livres pour ouvrir le passage.\nLIVRES TROUVÉS : {collected}/{total}";

            case ObjectiveType.RescueDoctor:
                return objectiveVariable.RuntimeValue
                    ? "OBJECTIF : S'échapper !"
                    : "OBJECTIF : Sauvez la docteure.";

            case ObjectiveType.Escape:
                return "OBJECTIF : S'échapper !";

            default:
                Debug.LogError("ObjectiveDisplay has an unsupported objective type.", this);
                return string.Empty;
        }
    }
}
