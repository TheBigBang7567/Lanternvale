using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// The eight-slot ability bar (design doc §8), built in code like the discovery log.
///
/// Reads <see cref="PlayerAbilities.Slots"/> every frame and renders each slot's
/// SlotState exactly as the doc specifies:
///   Ready      — normal
///   cooldown   — radial sweep
///   Disabled   — desaturated + padlock, timer underneath
///   Stolen     — empty outline + thread drawn toward the boss
///   Locked     — chained border, showing release condition
///   Corrupted  — pulsing fire accent (the only warm colour on the UI)
///
/// Art lock: flat colours from the palette, no textures. Fire accent is reserved for
/// Corrupted, so it reads instantly against the cold interface (§8).
///
/// SETUP
///   Add this component to any GameObject in the scene and press Play. It finds the
///   PlayerAbilities and lays the bar out itself. Everything is built in code.
/// </summary>
public class AbilityBarUI : MonoBehaviour
{
    [Header("Reference")]
    [Tooltip("The player's ability controller. Found automatically if empty.")]
    [SerializeField] private PlayerAbilities abilities;

    [Header("Layout")]
    [Tooltip("Bar width in pixels at the reference resolution.")]
    [SerializeField] private float barWidth = 720f;

    [Tooltip("Each slot's size in pixels.")]
    [SerializeField] private float slotSize = 64f;

    [Tooltip("Gap between slots in pixels.")]
    [SerializeField] private float slotGap = 8f;

    [Tooltip("Distance above the bottom of the screen, in pixels at the reference resolution.")]
    [SerializeField] private float bottomMargin = 28f;

    // Palette (§8, §16). Fire accent is reserved for Corrupted.
    private static readonly Color PanelColour   = new Color(0.10f, 0.115f, 0.140f, 0.70f); // near-black blue
    private static readonly Color SlotReady     = new Color(0.200f, 0.230f, 0.270f, 1f);     // cool slate
    private static readonly Color SlotDisabled  = new Color(0.078f, 0.090f, 0.110f, 1f);    // hood shadow, dim
    private static readonly Color SlotStolen    = new Color(0.05f, 0.05f, 0.06f, 0.6f);     // empty outline
    private static readonly Color SlotLocked    = new Color(0.130f, 0.150f, 0.170f, 1f);    // chained grey
    private static readonly Color SlotCorrupted = new Color(1.000f, 0.604f, 0.278f, 1f);    // #FF9A47 fire accent
    private static readonly Color SweepColour   = new Color(0.40f, 0.50f, 0.60f, 0.85f);    // cool cooldown sweep
    private static readonly Color TextBright    = new Color(0.86f, 0.88f, 0.90f, 1f);
    private static readonly Color TextMuted     = new Color(0.50f, 0.54f, 0.58f, 1f);
    private static readonly Color ThreadColour  = new Color(1.000f, 0.604f, 0.278f, 0.7f); // stolen thread

    private GameObject root;
    private RectTransform barPanel;
    private Font font;

    // Per-slot persistent views, rebuilt on layout change.
    private readonly List<SlotView> slotViews = new List<SlotView>();

    private class SlotView
    {
        public RectTransform rect;
        public Image background;
        public Image sweep;
        public Text label;
        public Image lockMark;
        public Image thread;
    }

    private float _pulse;

    private void Awake()
    {
        if (abilities == null)
        {
            abilities = FindAnyObjectByType<PlayerAbilities>();
        }

        if (abilities == null)
        {
            Debug.LogWarning("[AbilityBar] No PlayerAbilities found. Bar will not update.", this);
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();
        BuildUI();
    }

    private void Update()
    {
        if (abilities == null || slotViews.Count == 0) return;

        _pulse += Time.deltaTime;

        var slots = abilities.Slots;
        for (int i = 0; i < slotViews.Count && i < slots.Count; i++)
        {
            RenderSlot(slotViews[i], slots[i]);
        }
    }

    // ------------------------------------------------------------------
    //  rendering
    // ------------------------------------------------------------------

    private void RenderSlot(SlotView view, AbilitySlot slot)
    {
        Color baseColour = SlotReady;
        bool showSweep = false;
        float sweepAmount = 0f;
        bool showLock = false;
        bool showThread = false;

        switch (slot.state)
        {
            case SlotState.Ready:
                if (slot.CooldownFraction > 0f)
                {
                    showSweep = true;
                    sweepAmount = slot.CooldownFraction;
                }
                break;

            case SlotState.Disabled:
                baseColour = SlotDisabled;
                showLock = true;
                showSweep = true;
                sweepAmount = slot.InterferenceFraction;
                break;

            case SlotState.Stolen:
                baseColour = SlotStolen;
                showThread = true;
                showSweep = true;
                sweepAmount = slot.InterferenceFraction;
                break;

            case SlotState.Locked:
                baseColour = SlotLocked;
                showLock = true;
                showSweep = true;
                sweepAmount = slot.InterferenceFraction;
                break;

            case SlotState.Corrupted:
                // Pulsing fire accent — the only warm colour on the UI (§8).
                baseColour = SlotCorrupted;
                baseColour.a = 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Sin(_pulse * 6f));
                break;
        }

        view.background.color = baseColour;

        // Radial cooldown / interference sweep.
        view.sweep.gameObject.SetActive(showSweep);
        if (showSweep)
        {
            view.sweep.fillAmount = sweepAmount;
        }

        view.lockMark.gameObject.SetActive(showLock);

        // Stolen: a thread toward the owning boss (§8).
        view.thread.gameObject.SetActive(showThread);
        if (showThread && slot.owner != null)
        {
            UpdateThread(view, slot.owner.transform);
        }

        // Label
        string text = slot.displayName;
        if (slot.state == SlotState.Disabled || slot.state == SlotState.Locked)
        {
            // Duration 0 = indefinite interference (a place, not a timer — §9.2).
            // Show a distinct marker instead of a misleading "0.0s".
            text += "\n" + (slot.total > 0f ? slot.remaining.ToString("0.0") + "s" : "∞");
        }
        view.label.text = text;
        view.label.color = slot.state == SlotState.Ready ? TextBright : TextMuted;
    }

