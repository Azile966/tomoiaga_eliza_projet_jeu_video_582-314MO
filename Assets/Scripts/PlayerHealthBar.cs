using System.Collections;
using ColliderEventSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerHealthBar : MonoBehaviour
{
    private const float AppearanceDamagePeakAlpha = 0.12f;

    [SerializeField] private IntVariable playerHp;
    [SerializeField] private BoolVariable doctorRescued;
    [SerializeField] private GameObject healthSegment1;
    [SerializeField] private GameObject healthSegment2;
    [SerializeField] private GameObject healthSegment3;

    private GameObject gameOverPanel;
    private Image appearanceDamageOverlay;
    private Coroutine appearanceDamageFadeCoroutine;
    private bool appearanceDamageApplied;

    private void Start()
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (playerHp == null)
        {
            Debug.LogError("PlayerHealthBar requires the player_hp IntVariable.", this);
            return;
        }

        if (healthSegment1 == null || healthSegment2 == null || healthSegment3 == null)
        {
            Debug.LogError("PlayerHealthBar requires all three health segment GameObjects.", this);
            return;
        }

        int displayedHp = Mathf.Clamp(playerHp.RuntimeValue, 0, 3);

        healthSegment1.SetActive(displayedHp >= 1);
        healthSegment2.SetActive(displayedHp >= 2);
        healthSegment3.SetActive(displayedHp >= 3);
    }

    public void ApplyLaVoixAppearanceDamage()
    {
        if (appearanceDamageApplied)
        {
            return;
        }

        if (playerHp == null)
        {
            Debug.LogError("PlayerHealthBar requires the player_hp IntVariable.", this);
            return;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("PlayerHealthBar requires a Canvas for the appearance damage effect.", this);
            return;
        }

        appearanceDamageApplied = true;
        playerHp.RuntimeValue = Mathf.Max(0, playerHp.RuntimeValue - 1);
        RefreshDisplay();

        if (appearanceDamageOverlay == null)
        {
            GameObject overlayObject = new GameObject(
                "LaVoixAppearanceDamageOverlay",
                typeof(RectTransform),
                typeof(Image));
            overlayObject.transform.SetParent(canvas.transform, false);

            RectTransform overlayRect = (RectTransform)overlayObject.transform;
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            appearanceDamageOverlay = overlayObject.GetComponent<Image>();
            appearanceDamageOverlay.color = new Color(0.62f, 0.015f, 0.025f, 0f);
            appearanceDamageOverlay.raycastTarget = false;
        }

        appearanceDamageOverlay.transform.SetAsLastSibling();
        if (appearanceDamageFadeCoroutine != null)
        {
            StopCoroutine(appearanceDamageFadeCoroutine);
        }

        Color overlayColor = appearanceDamageOverlay.color;
        overlayColor.a = AppearanceDamagePeakAlpha;
        appearanceDamageOverlay.color = overlayColor;
        appearanceDamageFadeCoroutine = StartCoroutine(FadeAppearanceDamageOverlay());
    }

    private IEnumerator FadeAppearanceDamageOverlay()
    {
        const float fadeDuration = 0.85f;
        float elapsed = 0f;
        Color overlayColor = appearanceDamageOverlay.color;
        overlayColor.a = AppearanceDamagePeakAlpha;
        appearanceDamageOverlay.color = overlayColor;

        while (elapsed < fadeDuration)
        {
            elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            overlayColor.a = Mathf.SmoothStep(AppearanceDamagePeakAlpha, 0f, Mathf.Clamp01(elapsed / fadeDuration));
            appearanceDamageOverlay.color = overlayColor;
            yield return null;
        }

        overlayColor.a = 0f;
        appearanceDamageOverlay.color = overlayColor;
        appearanceDamageFadeCoroutine = null;
    }

    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            return;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("PlayerHealthBar requires a Canvas to display Game Over.", this);
            return;
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        gameOverPanel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
        gameOverPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = (RectTransform)gameOverPanel.transform;
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = gameOverPanel.GetComponent<Image>();
        panelImage.color = new Color(0.02f, 0.025f, 0.05f, 0.88f);

        CreateLabel("GameOverTitle", "PARTIE TERMINÉE", gameOverPanel.transform, new Vector2(0f, 140f), new Vector2(900f, 110f), 72f);
        if (SceneManager.GetActiveScene().name == "Niveau_3")
        {
            CreateButton("RestartButton", "RÉESSAYER", gameOverPanel.transform, new Vector2(0f, 10f), RetryCurrentLevel);
        }
        else
        {
            CreateButton("RestartButton", "RECOMMENCER", gameOverPanel.transform, new Vector2(0f, 10f), RestartGame);
        }

        CreateButton("MainMenuButton", "MENU PRINCIPAL", gameOverPanel.transform, new Vector2(0f, -80f), ReturnToMainMenu);
    }

    private void RetryCurrentLevel()
    {
        if (playerHp == null || doctorRescued == null)
        {
            Debug.LogError("Retrying Niveau_3 requires the player_hp and doctor_rescued variables.", this);
            return;
        }

        playerHp.RuntimeValue = 3;
        doctorRescued.RuntimeValue = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("Niveau_3");
    }

    private void RestartGame()
    {
        if (playerHp == null || doctorRescued == null)
        {
            Debug.LogError("Restart requires the player_hp and doctor_rescued variables.", this);
            return;
        }

        playerHp.RuntimeValue = 3;
        doctorRescued.RuntimeValue = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("Niveau_1");
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Acceuil");
    }

    private static void CreateLabel(
        string objectName,
        string text,
        Transform parent,
        Vector2 position,
        Vector2 size,
        float fontSize)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.SetParent(parent, false);
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = position;
        labelRect.sizeDelta = size;

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }
        else if (label.font == null)
        {
            Debug.LogError("Game Over UI requires a default TextMeshPro font asset.");
        }

        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private void CreateButton(
        string objectName,
        string label,
        Transform parent,
        Vector2 position,
        UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform buttonRect = (RectTransform)buttonObject.transform;
        buttonRect.SetParent(parent, false);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(320f, 64f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.12f, 0.16f, 0.23f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(onClick);

        CreateLabel("Label", label, buttonObject.transform, Vector2.zero, buttonRect.sizeDelta, 30f);
    }
}
