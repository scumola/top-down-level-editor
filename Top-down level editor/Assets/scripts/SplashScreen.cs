using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Displays a splash screen on startup
/// Shows for a duration then fades out, or can be dismissed by clicking
/// </summary>
public class SplashScreen : MonoBehaviour
{
    [Header("Splash Image")]
    [Tooltip("The splash screen image texture (assign in Inspector)")]
    public Texture2D splashTexture;

    [Header("Display Settings")]
    [Tooltip("Padding in pixels around the splash image (smaller = larger splash)")]
    public float screenPadding = 20f;

    [Tooltip("Duration to show splash screen (seconds)")]
    public float displayDuration = 15f;

    [Tooltip("Fade in duration (seconds) - set to 0 for instant display")]
    public float fadeInDuration = 0f;

    [Tooltip("Fade out duration (seconds)")]
    public float fadeOutDuration = 0.5f;

    [Tooltip("Allow click to dismiss splash screen early")]
    public bool allowClickToDismiss = true;

    [Tooltip("Show 'Click to continue' text")]
    public bool showClickPrompt = true;

    [Header("Background")]
    [Tooltip("Background color behind splash image")]
    public Color backgroundColor = new Color(0, 0, 0, 0.9f);

    // UI components
    private GameObject splashPanel;
    private Image splashImage;
    private CanvasGroup canvasGroup;
    private Text clickPromptText;
    private bool isDismissing = false;
    private bool isInitialized = false;

    // Event for when splash screen is done
    public System.Action OnSplashComplete;

    void Start()
    {
        CreateSplashScreen();
        StartCoroutine(ShowSplashSequence());
    }

