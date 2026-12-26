using System;
using System.IO;
using Hidden.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hidden.Editor
{
    // Builds Game.unity from code so the scene is never hand-wired and the same run gives the same scene.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        public const string SpriteMaterialPath = "Assets/_Project/Art/Generated/sprite_unlit.mat";
        public const string ConeMaterialPath = "Assets/_Project/Art/Generated/cone.mat";

        // Edited by hand, unlike the level: the owner changes the prices there.
        public const string EconomyPath = "Assets/_Project/Config/economy.json";

        const string SpriteShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        // Culls back faces, which is why ConeMesh winds clockwise.
        const string ConeShader = "Universal Render Pipeline/2D/Mesh2D-Unlit-Default";
        const string FontName = "LegacyRuntime.ttf";

        const float CameraSize = 8f;
        const float CameraDepth = -10f;
        static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        const float LabelInset = 48f;
        const int PanelTitleSize = 88;
        const int ButtonLabelSize = 60;
        static readonly Vector2 PanelSize = new Vector2(780f, 1090f);
        static readonly Vector2 ButtonSize = new Vector2(540f, 150f);
        const float PanelTitleHeight = 260f;
        const float PanelButtonInset = 610f;
        const float PanelKitInset = 430f;
        const float PanelShopInset = 250f;
        const float PanelBackInset = 70f;
        const float MoneyFontFraction = 0.35f;
        const float BillHeightFraction = 0.28f;
        const int MinMoneyFont = 20;

        [MenuItem("Hidden/Build Game Scene")]
        public static void Create()
        {
            // First, because opening a scene unloads assets nothing references yet and their references save as null.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            HiddenConfig config = ConfigBuilder.LoadOrCreate();
            TextAsset[] levels = LevelBuilder.Write();
            var economy = AssetDatabase.LoadAssetAtPath<TextAsset>(EconomyPath);
            if (economy == null) throw new InvalidOperationException("No economy file at " + EconomyPath + ".");
            Sprite square = LoadSprite(PlaceholderArt.SquarePath);
            Sprite disc = LoadSprite(PlaceholderArt.DiscPath);
            Sprite heart = LoadSprite(PlaceholderArt.HeartPath);
            var figureArt = AssetDatabase.LoadAssetAtPath<FigureArtSet>(FigureArtBuilder.SetPath);
            if (figureArt == null) throw new InvalidOperationException("Figure art missing at " + FigureArtBuilder.SetPath + "; run FigureArtBuilder first.");
            var shopArt = AssetDatabase.LoadAssetAtPath<ShopArtSet>(FigureArtBuilder.ShopSetPath);
            if (shopArt == null) throw new InvalidOperationException("Shop art missing at " + FigureArtBuilder.ShopSetPath + "; run FigureArtBuilder first.");
            var prisonArt = AssetDatabase.LoadAssetAtPath<PrisonArtSet>(FigureArtBuilder.PrisonSetPath);
            if (prisonArt == null) throw new InvalidOperationException("Prison art missing at " + FigureArtBuilder.PrisonSetPath + "; run FigureArtBuilder first.");
            var jobArt = AssetDatabase.LoadAssetAtPath<JobArtSet>(FigureArtBuilder.JobSetPath);
            if (jobArt == null) throw new InvalidOperationException("Job art missing at " + FigureArtBuilder.JobSetPath + "; run FigureArtBuilder first.");
            Material spriteMaterial = LoadOrCreateMaterial(SpriteMaterialPath, SpriteShader);
            Material coneMaterial = LoadOrCreateMaterial(ConeMaterialPath, ConeShader);

            ViewConfig view = config.view;

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = view.background;
            // A 2D unlit scene needs no HDR, and LDR targets are cheaper on phones.
            camera.allowHDR = false;
            cameraObject.transform.position = new Vector3(0f, 0f, CameraDepth);

            var game = new GameObject("Game");
            var controller = game.AddComponent<GameController>();
            var stickInput = game.AddComponent<StickInput>();
            Set(stickInput, "config", config);
            var kitInput = game.AddComponent<KitInput>();

            var levelView = Child(game, "Level").AddComponent<LevelView>();
            Set(levelView, "config", config);
            Set(levelView, "square", square);
            Set(levelView, "spriteMaterial", spriteMaterial);

            var actors = Child(game, "Actors").AddComponent<ActorLayer>();
            Set(actors, "config", config);
            Set(actors, "art", figureArt);
            Set(actors, "itemArt", shopArt);
            Set(actors, "prisonArt", prisonArt);
            Set(actors, "disc", disc);
            Set(actors, "spriteMaterial", spriteMaterial);
            Set(actors, "coneMaterial", coneMaterial);

            Hud hud;
            StickView stickView;
            ShopScreen shop;
            KitScreen kitScreen;
            EscapedScreen escaped;
            KitHud kitHud;
            HomeScreen homeScreen;
            LevelsScreen levelsScreen;
            JobsScreen jobsScreen;
            JobScreen[] jobScreens;
            GiftScreen giftScreen;
            HelpScreen helpScreen;
            LoanScreen loanScreen;
            OutcomeScreen outcomeScreen;
            BuildUi(config, square, disc, heart, shopArt, prisonArt, jobArt, out hud, out stickView, out kitHud, out escaped, out kitScreen, out shop,
                out homeScreen, out levelsScreen, out jobsScreen, out jobScreens, out giftScreen, out helpScreen, out loanScreen, out outcomeScreen);

            // Asleep until the game opens it, so the level's own world is the only one drawn before that.
            var prison = Child(game, "Prison");
            var prisonView = Child(prison, "View").AddComponent<PrisonView>();
            Set(prisonView, "config", config);
            Set(prisonView, "art", figureArt);
            Set(prisonView, "prisonArt", prisonArt);
            Set(prisonView, "square", square);
            Set(prisonView, "disc", disc);
            Set(prisonView, "spriteMaterial", spriteMaterial);
            Set(prisonView, "coneMaterial", coneMaterial);
            prisonView.gameObject.SetActive(false);
            var home = prison.AddComponent<HomeController>();
            Set(home, "config", config);
            Set(home, "prisonView", prisonView);
            Set(home, "screen", homeScreen);
            Set(home, "levels", levelsScreen);
            Set(home, "jobs", jobsScreen);
            Set(home, "jobScreens", jobScreens);
            Set(home, "gift", giftScreen);
            Set(home, "help", helpScreen);
            Set(home, "loan", loanScreen);
            Set(home, "outcome", outcomeScreen);
            BuildEventSystem();

            Set(controller, "config", config);
            Set(controller, "levelFiles", levels);
            Set(controller, "economyJson", economy);
            Set(controller, "levelView", levelView);
            Set(controller, "actors", actors);
            Set(controller, "stickInput", stickInput);
            Set(controller, "stickView", stickView);
            Set(controller, "kitInput", kitInput);
            Set(controller, "kitHud", kitHud);
            Set(controller, "kitScreen", kitScreen);
            Set(controller, "escaped", escaped);
            Set(controller, "home", home);
            Set(controller, "hud", hud);
            Set(controller, "shop", shop);
            Set(controller, "boardCamera", camera);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save " + ScenePath);
        }

        static void BuildUi(HiddenConfig config, Sprite square, Sprite disc, Sprite heart, ShopArtSet shopArt, PrisonArtSet prisonArt, JobArtSet jobArt,
            out Hud hud, out StickView stickView, out KitHud kitHud, out EscapedScreen escaped, out KitScreen kitScreen, out ShopScreen shop,
            out HomeScreen homeScreen, out LevelsScreen levelsScreen, out JobsScreen jobsScreen, out JobScreen[] jobScreens, out GiftScreen giftScreen, out HelpScreen helpScreen, out LoanScreen loanScreen,
            out OutcomeScreen outcomeScreen)
        {
            ViewConfig view = config.view;
            Font font = Resources.GetBuiltinResource<Font>(FontName);
            if (font == null) throw new InvalidOperationException("Built-in font not found: " + FontName);

            var canvasObject = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            // The bar is full width so the colour reaches the cutout; its text sits inside the safe area.
            Image bar = NewImage(canvasObject, "TopBar", square, view.topBar);
            bar.raycastTarget = false;
            Anchor(bar.rectTransform, new Vector2(0f, 1f - view.topBarFraction), Vector2.one);

            var safe = new GameObject("SafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasObject.transform, false);
            Anchor((RectTransform)safe.transform, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeAreaFitter>();

            int labelSize = Mathf.RoundToInt(ReferenceResolution.y * view.topBarFraction * view.labelFontFraction);
            Text label = Label(safe, "LevelLabel", font, labelSize, view.text, TextAnchor.MiddleLeft);
            Anchor(label.rectTransform, new Vector2(0f, 1f - view.topBarFraction), Vector2.one);
            label.rectTransform.offsetMin = new Vector2(LabelInset, label.rectTransform.offsetMin.y);

            Image bill = NewImage(safe, "MoneyBill", shopArt.ui_bill, Color.white);
            bill.raycastTarget = false;
            float billHeight = ReferenceResolution.y * view.topBarFraction * BillHeightFraction;
            bill.rectTransform.anchorMin = bill.rectTransform.anchorMax = new Vector2(0f, 1f - view.topBarFraction / 2f);
            bill.rectTransform.pivot = new Vector2(0f, 0.5f);
            bill.rectTransform.sizeDelta = new Vector2(billHeight * shopArt.ui_bill.rect.width / shopArt.ui_bill.rect.height, billHeight);
            int moneySize = Mathf.RoundToInt(ReferenceResolution.y * view.topBarFraction * MoneyFontFraction);
            Text money = Label(safe, "Money", font, moneySize, view.kit.money, TextAnchor.MiddleLeft);
            Anchor(money.rectTransform, new Vector2(0f, 1f - view.topBarFraction), Vector2.one);
            money.horizontalOverflow = HorizontalWrapMode.Wrap;
            money.verticalOverflow = VerticalWrapMode.Truncate;
            money.resizeTextForBestFit = true;
            money.resizeTextMinSize = MinMoneyFont;
            money.resizeTextMaxSize = moneySize;

            var heartRow = new GameObject("Hearts", typeof(RectTransform));
            heartRow.transform.SetParent(safe.transform, false);
            var heartRect = (RectTransform)heartRow.transform;
            Anchor(heartRect, new Vector2(0f, 1f - view.topBarFraction), Vector2.one);
            heartRect.offsetMax = new Vector2(-LabelInset, heartRect.offsetMax.y);
            float barHeight = ReferenceResolution.y * view.topBarFraction;

            Panel(safe, "CaughtPanel", config, square, font, out GameObject caught, out Text caughtTitle, out Button caughtButton, out Text caughtLabel,
                out Button caughtShop, out Text caughtShopLabel, out Button caughtKit, out Text caughtKitLabel, out Button caughtBack, out Text caughtBackLabel);

            hud = canvasObject.AddComponent<Hud>();
            Set(hud, "levelLabel", label);
            Set(hud, "moneyBill", bill);
            Set(hud, "moneyLabel", money);
            Set(hud, "heartRow", heartRect);
            Set(hud, "heartSprite", heart);
            SetFloat(hud, "heartSize", barHeight * view.heartSizeFraction);
            SetFloat(hud, "heartSpacing", barHeight * view.heartSpacingFraction);
            Set(hud, "caughtPanel", caught);
            Set(hud, "caughtTitle", caughtTitle);
            Set(hud, "caughtButton", caughtButton);
            Set(hud, "caughtButtonLabel", caughtLabel);
            Set(hud, "caughtShopButton", caughtShop);
            Set(hud, "caughtShopLabel", caughtShopLabel);
            Set(hud, "caughtKitButton", caughtKit);
            Set(hud, "caughtKitLabel", caughtKitLabel);
            Set(hud, "caughtBackButton", caughtBack);
            Set(hud, "caughtBackLabel", caughtBackLabel);
            Set(hud, "topBar", bar.gameObject);
            Set(hud, "safeArea", safe);

            var stickObject = new GameObject("Stick", typeof(RectTransform));
            stickObject.transform.SetParent(canvasObject.transform, false);
            Anchor((RectTransform)stickObject.transform, Vector2.zero, Vector2.one);
            Image ring = NewImage(stickObject, "StickRing", disc, view.stickRing);
            Image knob = NewImage(stickObject, "StickKnob", disc, view.stickKnob);
            foreach (Image image in new[] { ring, knob })
            {
                image.raycastTarget = false;
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.zero;
            }

            stickView = stickObject.AddComponent<StickView>();
            Set(stickView, "canvas", canvas);
            Set(stickView, "config", config);
            Set(stickView, "ring", ring.rectTransform);
            Set(stickView, "knob", knob.rectTransform);
            ring.gameObject.SetActive(false);
            knob.gameObject.SetActive(false);

            // Before the safe area, so an end-of-run panel covers the buttons.
            KitHud itemButtons = FullScreen<KitHud>(canvasObject, "KitHud", config, square, font, shopArt);
            itemButtons.transform.SetSiblingIndex(safe.transform.GetSiblingIndex());
            Set(itemButtons, "canvas", canvas);
            Set(itemButtons, "disc", disc);
            kitHud = itemButtons;

            // Over the level's own buttons, which it replaces, and under the stick, which walks the player around it.
            homeScreen = FullScreen<HomeScreen>(canvasObject, "Home", config, square, font, shopArt, prisonArt);
            homeScreen.transform.SetSiblingIndex(stickObject.transform.GetSiblingIndex());
            homeScreen.gameObject.SetActive(false);

            // Under the kit and the shop, which open over it from its buttons.
            escaped = FullScreen<EscapedScreen>(canvasObject, "Escaped", config, square, font, shopArt);
            Set(escaped, "heart", heart);
            escaped.gameObject.SetActive(false);

            levelsScreen = FullScreen<LevelsScreen>(canvasObject, "Levels", config, square, font, shopArt);
            Set(levelsScreen, "heart", heart);
            levelsScreen.gameObject.SetActive(false);

            // Over the end screen and the home, so a job opens from either; the kit and the shop still open over them.
            jobsScreen = FullScreen<JobsScreen>(canvasObject, "Jobs", config, square, font, shopArt, prisonArt);
            jobsScreen.gameObject.SetActive(false);
            jobScreens = new JobScreen[]
            {
                FullScreen<MailScreen>(canvasObject, "MailRoom", config, square, font, shopArt, prisonArt),
                FullScreen<CookingScreen>(canvasObject, "Cooking", config, square, font, shopArt, prisonArt),
                FullScreen<DishesScreen>(canvasObject, "Dishes", config, square, font, shopArt, prisonArt),
                FullScreen<CleaningScreen>(canvasObject, "Cleaning", config, square, font, shopArt, prisonArt),
                FullScreen<WorkshopScreen>(canvasObject, "Workshop", config, square, font, shopArt, prisonArt),
                FullScreen<LibraryScreen>(canvasObject, "Library", config, square, font, shopArt, prisonArt),
                FullScreen<GardenScreen>(canvasObject, "Garden", config, square, font, shopArt, prisonArt),
                FullScreen<LaundryScreen>(canvasObject, "Laundry", config, square, font, shopArt, prisonArt),
            };
            foreach (JobScreen job in jobScreens)
            {
                Set(job, "jobArt", jobArt);
                job.gameObject.SetActive(false);
            }
            giftScreen = FullScreen<GiftScreen>(canvasObject, "Gift", config, square, font, shopArt, prisonArt);
            giftScreen.gameObject.SetActive(false);
            helpScreen = FullScreen<HelpScreen>(canvasObject, "Help", config, square, font, shopArt, prisonArt);
            helpScreen.gameObject.SetActive(false);
            loanScreen = FullScreen<LoanScreen>(canvasObject, "Loan", config, square, font, shopArt, prisonArt);
            loanScreen.gameObject.SetActive(false);
            outcomeScreen = FullScreen<OutcomeScreen>(canvasObject, "Outcome", config, square, font, shopArt, prisonArt);
            outcomeScreen.gameObject.SetActive(false);

            kitScreen = FullScreen<KitScreen>(canvasObject, "KitScreen", config, square, font, shopArt);
            kitScreen.gameObject.SetActive(false);

            // Last on the canvas, so it covers everything; it builds its own contents when the game binds it.
            shop = FullScreen<ShopScreen>(canvasObject, "Shop", config, square, font, shopArt);
            shop.gameObject.SetActive(false);
        }

        static T FullScreen<T>(GameObject canvas, string name, HiddenConfig config, Sprite square, Font font, ShopArtSet art, PrisonArtSet prisonArt = null)
            where T : MonoBehaviour
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            Anchor((RectTransform)go.transform, Vector2.zero, Vector2.one);
            var made = go.AddComponent<T>();
            Set(made, "config", config);
            Set(made, "art", art);
            Set(made, "square", square);
            Set(made, "font", font);
            if (prisonArt != null) Set(made, "prisonArt", prisonArt);
            return made;
        }

        static void Panel(GameObject parent, string name, HiddenConfig config, Sprite square, Font font,
            out GameObject panel, out Text title, out Button button, out Text buttonLabel, out Button shopButton, out Text shopLabel, out Button kitButton, out Text kitLabel,
            out Button backButton, out Text backLabel)
        {
            ViewConfig view = config.view;
            Image background = NewImage(parent, name, square, view.panel);
            panel = background.gameObject;
            RectTransform rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = PanelSize;

            title = Label(panel, "Title", font, PanelTitleSize, view.text, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.sizeDelta = new Vector2(0f, PanelTitleHeight);
            title.rectTransform.anchoredPosition = Vector2.zero;

            button = PanelButton(panel, "Button", square, font, view.button, view.buttonText, PanelButtonInset, out buttonLabel);
            kitButton = PanelButton(panel, "KitButton", square, font, view.wall, view.text, PanelKitInset, out kitLabel);
            shopButton = PanelButton(panel, "ShopButton", square, font, view.wall, view.text, PanelShopInset, out shopLabel);
            backButton = PanelButton(panel, "BackButton", square, font, view.wall, view.text, PanelBackInset, out backLabel);
            backLabel.resizeTextForBestFit = true;
            backLabel.resizeTextMinSize = MinMoneyFont;
            backLabel.resizeTextMaxSize = ButtonLabelSize;
            panel.SetActive(false);
        }

        static Button PanelButton(GameObject panel, string name, Sprite square, Font font, Color color, Color textColor, float inset, out Text label)
        {
            Image face = NewImage(panel, name, square, color);
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            RectTransform rect = face.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = ButtonSize;
            rect.anchoredPosition = new Vector2(0f, inset);

            label = Label(face.gameObject, "Label", font, ButtonLabelSize, textColor, TextAnchor.MiddleCenter);
            Anchor(label.rectTransform, Vector2.zero, Vector2.one);
            return button;
        }

        static Image NewImage(GameObject parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        static Text Label(GameObject parent, string name, Font font, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // With no actions assigned the module picks the default UI actions itself when it enables.
            go.AddComponent<InputSystemUIInputModule>();
        }

        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Sprite missing at " + path + "; run PlaceholderArt first.");
            return sprite;
        }

        static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + shaderName);
            material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void SetFloat(UnityEngine.Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty found = serialized.FindProperty(property);
            if (found == null) throw new InvalidOperationException(target.GetType().Name + " has no field '" + property + "'.");
            found.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(UnityEngine.Object target, string property, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty found = serialized.FindProperty(property);
            if (found == null || !found.isArray) throw new InvalidOperationException(target.GetType().Name + " has no list '" + property + "'.");
            found.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) found.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty found = serialized.FindProperty(property);
            if (found == null) throw new InvalidOperationException(target.GetType().Name + " has no field '" + property + "'.");
            found.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
