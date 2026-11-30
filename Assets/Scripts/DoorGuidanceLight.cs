using UnityEngine;

public class DoorGuidanceLight : MonoBehaviour
{
    [Header("Poziția și dimensiunea luminii")]
    [SerializeField] private Vector2 localOffset = new Vector2(0f, 0.55f);
    [SerializeField, Range(0.5f, 5f)] private float glowSize = 2.8f;

    [Header("Culorile luminii")]
    [SerializeField] private Color guidanceColor = new Color(0.72f, 0.42f, 1f, 0.72f);
    [SerializeField] private Color enterColor = new Color(0.9f, 0.62f, 1f, 1f);
    [SerializeField, Range(0f, 10f)] private float pulseSpeed = 3.2f;
    [SerializeField] private int sortingOrder = 1;

    private SpriteRenderer glowRenderer;
    private Texture2D glowTexture;
    private bool isVisible;
    private bool isEntering;

    private void Awake()
    {
        CreateGlow();
    }

    private void OnDestroy()
    {
        if (glowTexture != null)
            Destroy(glowTexture);

        if (glowRenderer != null && glowRenderer.sprite != null)
            Destroy(glowRenderer.sprite);
    }

    private void Update()
    {
        if (!isVisible || isEntering || glowRenderer == null)
            return;

        float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        Color color = guidanceColor;
        color.a *= Mathf.Lerp(0.55f, 1f, pulse);
        glowRenderer.color = color;
        glowRenderer.transform.localScale = Vector3.one * glowSize * Mathf.Lerp(0.92f, 1.08f, pulse);
    }

    public void ShowGuidance()
    {
        isVisible = true;
        if (glowRenderer != null)
            glowRenderer.gameObject.SetActive(true);
    }

    public void ShowEnterFlash()
    {
        isVisible = true;
        isEntering = true;
        if (glowRenderer == null)
            return;

        glowRenderer.gameObject.SetActive(true);
        glowRenderer.color = enterColor;
        glowRenderer.transform.localScale = Vector3.one * glowSize * 1.2f;
    }

    private void CreateGlow()
    {
        GameObject glowObject = new GameObject("Door Guidance Glow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = new Vector3(localOffset.x, localOffset.y, -0.1f);
        glowObject.transform.localScale = Vector3.one * glowSize;

        glowRenderer = glowObject.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = CreateGlowSprite();
        glowRenderer.sortingOrder = sortingOrder;
        glowRenderer.color = guidanceColor;
        glowObject.SetActive(false);
    }

    private Sprite CreateGlowSprite()
    {
        const int textureSize = 64;
        glowTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        glowTexture.name = "Door Guidance Glow";
        glowTexture.filterMode = FilterMode.Bilinear;
        glowTexture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dx = (x + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float dy = (y + 0.5f - textureSize * 0.5f) / (textureSize * 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2.4f) * 0.82f;
                glowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        glowTexture.Apply(false, true);
        return Sprite.Create(glowTexture, new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f), 32f);
    }
}
