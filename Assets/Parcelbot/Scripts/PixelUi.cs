using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class PixelUi
{
    public const int Small = 56, Mid = 75, Big = 112, Huge = 149;
    public static readonly Color Ink = Hex("1B1626"), Cream = Hex("FFF1D6"), Red = Hex("E24A4A"), Amber = Hex("FFC04D"), Lemon = Hex("FFE67A"),
        Mint = Hex("9BE0B8"), Brown = Hex("7A4B32"), Grey = Hex("8C8494"), Orange = Hex("F28A3C"), Mauve = Hex("7A5A86");

    public static readonly Vector2 TL = new(0f, 1f), TR = Vector2.one, TC = new(0.5f, 1f), BL = Vector2.zero, BR = new(1f, 0f), BC = new(0.5f, 0f), C = new(0.5f, 0.5f);

    public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    static readonly Dictionary<string, Sprite> sprites = new();
    static Font font;
    public static Font Font => font ? font : font = Resources.Load<Font>("Fonts/Jersey10-Regular");

    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out var s) || !s) sprites[name] = s = Resources.Load<Sprite>("UI/" + name);
        return s;
    }

    public readonly RectTransform Root;

    public PixelUi(string name, int order)
    {
        if (!Object.FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Root = (RectTransform)go.transform;
    }

    static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public RectTransform Group(Transform parent, string name)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    public Image Shade(Transform parent, float alpha)
    {
        var i = Icon(parent, "white", C, Vector2.zero, 1);
        i.rectTransform.sizeDelta = Vector2.one * 5000f;
        i.color = new Color(Ink.r, Ink.g, Ink.b, alpha);
        return i;
    }

    public Image Box(Transform parent, string sprite, Vector2 anchor, float x, float y, float w, float h)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = Sprite(sprite);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 0.25f;
        img.raycastTarget = false;
        Place(go, parent, anchor, new Vector2(x, y), new Vector2(w, h));
        return img;
    }

    public Image Icon(Transform parent, string sprite, Vector2 anchor, Vector2 pos, int scale = 4)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = Sprite(sprite);
        img.raycastTarget = false;
        Place(go, parent, anchor, pos, img.sprite ? img.sprite.rect.size * scale : Vector2.one * 64f);
        return img;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, float x, float y, Color color, TextAnchor align = TextAnchor.UpperLeft, float width = 900f, bool outline = false)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        Place(go, parent, anchor, new Vector2(x, y), new Vector2(width, size));
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = Font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        if (!outline) return t;
        var o = go.AddComponent<Outline>();
        o.effectColor = Ink;
        o.effectDistance = new Vector2(4f, 4f);
        o.useGraphicAlpha = false;
        var s = go.AddComponent<Shadow>();
        s.effectColor = Ink;
        s.effectDistance = new Vector2(0f, -8f);
        return t;
    }

    public Text Lines(Transform parent, string text, int size, Vector2 anchor, float x, float y, float w, float h, Color color)
    {
        var t = Label(parent, text, size, anchor, x, y, color, TextAnchor.UpperLeft, w);
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.lineSpacing = 0.92f;
        return t;
    }

    public RectTransform Tape(Transform parent, string text, Vector2 anchor, float x, float y, bool teal = false)
    {
        var probe = Label(parent, text, Mid, anchor, 0f, 0f, Cream);
        float w = Mathf.Ceil((probe.preferredWidth + 88f) / 4f) * 4f;
        var box = Box(parent, teal ? "tape_teal" : "tape_red", anchor, x, y, w, 88f);
        probe.transform.SetParent(box.transform, false);
        probe.alignment = TextAnchor.MiddleCenter;
        var r = probe.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = C;
        r.anchoredPosition = new Vector2(0f, 2f);
        return box.rectTransform;
    }

    public Button Button(Transform parent, string text, Vector2 anchor, float x, float y, float w, float h, UnityAction action, int size = Mid)
    {
        var img = Box(parent, "button", anchor, x, y, w, h);
        img.raycastTarget = true;
        img.name = text;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("button_on");
        b.spriteState = new SpriteState { highlightedSprite = on, selectedSprite = on, pressedSprite = on, disabledSprite = Sprite("button_off") };
        b.onClick.AddListener(Sound.Click);
        if (action != null) b.onClick.AddListener(action);
        Label(img.transform, text, size, C, 0f, 4f, Ink, TextAnchor.MiddleCenter, w);
        img.gameObject.AddComponent<Press>();
        return b;
    }

    /// A wide button with a picture, a name and a line below.
    public Button Tile(Transform parent, string name, string icon, string note, float x, float y, float w, float h, UnityAction action, bool big = false)
    {
        var b = Button(parent, "", TL, x, y, w, h, action);
        b.name = name;
        var r = b.transform;
        var pic = Icon(r, icon, new Vector2(0f, 0.5f), Vector2.zero, big ? 6 : 4);
        float box = big ? 210f : 128f;
        pic.rectTransform.pivot = C;
        pic.rectTransform.anchoredPosition = new Vector2(box * 0.5f + 8f, 4f);
        if (pic.rectTransform.sizeDelta.x > box) pic.rectTransform.sizeDelta *= 0.75f;
        Label(r, name, big ? Big : Small, TL, box + 12f, big ? -10f : -14f, Ink);
        Label(r, note, big ? Small : 42, TL, box + 14f, big ? -118f : -74f, Brown);
        return b;
    }

    public Button Hot(Image img, UnityAction action)
    {
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(Sound.Click);
        b.onClick.AddListener(action);
        img.gameObject.AddComponent<Press>().lift = 8f;
        return b;
    }

    public Text Tips(Transform parent)
    {
        Icon(parent, "icon_tip", TR, new Vector2(-250f, -30f));
        return Label(parent, "", Mid, TR, -60f, -34f, Amber, TextAnchor.UpperLeft, 180f, true);
    }

    /// Brings a page in, and gives the focus to what was selected once it is there.
    public static void Enter(RectTransform page, float seconds = 0.16f)
    {
        var e = page.gameObject.AddComponent<PageIn>();
        e.seconds = seconds;
        e.focus = EventSystem.current.currentSelectedGameObject;
        EventSystem.current.SetSelectedGameObject(null);
    }

    public static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            t.GetChild(i).gameObject.SetActive(false);
            Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}

public class Press : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public float lift;
    public System.Action onLit;
    Vector2 home;
    bool lit, ready;

    void Start()
    {
        home = ((RectTransform)transform).anchoredPosition;
        ready = true;
    }

    void Lit(bool on)
    {
        if (on && !lit) { Sound.Hover(); onLit?.Invoke(); }
        lit = on;
    }

    void Update()
    {
        if (ready && lift > 0f) ((RectTransform)transform).anchoredPosition = home + (lit ? Vector2.up * lift : Vector2.zero);
    }

    void OnDisable() => lit = false;
    public void OnSelect(BaseEventData e) => Lit(true);
    public void OnDeselect(BaseEventData e) => Lit(false);
    public void OnPointerEnter(PointerEventData e)
    {
        if (TryGetComponent(out Selectable s) && s.interactable) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnPointerExit(PointerEventData e) { }
}
