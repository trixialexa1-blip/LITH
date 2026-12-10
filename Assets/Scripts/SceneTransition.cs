using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Provides a shared violet fade between scenes.</summary>
public sealed class SceneTransition : MonoBehaviour
{
    private static SceneTransition instance;
    private CanvasGroup fadeGroup;
    private bool isTransitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
    }

    public static bool Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)
            || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is missing from Build Settings.");
            return false;
        }

        SceneTransition transition = GetOrCreate();
        if (transition.isTransitioning)
            return false;

        transition.StartCoroutine(transition.LoadWithFade(sceneName));
        return true;
    }

    private static SceneTransition GetOrCreate()
    {
        if (instance != null)
            return instance;

        GameObject overlay = new GameObject("Scene Transition", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
        DontDestroyOnLoad(overlay);

        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        RectTransform rect = overlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = overlay.GetComponent<Image>();
        image.color = new Color(0.035f, 0.012f, 0.075f, 1f);
        image.raycastTarget = false;

        instance = overlay.AddComponent<SceneTransition>();
        instance.fadeGroup = overlay.GetComponent<CanvasGroup>();
        instance.fadeGroup.alpha = 0f;
        instance.fadeGroup.blocksRaycasts = false;
        instance.fadeGroup.interactable = false;
        return instance;
    }

    private IEnumerator LoadWithFade(string sceneName)
    {
        isTransitioning = true;
        yield return Fade(0f, 1f, 0.42f);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (operation == null)
        {
            Debug.LogError($"Could not load scene '{sceneName}'.");
            yield return Fade(1f, 0f, 0.32f);
            isTransitioning = false;
            yield break;
        }

        while (!operation.isDone)
            yield return null;

        // Keep the overlay fully dark for one rendered frame while the new scene starts.
        yield return null;
        yield return Fade(1f, 0f, 0.5f);
        isTransitioning = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            fadeGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        fadeGroup.alpha = to;
    }
}
