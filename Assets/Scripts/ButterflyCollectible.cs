using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CircleCollider2D))]
public class ButterflyCollectible : MonoBehaviour
{
    private bool collected;
    private Vector3 startPosition;
    private float animationOffset;

    private void Awake()
    {
        GetComponent<CircleCollider2D>().isTrigger = true;
        startPosition = transform.localPosition;
        animationOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (!collected)
        {
            float floatOffset = Mathf.Sin(Time.time * 2.2f + animationOffset) * 0.06f;
            transform.localPosition = startPosition + Vector3.up * floatOffset;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<ButterflyCollectionManager>() != null)
            ButterflyCollectionManager.Collect(this);
    }

    public bool TryMarkCollected()
    {
        if (collected)
            return false;

        collected = true;
        return true;
    }

    public void PlayCollectionAnimation()
    {
        StartCoroutine(CollectionAnimation());
    }

    private IEnumerator CollectionAnimation()
    {
        CircleCollider2D trigger = GetComponent<CircleCollider2D>();
        trigger.enabled = false;

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        Vector3 initialScale = transform.localScale;
        Color initialColor = spriteRenderer.color;
        float duration = 0.22f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            transform.localScale = Vector3.Lerp(initialScale, initialScale * 1.35f, progress);
            Color fadedColor = initialColor;
            fadedColor.a = 1f - progress;
            spriteRenderer.color = fadedColor;
            yield return null;
        }

        gameObject.SetActive(false);
    }
}
