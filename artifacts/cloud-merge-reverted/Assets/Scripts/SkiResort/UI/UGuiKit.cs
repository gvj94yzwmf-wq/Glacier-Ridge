using System.Collections.Generic;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlpineResort.UI
{
    /// <summary>
    /// Colours shared by every uGUI widget. Each one switches to a brighter or darker variant when
    /// the high-contrast HUD option is on, which is what keeps the interface legible over sunlit snow.
    /// </summary>
    public static class HudPalette
    {
        private static readonly Color InkNormal = new Color(0.03f, 0.05f, 0.08f, 0.92f);
        private static readonly Color InkHigh = new Color(0.01f, 0.02f, 0.03f, 0.98f);
        private static readonly Color CardNormal = new Color(0.10f, 0.13f, 0.18f, 0.95f);
        private static readonly Color CardHigh = new Color(0.04f, 0.06f, 0.09f, 0.99f);
        private static readonly Color CardRaisedNormal = new Color(0.14f, 0.18f, 0.24f, 0.96f);
        private static readonly Color CardRaisedHigh = new Color(0.07f, 0.10f, 0.14f, 0.99f);
        private static readonly Color AmberNormal = new Color(0.95f, 0.62f, 0.2f, 1f);
        private static readonly Color AmberHigh = new Color(1f, 0.72f, 0.24f, 1f);
        private static readonly Color AmberSoftNormal = new Color(0.98f, 0.76f, 0.36f, 1f);
        private static readonly Color AmberSoftHigh = new Color(1f, 0.84f, 0.5f, 1f);
        private static readonly Color TextNormal = new Color(0.90f, 0.93f, 0.97f, 1f);
        private static readonly Color TextHigh = Color.white;
        private static readonly Color DimNormal = new Color(0.63f, 0.69f, 0.77f, 1f);
        private static readonly Color DimHigh = new Color(0.88f, 0.91f, 0.96f, 1f);
        private static readonly Color FaintNormal = new Color(0.44f, 0.50f, 0.58f, 1f);
        private static readonly Color FaintHigh = new Color(0.74f, 0.79f, 0.86f, 1f);
        private static readonly Color GoodNormal = new Color(0.55f, 0.95f, 0.65f, 1f);
        private static readonly Color GoodHigh = new Color(0.55f, 1f, 0.62f, 1f);
        private static readonly Color BadNormal = new Color(1f, 0.50f, 0.45f, 1f);
        private static readonly Color BadHigh = new Color(1f, 0.58f, 0.5f, 1f);
        private static readonly Color ColdNormal = new Color(0.70f, 0.86f, 1f, 1f);
        private static readonly Color ColdHigh = new Color(0.78f, 0.92f, 1f, 1f);
        private static readonly Color WarmNormal = new Color(1f, 0.86f, 0.55f, 1f);
        private static readonly Color WarmHigh = new Color(1f, 0.9f, 0.62f, 1f);
        private static readonly Color TrackNormal = new Color(0.16f, 0.20f, 0.26f, 1f);
        private static readonly Color TrackHigh = new Color(0.08f, 0.10f, 0.13f, 1f);

        public static Color Ink { get { return HudStyle.HighContrastNow ? InkHigh : InkNormal; } }
        public static Color Card { get { return HudStyle.HighContrastNow ? CardHigh : CardNormal; } }
        public static Color CardRaised { get { return HudStyle.HighContrastNow ? CardRaisedHigh : CardRaisedNormal; } }
        public static Color Amber { get { return HudStyle.HighContrastNow ? AmberHigh : AmberNormal; } }
        public static Color AmberSoft { get { return HudStyle.HighContrastNow ? AmberSoftHigh : AmberSoftNormal; } }
        public static Color Text { get { return HudStyle.HighContrastNow ? TextHigh : TextNormal; } }
        public static Color Dim { get { return HudStyle.HighContrastNow ? DimHigh : DimNormal; } }
        public static Color Faint { get { return HudStyle.HighContrastNow ? FaintHigh : FaintNormal; } }
        public static Color Good { get { return HudStyle.HighContrastNow ? GoodHigh : GoodNormal; } }
        public static Color Bad { get { return HudStyle.HighContrastNow ? BadHigh : BadNormal; } }
        public static Color Cold { get { return HudStyle.HighContrastNow ? ColdHigh : ColdNormal; } }
        public static Color Warm { get { return HudStyle.HighContrastNow ? WarmHigh : WarmNormal; } }
        public static Color Track { get { return HudStyle.HighContrastNow ? TrackHigh : TrackNormal; } }
        public static Color Shadow { get { return new Color(0f, 0f, 0f, 0.55f); } }

        public static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }

    /// <summary>
    /// Factory for the uGUI HUD. Everything is built from the baked art in Resources/Ui and falls
    /// back to flat colour when a texture is missing, so the interface still works from a bare build.
    /// </summary>
    public static class UGuiKit
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        private static Font _font;
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        public static Font Font
        {
            get
            {
                if (_font != null)
                    return _font;
                try
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch
                {
                    _font = null;
                }
                if (_font == null)
                {
                    try
                    {
                        _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                    catch
                    {
                        _font = null;
                    }
                }
                if (_font == null)
                {
                    // Last resort for builds that stripped the built-in font: use the OS face.
                    _font = Font.CreateDynamicFontFromOSFont("Arial", 14);
                }
                return _font;
            }
        }

        // ---- Hierarchy ------------------------------------------------------

        public static RectTransform Node(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            if (parent != null)
                rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void Clear(Transform parent)
        {
            if (parent == null)
                return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }

        // ---- Sprites --------------------------------------------------------

        /// <summary>Nine-sliced sprite from Resources/Ui, or null when the art is absent.</summary>
        public static Sprite Art(string name)
        {
            return Art(name, 0);
        }

        public static Sprite Art(string name, int border)
        {
            string key = name + "#" + border;
            Sprite cached;
            if (Sprites.TryGetValue(key, out cached))
                return cached;

            Texture2D texture = UiSkin.Get(name);
            if (texture == null)
            {
                Sprites[key] = null;
                return null;
            }

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            sprite.name = name;
            Sprites[key] = sprite;
            return sprite;
        }

        public static Sprite IconSprite(HudIcon icon, bool small)
        {
            string key = "icon:" + icon + ":" + small;
            Sprite cached;
            if (Sprites.TryGetValue(key, out cached))
                return cached;

            Texture2D texture = UiSkin.Icon(icon, small);
            if (texture == null)
                texture = HudIcons.Get(icon);
            Sprite sprite = null;
            if (texture != null)
            {
                sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                sprite.name = icon.ToString();
            }
            Sprites[key] = sprite;
            return sprite;
        }

        // ---- Images and text ------------------------------------------------

        public static Image Image(string name, Transform parent, string art, int border, Color tint)
        {
            RectTransform rect = Node(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            Sprite sprite = string.IsNullOrEmpty(art) ? null : Art(art, border);
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = HudStyle.AccentArt(art) ? tint : HudStyle.Chrome(tint);
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string value, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            RectTransform rect = Node("Label", parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = HudStyle.Font(size);
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1f;
            if (HudStyle.HighContrastNow)
            {
                // A hard drop shadow keeps small type readable where a panel edge meets bright snow.
                Shadow shadow = text.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
                shadow.effectDistance = new Vector2(1f, -1f);
            }
            return text;
        }

        public static Text Shadowed(Text text, float alpha = 0.55f)
        {
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        // ---- Layout ---------------------------------------------------------

        public static LayoutElement Size(Component component, float width, float height)
        {
            LayoutElement element = component.GetComponent<LayoutElement>();
            if (element == null)
                element = component.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f)
            {
                element.minWidth = width;
                element.preferredWidth = width;
            }
            if (height >= 0f)
            {
                element.minHeight = height;
                element.preferredHeight = height;
            }
            return element;
        }

        public static LayoutElement Flexible(Component component, float flexibleWidth = 0f, float flexibleHeight = 0f)
        {
            LayoutElement element = component.GetComponent<LayoutElement>();
            if (element == null)
                element = component.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
            return element;
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing, int padding, TextAnchor align = TextAnchor.UpperLeft)
        {
            RectTransform rect = Node("Column", parent);
            VerticalLayoutGroup group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = align;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing, int padding, TextAnchor align = TextAnchor.MiddleLeft)
        {
            RectTransform rect = Node("Row", parent);
            HorizontalLayoutGroup group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = align;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            return group;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing, RectOffset padding, TextAnchor align = TextAnchor.MiddleLeft)
        {
            HorizontalLayoutGroup group = Row(parent, spacing, 0, align);
            group.padding = padding;
            return group;
        }

        public static GameObject Spacer(Transform parent, float width, float height, float flexibleWidth = 0f)
        {
            RectTransform rect = Node("Spacer", parent);
            LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();
            element.minWidth = width;
            element.preferredWidth = width;
            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleWidth = flexibleWidth;
            return rect.gameObject;
        }

        // ---- Buttons --------------------------------------------------------

        /// <summary>Adds the press punch once, so every button in the HUD answers a click.</summary>
        public static HudPressPunch PressFeedback(Button button)
        {
            if (button == null)
                return null;
            HudPressPunch punch = button.GetComponent<HudPressPunch>();
            if (punch == null)
                punch = button.gameObject.AddComponent<HudPressPunch>();
            return punch;
        }

        public static Button Button(Transform parent, string label, UnityEngine.Events.UnityAction onClick, bool amber = false, int fontSize = 12)
        {
            Image background = Image("Button", parent, amber ? "button-amber" : "button", 16,
                amber ? Color.white : Color.white);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (onClick != null)
                button.onClick.AddListener(onClick);

            Text text = Label(background.transform, label, fontSize, amber ? new Color(0.09f, 0.10f, 0.12f) : HudPalette.Text, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 6f, 2f, 6f, 2f);
            text.fontStyle = amber ? FontStyle.Bold : FontStyle.Normal;
            PressFeedback(button);
            return button;
        }

        public static Button IconButton(Transform parent, HudIcon icon, string tooltip, int pixels, bool accent = false, int box = 30)
        {
            box = Mathf.RoundToInt(HudStyle.Icon(box));
            Image background = Image("IconButton", parent, accent ? "iconbutton-active" : "iconbutton", 14, Color.white);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.55f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Size(background, box, box);

            Image glyph = Image("Glyph", background.transform, null, 0, accent ? new Color(0.08f, 0.09f, 0.11f) : Color.white);
            Sprite sprite = IconSprite(icon, pixels <= 16);
            glyph.sprite = sprite;
            glyph.preserveAspect = true;
            if (sprite == null)
            {
                Text fallback = Label(glyph.transform, "?", 11, HudPalette.Text, TextAnchor.MiddleCenter);
                Stretch(fallback.rectTransform, 0f, 0f, 0f, 0f);
            }
            float inset = box * 0.22f;
            Stretch(glyph.rectTransform, inset, inset, inset, inset);
            if (!string.IsNullOrEmpty(tooltip))
                Tip(button.gameObject, tooltip);
            PressFeedback(button);
            return button;
        }

        public static Button TextTab(Transform parent, string label, UnityEngine.Events.UnityAction onClick, float width)
        {
            Button button = Button(parent, label, onClick, false, 11);
            Size(button, width, 26f);
            return button;
        }

        // ---- Compound widgets ----------------------------------------------

        public static Image Card(Transform parent, string title, out RectTransform body, float minHeight = 0f)
        {
            Image background = Image("Card", parent, "card", 18, Color.white);
            VerticalLayoutGroup column = background.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = HudStyle.CardSpacing;
            column.padding = new RectOffset(HudStyle.CardPadding, HudStyle.CardPadding, HudStyle.Compact ? 5 : 7, HudStyle.Compact ? 6 : 8);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            if (minHeight > 0f)
                Size(background, -1f, HudStyle.Row(minHeight));

            if (!string.IsNullOrEmpty(title))
            {
                Text heading = Label(background.transform, title, 11, HudPalette.Amber);
                heading.fontStyle = FontStyle.Bold;
                Size(heading, -1f, 15f);
            }

            RectTransform columnRect = Node("Body", background.transform);
            VerticalLayoutGroup bodyGroup = columnRect.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyGroup.spacing = HudStyle.CardSpacing;
            bodyGroup.padding = new RectOffset(0, 0, 0, 0);
            bodyGroup.childControlWidth = true;
            bodyGroup.childControlHeight = true;
            bodyGroup.childForceExpandWidth = true;
            bodyGroup.childForceExpandHeight = false;
            body = columnRect;
            return background;
        }

        public static Text Line(Transform parent, string value, int size, Color color, float height = 14f)
        {
            Text text = Label(parent, value, size, color);
            Size(text, -1f, HudStyle.TextHeight(height));
            return text;
        }

        public static Text Wrapped(Transform parent, string value, int size, Color color, float height)
        {
            Text text = Label(parent, value, size, color);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            Size(text, -1f, HudStyle.TextHeight(height));
            return text;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, UnityEngine.Events.UnityAction<float> onChanged, float height = 16f)
        {
            RectTransform root = Node("Slider", parent);
            Size(root, -1f, height);

            Image track = Image("Track", root, "scrollbar", 0, new Color(0.10f, 0.13f, 0.18f, 1f));
            Stretch(track.rectTransform, 2f, height * 0.32f, 2f, height * 0.32f);

            RectTransform fillArea = Node("Fill Area", root);
            Stretch(fillArea, 2f, height * 0.32f, 2f, height * 0.32f);
            Image fill = Image("Fill", fillArea, "scrollbar-thumb", 0, HudPalette.Amber);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);

            Image handle = Image("Handle", root, "button", 12, new Color(0.93f, 0.95f, 0.99f, 1f));
            // The Slider drives this rect's anchors; the base size only needs the grip width.
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(10f, 0f);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.value = Mathf.Clamp(value, min, max);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onChanged != null)
                slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        public static InputField Field(Transform parent, string value, float width, UnityEngine.Events.UnityAction<string> onChanged)
        {
            Image background = Image("Field", parent, "textfield", 14, Color.white);
            background.raycastTarget = true;
            Size(background, width, 22f);

            Text text = Label(background.transform, value, 11, HudPalette.Text, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 7f, 2f, 7f, 2f);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            InputField field = background.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.targetGraphic = background;
            field.text = value;
            field.characterLimit = 9;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onChanged != null)
                field.onValueChanged.AddListener(onChanged);
            return field;
        }

        public static ScrollRect Scroller(Transform parent, out RectTransform content, float height = -1f, bool showBar = true)
        {
            RectTransform root = Node("Scroll", parent);
            if (height >= 0f)
                Size(root, -1f, height);
            else
                Flexible(root, 0f, 1f);

            // The backing is the scroll view's raycast target: cards and text do not take pointers,
            // so the wheel and drag have to land on this surface instead.
            Image backing = Image("Backing", root, null, 0, new Color(0f, 0f, 0f, 0.12f));
            backing.raycastTarget = true;
            Stretch(backing.rectTransform);

            RectTransform viewport = Node("Viewport", root);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(0f, 0f);
            viewport.offsetMax = new Vector2(showBar ? -9f : 0f, 0f);
            RectMask2D mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;

            content = Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 5f;
            column.padding = new RectOffset(2, 2, 2, 6);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 26f;
            scroll.inertia = false;

            if (showBar)
            {
                Image barBack = Image("Bar", root, "scrollbar", 0, new Color(0.06f, 0.08f, 0.11f, 0.9f));
                barBack.raycastTarget = true;
                RectTransform barRect = barBack.rectTransform;
                barRect.anchorMin = new Vector2(1f, 0f);
                barRect.anchorMax = new Vector2(1f, 1f);
                barRect.pivot = new Vector2(1f, 1f);
                barRect.anchoredPosition = Vector2.zero;
                barRect.sizeDelta = new Vector2(8f, 0f);

                Image thumb = Image("Thumb", barBack.transform, "scrollbar-thumb", 0, new Color(0.36f, 0.45f, 0.57f, 1f));
                thumb.raycastTarget = true;
                RectTransform thumbRect = thumb.rectTransform;
                thumbRect.anchorMin = Vector2.zero;
                thumbRect.anchorMax = Vector2.one;
                thumbRect.offsetMin = new Vector2(1f, 1f);
                thumbRect.offsetMax = new Vector2(-1f, -1f);

                Scrollbar bar = barBack.gameObject.AddComponent<Scrollbar>();
                bar.handleRect = thumbRect;
                bar.targetGraphic = thumb;
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.navigation = new Navigation { mode = Navigation.Mode.None };
                scroll.verticalScrollbar = bar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }

            scroll.verticalNormalizedPosition = 1f;
            return scroll;
        }

        // ---- Tooltips -------------------------------------------------------

        public static void Tip(GameObject target, string text)
        {
            HudTooltipTrigger trigger = target.GetComponent<HudTooltipTrigger>();
            if (trigger == null)
                trigger = target.AddComponent<HudTooltipTrigger>();
            trigger.Text = text;
        }

        // ---- Text helpers ---------------------------------------------------

        public static string Money(double value)
        {
            return LoanBook.FormatMoney(value);
        }
    }

    /// <summary>Tracks which control the pointer is resting on so the HUD can draw one floating tip.</summary>
    public sealed class HudTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string Text = "";
        public static HudTooltipTrigger Active;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!string.IsNullOrEmpty(Text))
                Active = this;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Active == this)
                Active = null;
        }

        private void OnDisable()
        {
            if (Active == this)
                Active = null;
        }
    }

    /// <summary>Keeps the HUD inside notches and rounded display corners.</summary>
    public sealed class HudSafeArea : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _last = new Rect(0f, 0f, 0f, 0f);

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        private void Update()
        {
            Rect area = Screen.safeArea;
            if (area == _last || Screen.width <= 0 || Screen.height <= 0)
                return;
            _last = area;
            if (_rect == null)
                _rect = (RectTransform)transform;
            Vector2 min = area.position;
            Vector2 max = area.position + area.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Horizontal meter used for run quality, progress and demand.</summary>
    public sealed class HudBar : MaskableGraphic
    {
        public float Amount = 1f;
        public Color Fill = Color.white;
        public Color Track = new Color(0.16f, 0.20f, 0.26f, 1f);
        public float Radius = 3f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            AddQuadPublic(vh, rect, new Color(Track.r, Track.g, Track.b, Track.a * color.a));
            float amount = Mathf.Clamp01(Amount);
            if (amount <= 0.001f)
                return;
            Rect filled = new Rect(rect.x, rect.y, Mathf.Max(2f, rect.width * amount), rect.height);
            AddQuadPublic(vh, filled, new Color(Fill.r, Fill.g, Fill.b, Fill.a * color.a));
        }

        public static void AddQuadPublic(VertexHelper vh, Rect rect, Color tint)
        {
            int index = vh.currentVertCount;
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, Vector2.up);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector2.one);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, Vector2.right);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }

    /// <summary>Fill chart for the finance history and stock sparklines.</summary>
    public sealed class HudChart : MaskableGraphic
    {
        public readonly List<double> Values = new List<double>();
        public Color Line = new Color(0.4f, 0.9f, 0.6f, 1f);
        public Color Base = new Color(0.10f, 0.13f, 0.18f, 0.9f);
        public int Points = 48;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
                return;
            HudBar.AddQuadPublic(vh, rect, new Color(Base.r, Base.g, Base.b, Base.a * color.a));
            if (Values == null || Values.Count < 2)
                return;

            double min = double.MaxValue;
            double max = double.MinValue;
            for (int i = 0; i < Values.Count; i++)
            {
                if (Values[i] < min) min = Values[i];
                if (Values[i] > max) max = Values[i];
            }
            double span = max - min;
            if (span < System.Math.Abs(max) * 0.02 + 0.0001)
            {
                double mid = (max + min) * 0.5;
                double pad = System.Math.Abs(max) * 0.02 + 0.01;
                min = mid - pad;
                max = mid + pad;
            }

            int count = Mathf.Min(Values.Count, Mathf.Max(2, Points));
            float step = rect.width / (count - 1);
            Vector3 previous = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                double value = Values[Values.Count - count + i];
                float normalised = (float)((value - min) / (max - min));
                Vector3 point = new Vector3(rect.xMin + i * step, rect.yMin + Mathf.Lerp(2f, rect.height - 2f, normalised), 0f);
                if (i > 0)
                {
                    float width = Mathf.Max(1.6f, rect.height * 0.05f);
                    float dx = point.x - previous.x;
                    float dy = point.y - previous.y;
                    float length = Mathf.Sqrt(dx * dx + dy * dy);
                    if (length < 0.001f)
                        continue;
                    float nx = -dy / length * width * 0.5f;
                    float ny = dx / length * width * 0.5f;
                    int index = vh.currentVertCount;
                    Color tint = new Color(Line.r, Line.g, Line.b, Line.a * color.a);
                    vh.AddVert(new Vector3(previous.x + nx, previous.y + ny), tint, Vector2.zero);
                    vh.AddVert(new Vector3(previous.x - nx, previous.y - ny), tint, Vector2.zero);
                    vh.AddVert(new Vector3(point.x - nx, point.y - ny), tint, Vector2.zero);
                    vh.AddVert(new Vector3(point.x + nx, point.y + ny), tint, Vector2.zero);
                    vh.AddTriangle(index, index + 1, index + 2);
                    vh.AddTriangle(index, index + 2, index + 3);
                }
                previous = point;
            }
        }
    }

    /// <summary>Vector minimap: the HUD feeds it normalised run lines, lift dots and the skier.</summary>
    public sealed class HudMinimap : MaskableGraphic
    {
        public readonly List<Vector2[]> Lines = new List<Vector2[]>();
        public readonly List<Color> LineColors = new List<Color>();
        public readonly List<Vector2> Markers = new List<Vector2>();
        public readonly List<Color> MarkerColors = new List<Color>();
        public readonly List<float> MarkerSizes = new List<float>();
        public Color Backdrop = new Color(0.05f, 0.08f, 0.11f, 0.96f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 1f || rect.height <= 1f)
                return;
            HudBar.AddQuadPublic(vh, rect, new Color(Backdrop.r, Backdrop.g, Backdrop.b, Backdrop.a * color.a));

            for (int i = 0; i < Lines.Count; i++)
            {
                Vector2[] line = Lines[i];
                if (line == null || line.Length < 2)
                    continue;
                Color tint = i < LineColors.Count ? LineColors[i] : Color.white;
                tint.a *= color.a;
                for (int p = 1; p < line.Length; p++)
                {
                    Vector2 a = new Vector2(rect.xMin + line[p - 1].x * rect.width, rect.yMin + line[p - 1].y * rect.height);
                    Vector2 b = new Vector2(rect.xMin + line[p].x * rect.width, rect.yMin + line[p].y * rect.height);
                    AddLine(vh, a, b, tint, 1.8f);
                }
            }

            for (int i = 0; i < Markers.Count; i++)
            {
                Vector2 centre = new Vector2(rect.xMin + Markers[i].x * rect.width, rect.yMin + Markers[i].y * rect.height);
                Color tint = i < MarkerColors.Count ? MarkerColors[i] : Color.white;
                tint.a *= color.a;
                float size = i < MarkerSizes.Count ? MarkerSizes[i] : 2.5f;
                AddQuad(vh, new Rect(centre.x - size, centre.y - size, size * 2f, size * 2f), tint);
            }
        }

        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, Color tint, float width)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.001f)
                return;
            Vector2 normal = new Vector2(-delta.y, delta.x) / length * (width * 0.5f);
            int index = vh.currentVertCount;
            vh.AddVert(new Vector3(a.x + normal.x, a.y + normal.y), tint, Vector2.zero);
            vh.AddVert(new Vector3(a.x - normal.x, a.y - normal.y), tint, Vector2.zero);
            vh.AddVert(new Vector3(b.x - normal.x, b.y - normal.y), tint, Vector2.zero);
            vh.AddVert(new Vector3(b.x + normal.x, b.y + normal.y), tint, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }

        private static void AddQuad(VertexHelper vh, Rect rect, Color tint)
        {
            int index = vh.currentVertCount;
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, Vector2.up);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector2.one);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, Vector2.right);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
