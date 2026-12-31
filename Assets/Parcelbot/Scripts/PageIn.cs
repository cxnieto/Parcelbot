using UnityEngine;

/// Lowers a page into place. A button gets the focus once it is there, so the last jump of a run does not press it.
[RequireComponent(typeof(CanvasGroup))]
public class PageIn : MonoBehaviour
{
    public float seconds = 0.16f, drop = 40f;
    public GameObject focus;
    CanvasGroup all;
    float t;

    void Awake()
    {
        all = GetComponent<CanvasGroup>();
        all.blocksRaycasts = false;
        Show();
    }

    void Update()
    {
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / seconds);
        Show();
        if (t < 1f) return;
        all.blocksRaycasts = true;
        if (focus) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(focus);
        Destroy(this);
    }

    void Show()
    {
        float k = 1f - (1f - t) * (1f - t);
        all.alpha = k;
        ((RectTransform)transform).anchoredPosition = new Vector2(0f, drop * (1f - k));
    }
}
