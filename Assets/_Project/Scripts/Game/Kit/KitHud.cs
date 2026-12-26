using System.Globalization;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The two item buttons, the hint beside them and the word over a broken bottle; it only draws, KitPad reads the fingers.
    public sealed class KitHud : MonoBehaviour
    {
        // The concept's pixels, in the buttons' own unit.
        const float Border = 8f;
        const float IconScale = 150f / 48f;
        const float BadgeSize = 68f;
        const float BadgeOut = 4f;
        const int BadgeFont = 40;
        const int CrashFont = 36;
        const float CrashWidth = 140f;
        const float CrashHeight = 56f;
        // Never a Strings key, so no real hint can be mistaken for the teaching.
        const string TeachKey = "teach";

        [SerializeField] Canvas canvas;
        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] Sprite square;
        [SerializeField] Sprite disc;
        [SerializeField] Font font;

        sealed class ItemButton
        {
            public RectTransform Root;
            public Image Rim;
            public Image Face;
            public Image Icon;
            public Image Badge;
            public Text Count;
            public int Shown;
        }

        ItemButton[] buttons = new ItemButton[0];
        Text hint;
        Image crash;
        Text crashLabel;
        Image gain;
        Text gainLabel;
        float gainLeft;
        Vec2 gainAt;
        // The start hints, and which of them is next; none are left once it reaches the end.
        string[] taught = new string[0];
        int taughtNext;
        Kit kit;
        KitPad pad;
        string hintKey;
        float hintLeft;
        Vector4 laidFor;

        public Text Hint => hint;
        public string HintText => hint.gameObject.activeSelf ? hint.text : "";
        public bool CrashShown => crash.gameObject.activeSelf;
        public string GainText => gain.gameObject.activeSelf ? gainLabel.text : "";
        public bool ButtonShown(int place) => buttons[place].Root.gameObject.activeSelf;
        public Color RimColour(int place) => buttons[place].Rim.color;
        public string CountText(int place) => buttons[place].Count.text;

        // The middle of a button in screen pixels, where a finger would press it.
        public Vector2 ButtonCentre(int place) => buttons[place].Root.anchoredPosition * canvas.scaleFactor;

        public void Bind(Kit kit, KitPad pad)
        {
            this.kit = kit;
            this.pad = pad;
            if (buttons.Length == 0) Build();
            for (int i = 0; i < buttons.Length; i++)
            {
                int slot = pad.SlotAt(i);
                buttons[i].Shown = -1;
                buttons[i].Root.gameObject.SetActive(slot >= 0);
                if (slot >= 0) buttons[i].Icon.sprite = art.Of(kit.ItemIn(slot));
            }
            laidFor = Vector4.zero;
            HideHint();
            crash.gameObject.SetActive(false);
            gain.gameObject.SetActive(false);
        }

        void Build()
        {
            KitViewConfig look = config.view.kit;
            buttons = new ItemButton[KitPad.Places];
            for (int i = 0; i < buttons.Length; i++)
            {
                RectTransform root = ShopUi.Node(transform, "Item" + i);
                Corner(root);
                var b = new ItemButton
                {
                    Root = root,
                    Rim = ShopUi.Picture(root, "Rim", disc, look.buttonRim),
                    Face = ShopUi.Picture(root, "Face", disc, look.button),
                    Icon = ShopUi.Picture(root, "Icon", null, Color.white),
                    Badge = ShopUi.Picture(root, "Badge", disc, config.view.text),
                };
                b.Count = ShopUi.Label(b.Badge.transform, "Count", font, config.view.buttonText, TextAnchor.MiddleCenter);
                ShopUi.Stretch(b.Count.rectTransform);
                buttons[i] = b;
            }
            hint = ShopUi.Label(transform, "Hint", font, config.view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(hint);
            Corner(hint.rectTransform);
            hint.rectTransform.pivot = Vector2.zero;
            crash = ShopUi.Picture(transform, "Crash", square, config.view.background);
            Corner(crash.rectTransform);
            crashLabel = ShopUi.Label(crash.transform, "Label", font, look.noise, TextAnchor.MiddleCenter);
            crashLabel.text = Strings.Get(Strings.Key.Crash);
            ShopUi.Stretch(crashLabel.rectTransform);
            gain = ShopUi.Picture(transform, "Gain", square, config.view.background);
            Corner(gain.rectTransform);
            gainLabel = ShopUi.Label(gain.transform, "Label", font, look.money, TextAnchor.MiddleCenter);
            ShopUi.Stretch(gainLabel.rectTransform);
        }

        // Measured from the screen's bottom left, like a touch.
        static void Corner(RectTransform rect) => rect.anchorMin = rect.anchorMax = Vector2.zero;

        // The buttons' places go to the pad too, so a finger meets exactly what is drawn.
        public void Lay(int width, int height, Rect safe, CameraFrame frame)
        {
            float scale = canvas.scaleFactor;
            // The canvas learns a new screen size a frame late, so its scale is part of the key.
            var key = new Vector4(width, height, safe.xMax * height + safe.yMin, scale);
            if (key == laidFor) return;
            laidFor = key;
            var layout = new KitButtonsLayout(width, height, width - safe.xMax, safe.yMin, frame.ScreenY(0f, height));
            float unit = layout.Unit / scale;
            float size = layout.Size / scale;
            for (int i = 0; i < buttons.Length; i++)
            {
                Vec2 centre = layout.Centre(i);
                pad.Lay(i, centre, layout.Size / 2f, width * config.view.kit.fullDragScreenWidth);
                ItemButton b = buttons[i];
                b.Root.anchoredPosition = new Vector2(centre.X, centre.Y) / scale;
                b.Root.sizeDelta = Vector2.one * size;
                b.Rim.rectTransform.sizeDelta = Vector2.one * size;
                b.Face.rectTransform.sizeDelta = Vector2.one * (size - 2f * Border * unit);
                ShopUi.Fit(b.Icon, IconScale * unit, 0f, 0f);
                b.Badge.rectTransform.sizeDelta = Vector2.one * (BadgeSize * unit);
                b.Badge.rectTransform.anchoredPosition = Vector2.one * (size / 2f + (BadgeOut - BadgeSize / 2f) * unit);
                b.Count.fontSize = Mathf.RoundToInt(BadgeFont * unit);
            }
            float right = safe.xMax;
            for (int i = 0; i < buttons.Length; i++)
                if (pad.SlotAt(i) >= 0) right = Mathf.Min(right, layout.Centre(i).X - layout.Size / 2f);
            var words = new KitHintLayout(width, safe.xMin, safe.yMin, right, frame.ScreenY(0f, height));
            hint.fontSize = hint.resizeTextMaxSize = Mathf.RoundToInt(words.Font / scale);
            hint.resizeTextMinSize = Mathf.RoundToInt(words.SmallestFont / scale);
            hint.rectTransform.anchoredPosition = new Vector2(words.X, words.Y) / scale;
            hint.rectTransform.sizeDelta = new Vector2(words.W, words.H) / scale;
            crash.rectTransform.sizeDelta = new Vector2(CrashWidth, CrashHeight) * unit;
            crashLabel.fontSize = Mathf.RoundToInt(CrashFont * unit);
            gain.rectTransform.sizeDelta = new Vector2(CrashWidth, CrashHeight) * unit;
            gainLabel.fontSize = Mathf.RoundToInt(CrashFont * unit);
        }

        // Says it for a moment; saying the same again only starts the time anew.
        public void Say(string key)
        {
            taughtNext = taught.Length;
            hintLeft = config.view.kit.hintSeconds;
            if (key == hintKey) return;
            hintKey = key;
            hint.text = Strings.Get(key);
            hint.gameObject.SetActive(true);
        }

        // Hints one after the other; any other hint cancels what is left.
        public void Teach(params string[] lines)
        {
            taught = lines;
            taughtNext = 0;
            if (lines.Length > 0) ShowNextTeaching();
        }

        void ShowNextTeaching()
        {
            hintLeft = config.view.kit.hintSeconds;
            hintKey = TeachKey;
            hint.text = taught[taughtNext++];
            hint.gameObject.SetActive(true);
        }

        // A bill taken from a guard says how much; a new one replaces the old.
        public void ShowGain(int amount, Vec2 at)
        {
            gainAt = at;
            gainLeft = config.view.kit.gainSeconds;
            gainLabel.text = MoneyText.Gain(amount);
            gain.gameObject.SetActive(true);
        }

        void HideHint()
        {
            taughtNext = taught.Length;
            hintLeft = 0f;
            hintKey = null;
            hint.gameObject.SetActive(false);
        }

        public void Refresh(Run run, ThrowView thrown, CameraFrame frame, int width, int height, float dt)
        {
            for (int i = 0; i < buttons.Length; i++) ShowButton(buttons[i], pad.SlotAt(i), run);
            ShowHint(run.Over, dt);
            ShowGainChip(frame, width, height, dt);

            bool crashed = thrown.CrashSeconds >= 0f;
            if (crash.gameObject.activeSelf != crashed) crash.gameObject.SetActive(crashed);
            if (!crashed) return;
            var at = new Vector2(frame.ScreenX(thrown.CrashAt.X, width, height), frame.ScreenY(thrown.CrashAt.Y + config.view.kit.crashRise, height));
            crash.rectTransform.anchoredPosition = at / canvas.scaleFactor;
        }

        void ShowGainChip(CameraFrame frame, int width, int height, float dt)
        {
            if (!gain.gameObject.activeSelf) return;
            gainLeft -= dt;
            if (gainLeft <= 0f)
            {
                gain.gameObject.SetActive(false);
                return;
            }
            var at = new Vector2(frame.ScreenX(gainAt.X, width, height), frame.ScreenY(gainAt.Y, height));
            gain.rectTransform.anchoredPosition = at / canvas.scaleFactor;
        }

        void ShowButton(ItemButton b, int slot, Run run)
        {
            bool shown = slot >= 0 && !run.Over;
            if (b.Root.gameObject.activeSelf != shown) b.Root.gameObject.SetActive(shown);
            if (!shown) return;

            int left = kit.Left(slot);
            if (left != b.Shown)
            {
                b.Shown = left;
                b.Count.text = left.ToString(CultureInfo.InvariantCulture);
            }
            KitViewConfig look = config.view.kit;
            bool held = pad.HeldSlot == slot && left > 0;
            bool works = run.CanTap(slot);
            b.Rim.color = held && pad.Cancelling ? look.cancel : held || works ? config.view.button : look.buttonRim;
            bool usable = works || left > 0 && KitCatalogue.Of(kit.ItemIn(slot)).Thrown;
            b.Icon.color = new Color(1f, 1f, 1f, usable ? 1f : look.unlitAlpha);
        }

        void ShowHint(bool over, float dt)
        {
            if (pad.HeldSlot >= 0 && kit.Left(pad.HeldSlot) > 0)
            {
                Say(pad.Aiming ? Strings.Key.HintLetGo : pad.Cancelling ? Strings.Key.HintCancel : Strings.Key.HintThrow);
                return;
            }
            if (hintKey == null) return;
            hintLeft -= dt;
            if (hintLeft <= 0f && hintKey == TeachKey && taughtNext < taught.Length && !over)
            {
                ShowNextTeaching();
                return;
            }
            // These two speak to a finger that is still down.
            bool stale = hintKey == Strings.Key.HintLetGo || hintKey == Strings.Key.HintCancel;
            if (hintLeft <= 0f || over || stale) HideHint();
        }
    }
}
