using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The few building blocks the shop screen is made of; nothing takes a touch unless it is a button.
    static class ShopUi
    {
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        public static RectTransform Node(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static RectTransform Stretched(Transform parent, string name)
        {
            RectTransform rect = Node(parent, name);
            Stretch(rect);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            var image = Node(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string name, Font font, Color color, TextAnchor anchor)
        {
            var text = Node(parent, name).gameObject.AddComponent<Text>();
            text.font = font;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Text Words(Transform parent, string name, Font font, Color color, TextAnchor anchor, string words = "")
        {
            Text text = Label(parent, name, font, color, anchor);
            text.text = words;
            return text;
        }

        // Every phone brings its own font, so words that only just fit here get smaller there instead of spilling over.
        public static void ShrinkToFit(Text text)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
        }

        // Words that must stay on one line: the size drops until they fit the width, never below the smallest.
        public static void FitLine(Text text, float maxSize, float minSize)
        {
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            int size = Mathf.RoundToInt(maxSize);
            text.fontSize = size;
            float width = text.rectTransform.rect.width;
            float wanted = text.preferredWidth;
            if (wanted > width && wanted > 0f) size = Mathf.Max(Mathf.RoundToInt(minSize), Mathf.FloorToInt(size * width / wanted));
            text.fontSize = size;
        }

        public static Button Press(Image face, UnityEngine.Events.UnityAction pressed)
        {
            face.raycastTarget = true;
            // A tap area larger than its drawing is a clear image, which needs no draw call.
            face.canvasRenderer.cullTransparentMesh = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            // A key press must not walk from the shop to the panel behind it.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(pressed);
            return button;
        }

        // A bill that many pixels wide with its middle at x, y from the parent's top left.
        public static void PlaceBill(Image bill, float width, float unit, float x, float y)
        {
            Rect parent = ((RectTransform)bill.transform.parent).rect;
            Fit(bill, width / BillStack.BillWidth * unit, x - parent.width / 2f, parent.height / 2f - y);
        }

        public static void Place(RectTransform rect, Box box)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = TopLeft;
            rect.anchoredPosition = new Vector2(box.X, -box.Y);
            rect.sizeDelta = new Vector2(box.W, box.H);
        }

        public static void Place(Text text, Box box, float fontSize)
        {
            Place(text.rectTransform, box);
            text.fontSize = Mathf.RoundToInt(fontSize);
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = text.fontSize / 2;
        }

        // Draws a sprite at one art unit's size with its own pivot on the point, measured from the parent's middle.
        public static void Fit(Image image, float unit, float x, float y)
        {
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Middle;
            rect.anchoredPosition = new Vector2(x, y);
            Sprite sprite = image.sprite;
            if (sprite == null) return;
            Vector2 size = sprite.rect.size;
            rect.pivot = sprite.pivot / size;
            rect.sizeDelta = size / sprite.pixelsPerUnit * unit;
        }
    }
}