    /// <summary>
    /// The Stolen thread is a UI-space line from the slot to the boss. We approximate it
    /// with a thin rectangle stretched between the two screen points — a full LineRenderer
    /// would need a separate world-space canvas and add complexity for one feature.
    /// </summary>
    private void UpdateThread(SlotView view, Transform boss)
    {
        RectTransform canvasRect = (RectTransform)root.transform;

        Vector2 slotCenter = view.rect.TransformPoint(view.rect.rect.center);
        Vector2 bossCenter = canvasRect.InverseTransformPoint(
            Camera.main != null ? Camera.main.WorldToScreenPoint(boss.position) : boss.position);

        // Screen-space (pixel) distance and direction.
        Vector2 screenSlot = slotCenter;   // already in canvas local space
        Vector2 screenBoss = bossCenter;

        Vector2 dir = (screenBoss - screenSlot).normalized;
        float len = Vector2.Distance(screenSlot, screenBoss);

        // Rotate the thread rectangle to align with the boss.
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        view.thread.rectTransform.localPosition = (screenSlot + screenBoss) * 0.5f;
        view.thread.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        view.thread.rectTransform.sizeDelta = new Vector2(Mathf.Max(2f, len), 2f);
    }

    // ------------------------------------------------------------------
    //  UI build
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        root = new GameObject("AbilityBarCanvas",
                              typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // below the discovery log (100), above the world

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;   // keep the bar at a constant pixel width

        RectTransform canvasRect = (RectTransform)root.transform;

        // Panel: the bar's backing, anchored bottom-centre.
        barPanel = NewRect("Bar", canvasRect);
        barPanel.anchorMin = new Vector2(0.5f, 0f);
        barPanel.anchorMax = new Vector2(0.5f, 0f);
        barPanel.pivot = new Vector2(0.5f, 0f);
        barPanel.anchoredPosition = new Vector2(0f, bottomMargin);
        barPanel.sizeDelta = new Vector2(barWidth, slotSize + 8f);
        barPanel.gameObject.AddComponent<Image>().color = PanelColour;

        int count = 8;   // always build 8 slot views — PlayerAbilities fills its slots in Awake,
                        // which may run after this. Update() renders up to the runtime count.

        for (int i = 0; i < count; i++)
        {
            SlotView view = new SlotView();
            view.rect = NewRect("Slot" + i, barPanel);

            float x = -barWidth / 2f + slotSize / 2f + i * (slotSize + slotGap);
            view.rect.anchorMin = new Vector2(0.5f, 0.5f);
            view.rect.anchorMax = new Vector2(0.5f, 0.5f);
            view.rect.pivot = new Vector2(0.5f, 0.5f);
            view.rect.anchoredPosition = new Vector2(x, 0f);
            view.rect.sizeDelta = new Vector2(slotSize, slotSize);

            view.background = view.rect.gameObject.AddComponent<Image>();
            view.background.color = SlotReady;

            // Radial cooldown sweep. fillMethod = Radial90 with fillAmount gives a sweep.
            view.sweep = NewRect("Sweep", view.rect).gameObject.AddComponent<Image>();
            view.sweep.fillMethod = Image.FillMethod.Radial90;
            view.sweep.fillAmount = 0f;
            view.sweep.color = SweepColour;
            view.sweep.raycastTarget = false;
            // Sweep starts from the top and sweeps clockwise.
            view.sweep.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            view.sweep.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            view.sweep.rectTransform.pivot = new Vector2(0.5f, 0f);
            view.sweep.rectTransform.sizeDelta = new Vector2(slotSize, slotSize);
            view.sweep.rectTransform.localPosition = Vector3.zero;

            // Padlock / chain mark for Disabled and Locked.
            view.lockMark = NewRect("LockMark", view.rect).gameObject.AddComponent<Image>();
            view.lockMark.color = TextBright;
            view.lockMark.raycastTarget = false;
            view.lockMark.rectTransform.sizeDelta = new Vector2(slotSize * 0.5f, slotSize * 0.5f);

            // Stolen thread, hidden until needed.
            view.thread = NewRect("Thread", view.rect).gameObject.AddComponent<Image>();
            view.thread.color = ThreadColour;
            view.thread.raycastTarget = false;
            view.thread.gameObject.SetActive(false);

            // Label.
            view.label = CreateText(view.rect, "", 14, TextAnchor.MiddleCenter, TextBright);
            view.label.rectTransform.sizeDelta = new Vector2(slotSize, slotSize * 0.3f);
            view.label.rectTransform.localPosition = new Vector3(0f, -slotSize * 0.2f, 0f);

            slotViews.Add(view);
        }
    }

    // ------------------------------------------------------------------
    //  helpers
    // ------------------------------------------------------------------

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private Text CreateText(Transform parent, string content, int size, TextAnchor alignment, Color colour)
    {
        RectTransform rt = NewRect("Text", parent);
        Text text = rt.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = colour;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root);
    }
}