    void Update()
    {
        // Allow early dismissal (only after initialization to prevent accidental clicks during fade-in)
        if (allowClickToDismiss && !isDismissing && isInitialized && splashPanel != null && splashPanel.activeSelf)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
            {
                StopAllCoroutines();
                StartCoroutine(DismissSplash());
            }
        }
    }

    /// <summary>
    /// Creates the splash screen UI
    /// </summary>
    void CreateSplashScreen()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[SplashScreen] No canvas found in scene!");
            return;
        }

        // Get the canvas size (accounts for Canvas Scaler settings)
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        float canvasWidth = canvasRect.rect.width;
        float canvasHeight = canvasRect.rect.height;

        // Create splash panel (full screen overlay)
        splashPanel = new GameObject("SplashScreen");
        splashPanel.transform.SetParent(canvas.transform, false);
        splashPanel.transform.SetAsLastSibling(); // Ensure it's on top

        RectTransform panelRect = splashPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        panelRect.anchoredPosition = Vector2.zero;

        // Add canvas group for fading
        canvasGroup = splashPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        // Background
        Image bgImage = splashPanel.AddComponent<Image>();
        bgImage.color = backgroundColor;

        // Splash image container
        GameObject imageObj = new GameObject("SplashImage");
        imageObj.transform.SetParent(splashPanel.transform, false);

        RectTransform imageRect = imageObj.AddComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0.5f, 0.5f);
        imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.anchoredPosition = Vector2.zero;

        // Calculate size to fill canvas (use 90% of canvas width)
        if (splashTexture != null)
        {
            // Use 90% of canvas width for splash
            float targetWidth = canvasWidth * 0.9f;

            // Calculate height based on image aspect ratio
            float aspectRatio = (float)splashTexture.width / splashTexture.height;
            float targetHeight = targetWidth / aspectRatio;

            // Set the calculated size
            imageRect.sizeDelta = new Vector2(targetWidth, targetHeight);

            Debug.Log($"[SplashScreen] Creating splash - Canvas: {canvasWidth:F0}x{canvasHeight:F0}, Screen: {Screen.width}x{Screen.height}, Image aspect: {aspectRatio:F2}, Calculated size: {targetWidth:F0}x{targetHeight:F0}");

            // Create sprite from texture
            Sprite splashSprite = Sprite.Create(
                splashTexture,
                new Rect(0, 0, splashTexture.width, splashTexture.height),
                new Vector2(0.5f, 0.5f)
            );

            splashImage = imageObj.AddComponent<Image>();
            splashImage.sprite = splashSprite;

            // Don't use preserveAspect - we're setting exact size
            splashImage.preserveAspect = false;

            Debug.Log("[SplashScreen] Splash screen created successfully");
        }
        else
        {
            Debug.LogWarning("[SplashScreen] No splash texture assigned!");
            imageRect.sizeDelta = new Vector2(960, 544);
        }

        // Click to continue prompt (optional)
        if (showClickPrompt && allowClickToDismiss)
        {
            GameObject promptObj = new GameObject("ClickPrompt");
            promptObj.transform.SetParent(splashPanel.transform, false);

            RectTransform promptRect = promptObj.AddComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0);
            promptRect.anchorMax = new Vector2(0.5f, 0);
            promptRect.pivot = new Vector2(0.5f, 0);
            promptRect.anchoredPosition = new Vector2(0, 50);
            promptRect.sizeDelta = new Vector2(400, 30);

            clickPromptText = promptObj.AddComponent<Text>();
            clickPromptText.text = "Click to continue...";
            clickPromptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            clickPromptText.fontSize = 18;
            clickPromptText.alignment = TextAnchor.MiddleCenter;
            clickPromptText.color = new Color(1f, 1f, 1f, 0.7f);

            // Add blinking animation
            StartCoroutine(BlinkPrompt());
        }

        Debug.Log("[SplashScreen] Splash screen created");
    }

    /// <summary>
    /// Main splash screen sequence
    /// </summary>
    IEnumerator ShowSplashSequence()
    {
        if (splashPanel == null) yield break;

        // Fade in
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, 0f, 1f, fadeInDuration));

        // Mark as initialized so clicks are now accepted
        isInitialized = true;

        // Wait for duration
        yield return new WaitForSeconds(displayDuration);

        // Fade out and dismiss
        yield return StartCoroutine(DismissSplash());
    }

    /// <summary>
    /// Dismisses the splash screen with fade out
    /// </summary>
    IEnumerator DismissSplash()
    {
        if (isDismissing) yield break;
        isDismissing = true;

        // Fade out
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, canvasGroup.alpha, 0f, fadeOutDuration));

        // Destroy splash panel
        if (splashPanel != null)
        {
            Destroy(splashPanel);
        }

        Debug.Log("[SplashScreen] Splash screen dismissed");

        // Notify listeners
        OnSplashComplete?.Invoke();
    }

    /// <summary>
    /// Blinks the "click to continue" prompt
    /// </summary>
    IEnumerator BlinkPrompt()
    {
        if (clickPromptText == null) yield break;

        while (splashPanel != null && splashPanel.activeSelf)
        {
            // Fade out
            float alpha = 0.7f;
            while (alpha > 0.3f && splashPanel != null)
            {
                alpha -= Time.deltaTime;
                if (clickPromptText != null)
                {
                    clickPromptText.color = new Color(1f, 1f, 1f, alpha);
                }
                yield return null;
            }

            // Fade in
            while (alpha < 0.7f && splashPanel != null)
            {
                alpha += Time.deltaTime;
                if (clickPromptText != null)
                {
                    clickPromptText.color = new Color(1f, 1f, 1f, alpha);
                }
                yield return null;
            }
        }
    }

    /// <summary>
    /// Fades a canvas group from one alpha to another
    /// </summary>
    IEnumerator FadeCanvasGroup(CanvasGroup group, float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;
        group.alpha = startAlpha;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            group.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);
            yield return null;
        }

        group.alpha = endAlpha;
    }

    /// <summary>
    /// Public method to dismiss splash screen immediately
    /// </summary>
    public void DismissImmediately()
    {
        StopAllCoroutines();
        if (splashPanel != null)
        {
            Destroy(splashPanel);
        }
        OnSplashComplete?.Invoke();
    }
}
