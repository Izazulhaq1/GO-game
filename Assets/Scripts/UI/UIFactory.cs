using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Factory class for creating Unity UI elements programmatically.
/// Provides helper methods for creating canvas, buttons, text, panels, etc.
/// </summary>
public static class UIFactory
{
    /// <summary>
    /// Create a screen-space overlay Canvas with EventSystem.
    /// </summary>
    public static Canvas CreateCanvas(string name)
    {
        // Create canvas GameObject
        GameObject canvasObj = new GameObject(name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        // Canvas Scaler for resolution independence
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Graphic Raycaster for click detection
        canvasObj.AddComponent<GraphicRaycaster>();

        // Create EventSystem if one doesn't exist
        // Use compatible method that works in all Unity versions
        CreateEventSystemIfNeeded();

        return canvas;
    }

    /// <summary>
    /// Creates an EventSystem if none exists in the scene.
    /// Uses compatible approach for all Unity versions.
    /// </summary>
    private static void CreateEventSystemIfNeeded()
    {
        // Try to find existing EventSystem without using deprecated method
        UnityEngine.EventSystems.EventSystem existingES = null;

        // Search all root objects in the scene
        GameObject[] rootObjects = UnityEngine.SceneManagement.SceneManager
            .GetActiveScene().GetRootGameObjects();

        foreach (GameObject rootObj in rootObjects)
        {
            existingES = rootObj.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true);
            if (existingES != null) break;
        }

        // If no EventSystem found, create one
        if (existingES == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
    }

    /// <summary>
    /// Create a panel (background rectangle) as child of parent transform.
    /// </summary>
    public static RectTransform CreatePanel(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        GameObject panelObj = new GameObject(name);
        panelObj.transform.SetParent(parent, false);

        Image image = panelObj.AddComponent<Image>();
        image.color = color;

        RectTransform rect = panelObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        return rect;
    }

    /// <summary>
    /// Create a text label as child of parent transform.
    /// </summary>
    public static Text CreateText(Transform parent, string name, string content,
        int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter,
        FontStyle style = FontStyle.Normal)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);

        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        // Make it stretch to fill parent by default
        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return text;
    }

    /// <summary>
    /// Create a styled button with text.
    /// </summary>
    public static Button CreateButton(Transform parent, string name, string label,
        Color bgColor, Color textColor, int fontSize = 28,
        Vector2? size = null)
    {
        Vector2 btnSize = size ?? new Vector2(300, 60);

        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        // Background image
        Image image = btnObj.AddComponent<Image>();
        image.color = bgColor;

        // Button component
        Button button = btnObj.AddComponent<Button>();

        // Setup color transitions
        ColorBlock colors = button.colors;
        colors.normalColor = bgColor;
        colors.highlightedColor = new Color(
            Mathf.Min(1f, bgColor.r + 0.15f),
            Mathf.Min(1f, bgColor.g + 0.15f),
            Mathf.Min(1f, bgColor.b + 0.15f),
            bgColor.a);
        colors.pressedColor = new Color(
            bgColor.r * 0.8f,
            bgColor.g * 0.8f,
            bgColor.b * 0.8f,
            bgColor.a);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        // Size
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.sizeDelta = btnSize;

        // Text child
        CreateText(btnObj.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);

        return button;
    }

    /// <summary>
    /// Create a vertical layout group panel.
    /// </summary>
    public static VerticalLayoutGroup CreateVerticalLayout(Transform parent, string name,
        float spacing = 10f, RectOffset padding = null)
    {
        GameObject layoutObj = new GameObject(name);
        layoutObj.transform.SetParent(parent, false);

        VerticalLayoutGroup layout = layoutObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (padding != null)
            layout.padding = padding;

        ContentSizeFitter fitter = layoutObj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform rect = layoutObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        return layout;
    }
}