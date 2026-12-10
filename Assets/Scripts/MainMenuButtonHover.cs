using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Swaps a menu sprite while the mouse pointer is over it.</summary>
public class MainMenuButtonHover : MonoBehaviour
{
    [SerializeField] private SpriteRenderer buttonRenderer;
    [SerializeField] private Camera menuCamera;
    [SerializeField] private Sprite highlightedSprite;
    [SerializeField] private string sceneToLoadOnClick;

    private Animator buttonAnimator;
    private Sprite normalSprite;
    private Bounds normalBounds;
    private bool isHighlighted;
    private bool isLoadingScene;

    private void Awake()
    {
        if (buttonRenderer == null)
            buttonRenderer = GetComponent<SpriteRenderer>();

        if (menuCamera == null)
            menuCamera = Camera.main;

        buttonAnimator = GetComponent<Animator>();
        if (buttonRenderer != null)
        {
            normalSprite = buttonRenderer.sprite;
            // The menu's looping clips cycle normal -> lit -> normal on their own.
            // Leave sprite changes to this hover component so the lit state stays steady.
            if (buttonAnimator != null)
                buttonAnimator.enabled = false;

            buttonRenderer.sprite = normalSprite;
            normalBounds = buttonRenderer.bounds;
        }
    }

    private void Update()
    {
        if (buttonRenderer == null || menuCamera == null)
        {
            SetHighlighted(false);
            return;
        }

        Vector2 pointer = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : Vector2.negativeInfinity;
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointer = Touchscreen.current.primaryTouch.position.ReadValue();
            clicked = true;
        }

        Vector3 bottomLeft = menuCamera.WorldToScreenPoint(normalBounds.min);
        Vector3 topRight = menuCamera.WorldToScreenPoint(normalBounds.max);
        Rect screenBounds = Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
        bool pointerOverButton = screenBounds.Contains(pointer);
        SetHighlighted(pointerOverButton);

        if (!clicked || !pointerOverButton || isLoadingScene || string.IsNullOrWhiteSpace(sceneToLoadOnClick))
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoadOnClick))
        {
            Debug.LogError($"Scene '{sceneToLoadOnClick}' is missing from Build Settings.", this);
            return;
        }

        isLoadingScene = SceneTransition.Load(sceneToLoadOnClick);
    }

    private void SetHighlighted(bool highlighted)
    {
        if (isHighlighted == highlighted)
            return;

        isHighlighted = highlighted;
        if (buttonRenderer == null)
            return;

        Sprite nextSprite = highlighted && highlightedSprite != null
            ? highlightedSprite
            : normalSprite;

        if (nextSprite != null)
            buttonRenderer.sprite = nextSprite;
    }
}
