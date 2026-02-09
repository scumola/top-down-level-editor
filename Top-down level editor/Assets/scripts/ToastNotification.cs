using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Simple toast notification system
/// Shows temporary messages at the bottom of the screen
/// </summary>
public class ToastNotification : MonoBehaviour
{
    private static ToastNotification instance;
    public static ToastNotification Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("ToastNotification");
                instance = go.AddComponent<ToastNotification>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Header("Settings")]
    [Tooltip("How long the toast stays visible (seconds)")]
    public float displayDuration = 3f;

    [Tooltip("Fade in/out duration (seconds)")]
    public float fadeDuration = 0.3f;

    private GameObject toastPanel;
    private Text toastText;
    private CanvasGroup canvasGroup;
    private Coroutine currentToast;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            CreateToastUI();
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Shows a toast notification
    /// </summary>
    public static void Show(string message)
    {
        Instance.ShowToast(message);
    }

    /// <summary>
    /// Shows a toast notification with custom duration
    /// </summary>
    public static void Show(string message, float duration)
    {
        Instance.displayDuration = duration;
        Instance.ShowToast(message);
    }

    void ShowToast(string message)
    {
        if (toastPanel == null)
        {
            CreateToastUI();
        }

        // Cancel existing toast if showing
        if (currentToast != null)
        {
            StopCoroutine(currentToast);
        }

        toastText.text = message;
        currentToast = StartCoroutine(ShowToastCoroutine());
    }

    IEnumerator ShowToastCoroutine()
    {
        toastPanel.SetActive(true);

        // Fade in
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, 0f, 1f, fadeDuration));

        // Wait
        yield return new WaitForSeconds(displayDuration);

        // Fade out
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, 1f, 0f, fadeDuration));

        toastPanel.SetActive(false);
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(start, end, elapsed / duration);
            yield return null;
        }
        cg.alpha = end;
    }

    void CreateToastUI()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("ToastCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // Create toast panel
        toastPanel = new GameObject("ToastPanel");
        toastPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = toastPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0, 30); // 30px from bottom
        panelRect.sizeDelta = new Vector2(400, 60);

        // Add CanvasGroup for fading
        canvasGroup = toastPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        // Background
        Image bgImage = toastPanel.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);

        // Add subtle border/shadow effect
        Outline outline = toastPanel.AddComponent<Outline>();
        outline.effectColor = new Color(0.3f, 0.7f, 0.3f, 1f); // Green border
        outline.effectDistance = new Vector2(2, -2);

        // Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(toastPanel.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        toastText = textObj.AddComponent<Text>();
        toastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        toastText.fontSize = 16;
        toastText.alignment = TextAnchor.MiddleCenter;
        toastText.color = Color.white;
        toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
        toastText.verticalOverflow = VerticalWrapMode.Overflow;

        // Start hidden
        toastPanel.SetActive(false);
    }
}
