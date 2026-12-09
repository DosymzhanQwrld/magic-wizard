using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RevivePanel : MonoBehaviour
{
    static RevivePanel current;

    public static void Show(Action onRevive, Action onRetry)
    {
        Hide();
        var go = new GameObject("RevivePanel");
        current = go.AddComponent<RevivePanel>();
        current.Build(onRevive, onRetry);
    }

    public static void Hide()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
    }

    void Build(Action onRevive, Action onRetry)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        RectTransform shade = NewRect("Shade", transform);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.sizeDelta = Vector2.zero;
        shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        TMP_Text title = NewText("Title", shade, Loc.Get("you_died"), 110f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 200f);
        title.rectTransform.sizeDelta = new Vector2(1400f, 160f);

        NewButton("ReviveButton", shade, Loc.Get("revive_ad"), new Vector2(0f, -10f), new Vector2(760f, 140f),
            new Color(0.95f, 0.55f, 0.1f), () => { Hide(); onRevive(); });
        NewButton("RetryButton", shade, Loc.Get("retry"), new Vector2(0f, -190f), new Vector2(500f, 120f),
            new Color(0.35f, 0.22f, 0.45f), () => { Hide(); onRetry(); });
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static TMP_Text NewText(string name, Transform parent, string value, float size)
    {
        TextMeshProUGUI text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    static void NewButton(string name, Transform parent, string label, Vector2 position, Vector2 size, Color color, Action onClick)
    {
        RectTransform rect = NewRect(name, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());

        TMP_Text text = NewText("Text", rect, label, 64f);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = new Vector2(-40f, -20f);
    }
}
