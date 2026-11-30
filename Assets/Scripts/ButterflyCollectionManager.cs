using UnityEngine;
using UnityEngine.UI;

public class ButterflyCollectionManager : MonoBehaviour
{
    private static ButterflyCollectionManager instance;

    private int collectedCount;
    private int totalCount;
    private Text countText;

    private void Awake()
    {
        instance = this;

        ButterflyCollectible[] butterflies = FindObjectsByType<ButterflyCollectible>(FindObjectsSortMode.None);
        totalCount = butterflies.Length;
        Sprite butterflySprite = butterflies.Length > 0
            ? butterflies[0].GetComponent<SpriteRenderer>().sprite
            : null;

        CreateCounter(butterflySprite);
        RefreshCounter();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static void Collect(ButterflyCollectible butterfly)
    {
        if (instance == null || !butterfly.TryMarkCollected())
            return;

        instance.collectedCount++;
        butterfly.PlayCollectionAnimation();
        instance.RefreshCounter();
    }

    private void CreateCounter(Sprite butterflySprite)
    {
        GameObject canvasObject = new GameObject("Butterfly Counter Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = CreateUIObject("Counter Panel", canvas.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(230f, 82f));

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.09f, 0.07f, 0.18f, 0.92f);
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(0.72f, 0.53f, 1f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject iconObject = CreateUIObject("Butterfly Icon", panel.transform);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        SetRect(iconRect, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f), new Vector2(52f, 52f));
        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = butterflySprite;
        icon.preserveAspect = true;
        icon.color = Color.white;

        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        Text title = CreateText("Title", panel.transform, font, 15, FontStyle.Bold,
            new Color(0.81f, 0.69f, 1f), TextAnchor.MiddleLeft,
            new Vector2(80f, -12f), new Vector2(138f, 22f));
        title.text = "FLUTURI GĂSIȚI";

        countText = CreateText("Count", panel.transform, font, 28, FontStyle.Bold,
            Color.white, TextAnchor.MiddleLeft,
            new Vector2(80f, -42f), new Vector2(138f, 34f));
    }

    private Text CreateText(string objectName, Transform parent, Font font, int fontSize,
        FontStyle fontStyle, Color color, TextAnchor alignment, Vector2 position, Vector2 size)
    {
        GameObject textObject = CreateUIObject(objectName, parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);

        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject uiObject = new GameObject(objectName, typeof(RectTransform));
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    private void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void RefreshCounter()
    {
        if (countText != null)
            countText.text = $"{collectedCount} / {totalCount}";
    }
}
