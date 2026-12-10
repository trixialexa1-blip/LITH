using UnityEngine;
using UnityEngine.InputSystem;

public class PlayMenuController : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private Camera targetCamera;
    [SerializeField] private SpriteRenderer backgroundArtwork;

    private bool isLoadingMainMenu;
    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        FitArtworkToScreen();
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }

    private void Update()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            FitArtworkToScreen();
        }

        if (isLoadingMainMenu || !HasContinueInput())
            return;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning(
                $"PlayMenu is ready to open '{mainMenuScene}'. Create that scene and add it to Build Settings to enable continuing.",
                this);
            return;
        }

        isLoadingMainMenu = SceneTransition.Load(mainMenuScene);
    }

    private bool HasContinueInput()
    {
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touchPressed = Touchscreen.current != null
            && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        bool keyboardPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;

        return mousePressed || touchPressed || keyboardPressed;
    }

    private void FitArtworkToScreen()
    {
        if (targetCamera == null)
            return;

        targetCamera.orthographic = true;

        if (backgroundArtwork == null || backgroundArtwork.sprite == null)
        {
            targetCamera.orthographicSize = 4.705f;
            return;
        }

        float aspect = targetCamera.aspect;
        if (Screen.width > 0 && Screen.height > 0)
            aspect = (float)Screen.width / Screen.height;
        if (aspect <= 0f)
            aspect = 16f / 9f;

        targetCamera.orthographicSize = Mathf.Max(
            backgroundArtwork.bounds.extents.y,
            backgroundArtwork.bounds.extents.x / aspect);

        Vector3 center = backgroundArtwork.bounds.center;
        Vector3 cameraPosition = targetCamera.transform.position;
        targetCamera.transform.position = new Vector3(center.x, center.y, cameraPosition.z);
    }

    private void OnValidate()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        FitArtworkToScreen();
    }
}
