using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Discovery log menu. SHELL ONLY: layout, tabs and list. No saving yet.
///
/// CONTROLS
///   L        open / close
///   Escape   close
///   Click a tab on the left to switch categories
///
/// WHAT IT TRACKS (doc §20.5)
///   Discoveries only: landmarks, masks, biomes, fire behaviour.
///   No collectible items. Undiscovered entries show as "???".
///
/// SETUP
///   Add this component to any GameObject in the scene and press Play.
///   Everything (canvas, event system, list rows) is built in code.
///   Edit the placeholder categories in the Inspector.
///
/// Art lock: flat colours from the palette, no textures. Fire colour is not used here.
/// </summary>
public class DiscoveryLogMenu : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string title = "Entry";
        [TextArea] public string hint = "";
        public bool found;
    }

    [System.Serializable]
    public class Category
    {
        public string name = "Category";
        public List<Entry> entries = new List<Entry>();
    }

    [Header("Contents (placeholder until data assets exist)")]
    [SerializeField] private List<Category> categories = new List<Category>();

    // Palette from the design doc (§16). No warm colour here: fire is reserved for the world.
    private static readonly Color PanelColour   = new Color(0.165f, 0.180f, 0.220f, 0.96f); // #2A2E38 cloak
    private static readonly Color DimColour     = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color TabIdle       = new Color(0.078f, 0.090f, 0.110f, 1f);     // #14171C hood shadow
    private static readonly Color TabSelected   = new Color(0.239f, 0.290f, 0.320f, 1f);     // #3D4A52 teal trim
    private static readonly Color RowLocked     = new Color(0.078f, 0.090f, 0.110f, 1f);
    private static readonly Color RowFound      = new Color(0.200f, 0.230f, 0.270f, 1f);
    private static readonly Color TextBright    = new Color(0.86f, 0.88f, 0.90f, 1f);
    private static readonly Color TextMuted     = new Color(0.50f, 0.54f, 0.58f, 1f);

    private GameObject root;
    private Text titleText;
    private RectTransform listContent;
    private Image[] tabImages;
    private int selected;
    private bool isOpen;
    private CursorLockMode savedLock;
    private bool savedVisible;
    private Font font;

    private void Awake()
    {
        if (categories.Count == 0)
        {
            categories = DefaultCategories();
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        EnsureEventSystem();
        BuildUI();

        // Hidden until L is pressed.
        root.SetActive(false);
    }

    private void Update()
    {
        if (InputCompat.LogPressed() || (isOpen && InputCompat.EscapePressed()))
        {
            SetOpen(!isOpen);
        }
    }

    private void OnDestroy()
    {
        if (root != null)
        {
            Destroy(root);
        }
    }

    // ------------------------------------------------------------------
    //  OPEN / CLOSE
    // ------------------------------------------------------------------

    private void SetOpen(bool open)
    {
        if (open == isOpen)
        {
            return;
        }

        isOpen = open;

        if (open)
        {
            // Remember how the cursor was, so closing puts the camera back the way it was.
            savedLock = Cursor.lockState;
            savedVisible = Cursor.visible;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RebuildList();
            root.SetActive(true);
        }
        else
        {
            root.SetActive(false);

            Cursor.lockState = savedLock;
            Cursor.visible = savedVisible;
        }
    }

    private void SelectCategory(int index)
    {
        selected = index;
        for (int i = 0; i < tabImages.Length; i++)
        {
            tabImages[i].color = i == selected ? TabSelected : TabIdle;
        }

        RebuildList();
    }

    // ------------------------------------------------------------------
    //  LIST
    // ------------------------------------------------------------------

    private void RebuildList()
    {
        // Clear old rows.
        for (int i = listContent.childCount - 1; i >= 0; i--)
        {
            Destroy(listContent.GetChild(i).gameObject);
        }

        if (categories.Count == 0)
        {
            return;
        }

        Category cat = categories[selected];

        int foundCount = 0;
        foreach (Entry e in cat.entries)
        {
            if (e.found) foundCount++;
        }

        titleText.text = $"{cat.name}   {foundCount} / {cat.entries.Count}";

        foreach (Entry e in cat.entries)
        {
            BuildRow(e);
        }
    }

    private void BuildRow(Entry entry)
    {
        RectTransform row = NewRect("Row", listContent);
        Image bg = row.gameObject.AddComponent<Image>();
        bg.color = entry.found ? RowFound : RowLocked;

        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 64f;

        string titleLine = entry.found ? entry.title : "???";
        string hintLine = entry.found ? entry.hint : "Not found yet";

        Text title = CreateText(row, titleLine, 22, TextAnchor.MiddleLeft,
                                entry.found ? TextBright : TextMuted);
        Stretch(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f),
                new Vector2(16f, 0f), new Vector2(-16f, -6f));

        Text hint = CreateText(row, hintLine, 16, TextAnchor.MiddleLeft, TextMuted);
        Stretch(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f),
                new Vector2(16f, 6f), new Vector2(-16f, 0f));
    }

    // ------------------------------------------------------------------
    //  UI BUILD
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        // Canvas sits at the scene root so the player's transform never moves it.
        root = new GameObject("DiscoveryLogCanvas",
                              typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRect = (RectTransform)root.transform;

        // Dim the world behind the panel. Also catches clicks so they do not reach the game.
        RectTransform dim = NewRect("Dim", canvasRect);
        Stretch(dim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.gameObject.AddComponent<Image>().color = DimColour;

        // Centred panel, 960 x 640.
        RectTransform panel = NewRect("Panel", canvasRect);
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(960f, 640f);
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = PanelColour;

        // Title across the top.
        titleText = CreateText(panel, "", 32, TextAnchor.MiddleLeft, TextBright);
        Stretch(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -70f), new Vector2(-24f, -16f));

        // Left column: category tabs.
        RectTransform tabColumn = NewRect("Tabs", panel);
        Stretch(tabColumn, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(24f, 56f), new Vector2(224f, -90f));
        VerticalLayoutGroup tabLayout = tabColumn.gameObject.AddComponent<VerticalLayoutGroup>();
        tabLayout.spacing = 8f;
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = true;
        tabLayout.childForceExpandHeight = false;

        tabImages = new Image[categories.Count];
        for (int i = 0; i < categories.Count; i++)
        {
            int index = i;
            RectTransform tab = NewRect("Tab", tabColumn);
            tabImages[i] = tab.gameObject.AddComponent<Image>();
            tabImages[i].color = i == 0 ? TabSelected : TabIdle;

            LayoutElement le = tab.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 48f;

            Button button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = tabImages[i];
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SelectCategory(index));

            Text label = CreateText(tab, categories[i].name, 22, TextAnchor.MiddleLeft, TextBright);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one,
                    new Vector2(16f, 0f), new Vector2(-8f, 0f));
        }

        // Right side: scrolling list of entries.
        RectTransform scrollRect = NewRect("List", panel);
        Stretch(scrollRect, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(248f, 56f), new Vector2(-24f, -90f));
        ScrollRect scroll = scrollRect.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("Viewport", scrollRect);
        Stretch(viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
        viewport.gameObject.AddComponent<RectMask2D>();

        listContent = NewRect("Content", viewport);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;

        VerticalLayoutGroup listLayout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        listLayout.spacing = 8f;
        listLayout.padding = new RectOffset(8, 8, 8, 8);
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.vertical = true;

        // Footer hint.
        Text footer = CreateText(panel, "L or Esc to close", 16, TextAnchor.MiddleLeft, TextMuted);
        Stretch(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(24f, 16f), new Vector2(-24f, 48f));

        // Start on the first category.
        selected = 0;
        RebuildList();
    }

    // ------------------------------------------------------------------
    //  HELPERS
    // ------------------------------------------------------------------

    /// <summary>
    /// The new Input System needs its own UI module, or buttons never receive clicks.
    /// Runs in Awake only, never per frame.
    /// </summary>
    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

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

    private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                                Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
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

    private static List<Category> DefaultCategories()
    {
        // Placeholder names from the design doc. Replace with data assets later.
        return new List<Category>
        {
            new Category
            {
                name = "Landmarks",
                entries = new List<Entry>
                {
                    new Entry { title = "The Kapre's Tree", hint = "Enormous. Visible from two biomes away." },
                }
            },
            new Category
            {
                name = "Masks",
                entries = new List<Entry>
                {
                    new Entry { title = "Wooden Mask", hint = "Carved flat planes. A folk-horror object." },
                    new Entry { title = "Bandage Wrap", hint = "Not a person under there." },
                    new Entry { title = "Lantern-visor", hint = "Your own light, back at your face." },
                }
            },
            new Category
            {
                name = "Biomes",
                entries = new List<Entry>
                {
                    new Entry { title = "Woodland", hint = "Dense, dark, sheltered." },
                    new Entry { title = "Marsh / Blackfen", hint = "Water, reeds, mist." },
                    new Entry { title = "Highland / Ruins", hint = "Exposure and wind." },
                }
            },
            new Category
            {
                name = "Fire",
                entries = new List<Entry>
                {
                    new Entry { title = "Wet ground", hint = "Smoulders and self-extinguishes." },
                    new Entry { title = "Woodland", hint = "Spreads normally." },
                    new Entry { title = "Dry highland", hint = "Runs fast. Light nothing here." },
                }
            },
        };
    }
}
