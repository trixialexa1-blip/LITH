using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ButterflyCollectionManager : MonoBehaviour
{
    private static ButterflyCollectionManager instance;
    private static bool fadeInAfterSceneLoad;

    private int collectedCount;
    private int totalCount;
    private Sprite butterflySprite;
    private Sprite keySprite;
    private GUIStyle countStyle;
    private GUIStyle keyNoticeStyle;

    [Header("Counter Box (HUD)")]
    [SerializeField] private Vector2 counterBoxSize = new Vector2(148f, 48f);
    [SerializeField] private Vector2 counterBoxOffset = new Vector2(12f, 12f);
    [SerializeField, Range(0.5f, 2f)] private float counterScale = 1f;
    [SerializeField] private Color counterBackgroundColor = new Color(0.19f, 0.08f, 0.32f, 0.96f);
    [SerializeField] private Color counterBorderColor = new Color(0.82f, 0.57f, 1f, 1f);
    [SerializeField] private Color counterInnerLineColor = new Color(0.52f, 0.32f, 0.72f, 1f);
    [SerializeField] private Color counterGlowColor = new Color(0.62f, 0.28f, 0.95f, 0.24f);
    [SerializeField, Range(0f, 16f)] private float counterGlowSize = 3f;
    [SerializeField, Range(0f, 8f)] private float counterBorderThickness = 3f;
    [SerializeField, Range(20f, 64f)] private float counterIconSize = 30f;
    [SerializeField] private bool showTotalCount = true;

    [Header("Key Inventory Slot")]
    [SerializeField] private Vector2 inventorySlotSize = new Vector2(58f, 58f);
    [SerializeField] private float inventoryBottomOffset = 24f;
    [SerializeField, Range(20f, 56f)] private float inventoryKeyIconSize = 38f;

    [Header("Key Appeared Notice")]
    [SerializeField, Min(1f)] private float keyNoticeDuration = 5f;
    [SerializeField] private string keyNoticeMessage = "A key appeared somewhere in the house!";
    [SerializeField, Range(18, 48)] private int keyNoticeFontSize = 32;
    [SerializeField, Range(0.1f, 0.9f)] private float keyNoticeVerticalPosition = 0.5f;
    [SerializeField, Min(0.01f)] private float keyNoticeTypingSpeed = 0.045f;
    [SerializeField, Range(1f, 2f)] private float keyRevealScaleMultiplier = 1.4f;
    [SerializeField] private int keyRevealSortingOrder = 20;

    [Header("Counter Number")]
    [SerializeField, Min(10)] private int countFontSize = 24;
    [SerializeField] private Color countTextColor = Color.white;

    [Header("Door / Level Transition")]
    [SerializeField] private BoxCollider2D doorCollider;
    [SerializeField] private GameObject keyReward;
    [SerializeField] private string nextLevelScene = "Level2";
    [SerializeField] private DoorGuidanceLight doorGuidanceLight;
    [SerializeField, Min(0.1f)] private float sceneFadeDuration = 0.55f;
    [SerializeField] private Color sceneFadeColor = new Color(0.025f, 0.008f, 0.055f, 1f);

    [Header("Key Unlock Requirement")]
    [Tooltip("Number of butterflies needed to reveal the key. Set to 0 to require every butterfly in the scene.")]
    [SerializeField, Min(0)] private int butterfliesRequiredForKey;

    [Header("One-Way Platforms")]
    [Tooltip("Platforms Ruby can jump up through and land on. If empty, use the floor1 fallback setting below.")]
    [SerializeField] private Collider2D[] oneWayPlatforms;
    [Tooltip("Keeps floor1 one-way when the platform list is empty. Turn off to make every floor solid.")]
    [SerializeField] private bool allowFloor1OneWayWhenListEmpty = true;

    private Vector3 keyStartPosition;
    private Vector3 keyStartScale;
    private Quaternion keyStartRotation;
    private bool keyRewardShown;
    private bool keyCollected;
    private bool doorTransitionStarted;
    private float keyNoticeUntil;
    private int keyUnlockCount;
    private float sceneFadeAlpha;

    private void Awake()
    {
        instance = this;
        if (fadeInAfterSceneLoad)
        {
            fadeInAfterSceneLoad = false;
            sceneFadeAlpha = 1f;
            StartCoroutine(FadeFromBlack());
        }

        RemoveOldRuntimeCounter();
        ConfigureFloorOneWayColliders();

        if (doorCollider == null)
        {
            GameObject door = FindSceneObject("door");
            if (door != null)
                doorCollider = door.GetComponent<BoxCollider2D>();
        }

        if (keyReward == null)
            keyReward = FindSceneObject("Key");

        if (doorGuidanceLight == null && doorCollider != null)
            doorGuidanceLight = doorCollider.GetComponent<DoorGuidanceLight>();

        if (doorGuidanceLight == null && doorCollider != null)
            doorGuidanceLight = doorCollider.gameObject.AddComponent<DoorGuidanceLight>();

        if (doorCollider != null)
        {
            doorCollider.isTrigger = true;
            doorCollider.enabled = false;
        }

        if (keyReward != null)
        {
            Transform keyTransform = keyReward.transform;
            keyStartPosition = keyTransform.localPosition;
            keyStartScale = keyTransform.localScale;
            keyStartRotation = keyTransform.localRotation;
            SpriteRenderer keyRenderer = keyReward.GetComponent<SpriteRenderer>();
            keySprite = keyRenderer != null ? keyRenderer.sprite : null;
            keyReward.SetActive(false);
        }

        ButterflyCollectible[] butterflies = FindObjectsByType<ButterflyCollectible>(FindObjectsSortMode.None);
        totalCount = butterflies.Length;
        keyUnlockCount = butterfliesRequiredForKey <= 0
            ? totalCount
            : Mathf.Clamp(butterfliesRequiredForKey, 1, totalCount);
        if (butterflies.Length > 0)
        {
            SpriteRenderer butterflyRenderer = butterflies[0].GetComponent<SpriteRenderer>();
            butterflySprite = butterflyRenderer != null ? butterflyRenderer.sprite : null;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

    }

    private void RemoveOldRuntimeCounter()
    {
        GameObject oldCounter = GameObject.Find("Butterfly Counter Canvas");
        if (oldCounter != null)
            Destroy(oldCounter);
    }

    private GameObject FindSceneObject(string targetName)
    {
        Transform[] sceneTransforms = FindObjectsByType<Transform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform sceneTransform in sceneTransforms)
        {
            if (sceneTransform.gameObject.scene == gameObject.scene
                && string.Equals(sceneTransform.name, targetName, System.StringComparison.OrdinalIgnoreCase))
                return sceneTransform.gameObject;
        }

        return null;
    }

    public static void Collect(ButterflyCollectible butterfly)
    {
        if (instance == null || !butterfly.TryMarkCollected())
            return;

        instance.collectedCount++;
        butterfly.PlayCollectionAnimation();

        if (instance.keyUnlockCount > 0 && instance.collectedCount >= instance.keyUnlockCount)
            instance.StartCoroutine(instance.RevealKeyReward());
    }

    private void ConfigureFloorOneWayColliders()
    {
        // Reapply the chosen behavior every time the scene starts. This also
        // clears an old effector from platforms removed from the Inspector list.
        for (int floorIndex = 1; floorIndex <= 20; floorIndex++)
        {
            GameObject floor = FindSceneObject($"floor{floorIndex}");
            if (floor == null)
                continue;

            Collider2D[] floorColliders = floor.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D floorCollider in floorColliders)
                ConfigurePlatformCollider(floorCollider);
        }
    }

    private void ConfigurePlatformCollider(Collider2D floorCollider)
    {
        if (floorCollider == null)
            return;

        floorCollider.isTrigger = false;
        bool isOneWay = IsOneWayPlatform(floorCollider);
        PlatformEffector2D effector = floorCollider.GetComponent<PlatformEffector2D>();

        if (isOneWay)
        {
            if (effector == null)
                effector = floorCollider.gameObject.AddComponent<PlatformEffector2D>();

            effector.enabled = true;
            effector.useOneWay = true;
            effector.surfaceArc = 180f;
            floorCollider.usedByEffector = true;
        }
        else
        {
            floorCollider.usedByEffector = false;
            if (effector != null)
                effector.enabled = false;
        }
    }

    private bool IsOneWayPlatform(Collider2D floorCollider)
    {
        if (oneWayPlatforms == null || oneWayPlatforms.Length == 0)
            return allowFloor1OneWayWhenListEmpty && floorCollider.gameObject.name == "floor1";

        foreach (Collider2D platform in oneWayPlatforms)
        {
            if (platform == floorCollider)
                return true;
        }

        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (doorCollider != null && other == doorCollider)
        {
            if (keyCollected && !doorTransitionStarted)
                StartCoroutine(EnterNextLevel());
            return;
        }

        if (!keyRewardShown || keyCollected || keyReward == null || other.gameObject != keyReward)
            return;

        keyCollected = true;
        keyReward.SetActive(false);
        if (doorGuidanceLight != null)
            doorGuidanceLight.ShowGuidance();
        if (doorCollider != null)
        {
            doorCollider.isTrigger = true;
            doorCollider.enabled = true;
        }
    }

    private void OnGUI()
    {
        if (countStyle == null)
            CreateGuiStyle();

        float scale = Mathf.Clamp(Screen.width / 1200f, 0.75f, 1.1f) * counterScale;
        countStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(countFontSize * scale));
        countStyle.normal.textColor = countTextColor;
        float panelWidth = Mathf.Max(120f, counterBoxSize.x) * scale;
        float panelHeight = Mathf.Max(48f, counterBoxSize.y) * scale;
        float left = Screen.width - panelWidth - counterBoxOffset.x * scale;
        float top = counterBoxOffset.y * scale;
        Rect panel = new Rect(left, top, panelWidth, panelHeight);

        DrawRoundedPanel(panel, scale);

        float iconSize = Mathf.Min(counterIconSize * scale, panel.height - 8f * scale);
        Rect iconRect = new Rect(panel.x + 8f * scale, panel.y + (panel.height - iconSize) * 0.5f, iconSize, iconSize);
        DrawSprite(iconRect, butterflySprite);

        string count = showTotalCount ? $"{collectedCount}/{totalCount}" : collectedCount.ToString();
        float numberLeft = iconRect.xMax + 8f * scale;
        GUI.Label(new Rect(numberLeft, panel.y, panel.xMax - numberLeft - 8f * scale, panel.height), count, countStyle);

        if (keyCollected)
            DrawInventoryPanel(scale);

        if (Time.unscaledTime < keyNoticeUntil)
            DrawKeyAppearedNotice(scale);

        DrawSceneFade();
    }

    private void CreateGuiStyle()
    {
        countStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = countFontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Clip
        };
        countStyle.normal.textColor = countTextColor;
    }

    private void DrawInventoryPanel(float scale)
    {
        float width = inventorySlotSize.x * scale;
        float height = inventorySlotSize.y * scale;
        Rect panel = new Rect((Screen.width - width) * 0.5f,
            Screen.height - height - inventoryBottomOffset * scale, width, height);
        DrawRoundedPanel(panel, scale);
        float iconSize = Mathf.Min(inventoryKeyIconSize * scale, height - 12f * scale);
        DrawSpritePreservingAspect(new Rect(panel.x + (width - iconSize) * 0.5f,
            panel.y + (height - iconSize) * 0.5f, iconSize, iconSize), keySprite);
    }

    private void DrawKeyAppearedNotice(float scale)
    {
        if (keyNoticeStyle == null)
            keyNoticeStyle = new GUIStyle(countStyle);
        keyNoticeStyle.fontSize = Mathf.Max(18, Mathf.RoundToInt(keyNoticeFontSize * scale));
        keyNoticeStyle.fontStyle = FontStyle.Bold;
        keyNoticeStyle.alignment = TextAnchor.MiddleCenter;
        keyNoticeStyle.wordWrap = true;
        keyNoticeStyle.clipping = TextClipping.Clip;

        float elapsed = keyNoticeDuration - (keyNoticeUntil - Time.unscaledTime);
        int characterCount = Mathf.Min(keyNoticeMessage.Length,
            Mathf.FloorToInt(elapsed / keyNoticeTypingSpeed));
        string message = keyNoticeMessage.Substring(0, characterCount);
        if (characterCount < keyNoticeMessage.Length)
            message += "|";

        float fade = Mathf.Clamp01((keyNoticeUntil - Time.unscaledTime) / 0.65f);
        float height = 110f * scale;
        float centerY = Screen.height * (1f - keyNoticeVerticalPosition);
        Rect textRect = new Rect(18f * scale, centerY - height * 0.5f,
            Screen.width - 36f * scale, height);

        keyNoticeStyle.normal.textColor = new Color(1f, 0.87f, 0.58f, fade);
        GUI.Label(textRect, message, keyNoticeStyle);
    }

    private void DrawSceneFade()
    {
        if (sceneFadeAlpha <= 0f)
            return;

        Color previousColor = GUI.color;
        Color fadeColor = sceneFadeColor;
        fadeColor.a *= sceneFadeAlpha;
        GUI.color = fadeColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private IEnumerator FadeFromBlack()
    {
        float duration = Mathf.Max(0.1f, sceneFadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            sceneFadeAlpha = 1f - Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        sceneFadeAlpha = 0f;
    }

    private IEnumerator FadeToBlack()
    {
        float duration = Mathf.Max(0.1f, sceneFadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            sceneFadeAlpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        sceneFadeAlpha = 1f;
    }

    private void DrawRoundedPanel(Rect rect, float scale)
    {
        float glow = counterGlowSize * scale;
        if (glow > 0f && counterGlowColor.a > 0f)
        {
            Rect glowRect = new Rect(rect.x - glow, rect.y - glow,
                rect.width + glow * 2f, rect.height + glow * 2f);
            DrawSolidRect(glowRect, counterGlowColor);
        }

        float border = Mathf.Max(1f, counterBorderThickness * scale);
        DrawSolidRect(new Rect(rect.x + 2f * scale, rect.y + 2f * scale,
            rect.width, rect.height), new Color(0.035f, 0.02f, 0.075f, 0.9f));
        DrawSolidRect(rect, counterBorderColor);
        Rect innerRect = new Rect(rect.x + border, rect.y + border,
            Mathf.Max(0f, rect.width - border * 2f), Mathf.Max(0f, rect.height - border * 2f));
        DrawSolidRect(innerRect, counterBackgroundColor);

        float innerLine = Mathf.Max(1f, scale);
        DrawSolidRect(new Rect(innerRect.x + innerLine, innerRect.y + innerLine,
            Mathf.Max(0f, innerRect.width - innerLine * 2f), innerLine), counterInnerLineColor);

        // Pixel-like corner studs echo the framed inventory art in the reference.
        float stud = Mathf.Max(2f, 3f * scale);
        DrawSolidRect(new Rect(rect.x + border, rect.y + border, stud, stud), counterBorderColor);
        DrawSolidRect(new Rect(rect.xMax - border - stud, rect.y + border, stud, stud), counterBorderColor);
        DrawSolidRect(new Rect(rect.x + border, rect.yMax - border - stud, stud, stud), counterBorderColor);
        DrawSolidRect(new Rect(rect.xMax - border - stud, rect.yMax - border - stud, stud, stud), counterBorderColor);
    }

    private void DrawSolidRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void DrawSprite(Rect rect, Sprite sprite)
    {
        if (sprite == null || sprite.texture == null)
            return;

        Rect source = sprite.textureRect;
        Rect uv = new Rect(
            source.x / sprite.texture.width,
            source.y / sprite.texture.height,
            source.width / sprite.texture.width,
            source.height / sprite.texture.height);
        GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv, true);
    }

    private void DrawSpritePreservingAspect(Rect rect, Sprite sprite)
    {
        if (sprite == null)
            return;

        Rect source = sprite.textureRect;
        float aspect = source.width / source.height;
        float width = rect.width;
        float height = rect.height;
        if (aspect > rect.width / rect.height)
            height = width / aspect;
        else
            width = height * aspect;

        Rect fittedRect = new Rect(rect.x + (rect.width - width) * 0.5f,
            rect.y + (rect.height - height) * 0.5f, width, height);
        DrawSprite(fittedRect, sprite);
    }

    private IEnumerator RevealKeyReward()
    {
        if (keyRewardShown || keyReward == null)
            yield break;

        keyRewardShown = true;
        keyNoticeUntil = Time.unscaledTime + keyNoticeDuration;
        keyReward.SetActive(true);
        Transform keyTransform = keyReward.transform;
        SpriteRenderer keyRenderer = keyReward.GetComponent<SpriteRenderer>();
        if (keyRenderer != null)
            keyRenderer.sortingOrder = keyRevealSortingOrder;
        keyTransform.localScale = Vector3.zero;

        Color keyColor = keyRenderer != null ? keyRenderer.color : Color.white;
        if (keyRenderer != null)
        {
            keyColor.a = 0f;
            keyRenderer.color = keyColor;
        }

        const float duration = 0.65f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float pop = progress < 0.72f
                ? Mathf.Lerp(0f, 1.18f, progress / 0.72f)
                : Mathf.Lerp(1.18f, 1f, (progress - 0.72f) / 0.28f);

            keyTransform.localScale = keyStartScale * keyRevealScaleMultiplier * pop;
            keyTransform.localPosition = keyStartPosition + Vector3.up * (1f - progress) * 0.22f;
            keyTransform.localRotation = keyStartRotation * Quaternion.Euler(0f, 0f,
                Mathf.Sin(progress * Mathf.PI * 4f) * 9f * (1f - progress));

            if (keyRenderer != null)
            {
                keyColor.a = progress;
                keyRenderer.color = keyColor;
            }

            yield return null;
        }

        keyTransform.localPosition = keyStartPosition;
        keyTransform.localScale = keyStartScale * keyRevealScaleMultiplier;
        keyTransform.localRotation = keyStartRotation;
        if (keyRenderer != null)
            keyRenderer.color = Color.white;
    }

    private IEnumerator EnterNextLevel()
    {
        doorTransitionStarted = true;
        if (doorGuidanceLight != null)
            doorGuidanceLight.ShowEnterFlash();

        yield return new WaitForSeconds(0.28f);

        if (doorCollider != null)
        {
            GameObject door = doorCollider.gameObject;
            doorCollider.enabled = false;
            door.SetActive(false);
        }

        yield return new WaitForSeconds(0.12f);

        string currentScene = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrWhiteSpace(nextLevelScene)
            && !string.Equals(nextLevelScene, currentScene, System.StringComparison.Ordinal))
        {
            yield return FadeToBlack();
            fadeInAfterSceneLoad = true;
            SceneManager.LoadScene(nextLevelScene);
        }
    }
}
