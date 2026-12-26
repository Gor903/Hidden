using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class SceneBuilderTests
    {
        [SetUp]
        public void OpenGameScene() => EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);

        [Test]
        public void GameScene_EveryComponentIsFullyWired()
        {
            AssertWired<GameController>();
            AssertWired<LevelView>();
            AssertWired<ActorLayer>();
            AssertWired<StickInput>();
            AssertWired<StickView>();
            AssertWired<Hud>();
            AssertWired<ShopScreen>();
            AssertWired<KitScreen>();
            AssertWired<EscapedScreen>();
            AssertWired<KitHud>();
            AssertWired<KitInput>();
            AssertWired<HomeController>();
            AssertWired<PrisonView>();
            AssertWired<HomeScreen>();
            AssertWired<LevelsScreen>();
            AssertWired<JobsScreen>();
            AssertWired<LaundryScreen>();
            AssertWired<GiftScreen>();
            AssertWired<HelpScreen>();
            AssertWired<LoanScreen>();
            AssertWired<OutcomeScreen>();
        }

        [Test]
        public void GameScene_ControllerUsesTheBuiltConfigAndLevel()
        {
            var controller = AssertWired<GameController>();
            var serialized = new SerializedObject(controller);

            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath), serialized.FindProperty("config").objectReferenceValue);
            SerializedProperty levels = serialized.FindProperty("levelFiles");
            LevelDef[] all = LevelBuilder.All();
            Assert.AreEqual(all.Length, levels.arraySize);
            for (int i = 0; i < all.Length; i++)
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<TextAsset>(LevelBuilder.PathOf(all[i])), levels.GetArrayElementAtIndex(i).objectReferenceValue, all[i].id);
            Assert.AreEqual(Camera.main, serialized.FindProperty("boardCamera").objectReferenceValue);
        }

        [Test]
        public void GameScene_HasAnOrthographicCameraInTheNightColour()
        {
            Camera camera = Camera.main;

            Assert.IsNotNull(camera, "no camera tagged MainCamera");
            Assert.IsTrue(camera.orthographic);
            Assert.AreEqual(new ViewConfig().background, camera.backgroundColor);
        }

        [Test]
        public void GameScene_HasAnOverlayCanvasAndAnInputSystemEventSystem()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            var events = Object.FindAnyObjectByType<EventSystem>();
            Assert.IsNotNull(events, "no EventSystem");
            Assert.IsNotNull(events.GetComponent<InputSystemUIInputModule>(), "UI input needs the Input System module");
            Assert.IsNull(events.GetComponent<StandaloneInputModule>(), "the old input module breaks with the Input System only");
        }

        [Test]
        public void GameScene_HudSitsInsideTheSafeArea_AndThePanelStartsHidden()
        {
            var hud = AssertWired<Hud>();
            var fitter = Object.FindAnyObjectByType<SafeAreaFitter>();

            Assert.IsNotNull(fitter, "no SafeAreaFitter");
            Assert.IsTrue(hud.CaughtPanel.transform.IsChildOf(fitter.transform), "caught panel is outside the safe area");
            Assert.IsFalse(hud.CaughtPanel.activeSelf);
        }

        [Test]
        public void GameScene_LivesSitInTheTopBarInsideTheSafeArea()
        {
            var hud = AssertWired<Hud>();
            var fitter = Object.FindAnyObjectByType<SafeAreaFitter>();
            RectTransform row = hud.HeartRow;

            Assert.IsNotNull(row, "no heart row");
            Assert.IsTrue(row.IsChildOf(fitter.transform), "the hearts are outside the safe area");
            Assert.AreEqual(1f - new ViewConfig().topBarFraction, row.anchorMin.y, 1e-4f, "the hearts leave the top bar");
            Assert.AreEqual(1f, row.anchorMax.y, 1e-4f);
            Assert.AreEqual(1f, row.anchorMax.x, 1e-4f, "the hearts sit at the right end");
            Assert.Less(row.offsetMax.x, 0f, "the hearts need the same inset as the level label");
        }

        [Test]
        public void GameScene_TheShopCoversTheWholeInterface_AndStartsClosed()
        {
            var shop = AssertWired<ShopScreen>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var rect = (RectTransform)shop.transform;

            Assert.AreEqual(canvas.transform, rect.parent, "outside the safe area, so its header reaches the cutout");
            Assert.AreEqual(canvas.transform.childCount - 1, rect.GetSiblingIndex(), "anything after it would draw over the shop");
            Assert.IsFalse(shop.gameObject.activeSelf);
            Assert.AreEqual(Vector2.zero, rect.anchorMin);
            Assert.AreEqual(Vector2.one, rect.anchorMax);
            Assert.AreEqual(Vector2.zero, rect.sizeDelta);
        }

        [Test]
        public void GameScene_TheKitScreenStartsClosed_AndTheItemButtonsSitUnderThePanels()
        {
            var kitScreen = AssertWired<KitScreen>();
            var kitHud = AssertWired<KitHud>();
            var hud = AssertWired<Hud>();

            Assert.IsFalse(kitScreen.gameObject.activeSelf);
            Assert.Less(kitHud.transform.GetSiblingIndex(), hud.CaughtPanel.transform.parent.GetSiblingIndex());
            Assert.Greater(kitScreen.transform.GetSiblingIndex(), hud.CaughtPanel.transform.parent.GetSiblingIndex());
        }

        [Test]
        public void GameScene_TheEndScreen_StartsClosed_UnderTheKitAndTheShop()
        {
            var escaped = AssertWired<EscapedScreen>();
            var kitScreen = AssertWired<KitScreen>();
            var shop = AssertWired<ShopScreen>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var controller = AssertWired<GameController>();

            Assert.IsFalse(escaped.gameObject.activeSelf);
            Assert.AreEqual(canvas.transform, escaped.transform.parent, "outside the safe area, so its header reaches the cutout");
            Assert.Less(escaped.transform.GetSiblingIndex(), kitScreen.transform.GetSiblingIndex());
            Assert.Less(kitScreen.transform.GetSiblingIndex(), shop.transform.GetSiblingIndex());
            Assert.Greater(escaped.transform.GetSiblingIndex(), AssertWired<Hud>().CaughtPanel.transform.parent.GetSiblingIndex());
            Assert.AreSame(escaped, controller.Escaped);
        }

        [Test]
        public void GameScene_TheHomeJobsAndLaundryScreens_StartClosed_InTheirPlaceOnTheCanvas()
        {
            var home = AssertWired<HomeScreen>();
            var jobs = AssertWired<JobsScreen>();
            var laundry = AssertWired<LaundryScreen>();
            var escaped = AssertWired<EscapedScreen>();
            var kitScreen = AssertWired<KitScreen>();
            var canvas = Object.FindAnyObjectByType<Canvas>();

            foreach (MonoBehaviour screen in new MonoBehaviour[] { home, jobs, laundry })
            {
                Assert.IsFalse(screen.gameObject.activeSelf, screen.name);
                Assert.AreEqual(canvas.transform, screen.transform.parent, screen.name + " sits outside the safe area, so its header reaches the cutout");
            }
            Assert.Greater(home.transform.GetSiblingIndex(), AssertWired<Hud>().CaughtPanel.transform.parent.GetSiblingIndex(), "over the level's buttons, which it replaces");
            Assert.Less(home.transform.GetSiblingIndex(), canvas.transform.Find("Stick").GetSiblingIndex(), "the stick and its drawing sit over the prison");
            Assert.Less(escaped.transform.GetSiblingIndex(), jobs.transform.GetSiblingIndex());
            Assert.Less(jobs.transform.GetSiblingIndex(), laundry.transform.GetSiblingIndex());
            Assert.Less(laundry.transform.GetSiblingIndex(), kitScreen.transform.GetSiblingIndex());
        }

        [Test]
        public void GameScene_EveryReadyJob_HasOneScreen_WiredClosed_BetweenTheListAndTheGift()
        {
            var home = AssertWired<HomeController>();
            int list = AssertWired<JobsScreen>().transform.GetSiblingIndex();
            int gift = AssertWired<GiftScreen>().transform.GetSiblingIndex();
            JobScreen[] screens = Object.FindObjectsByType<JobScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(JobCatalogue.Ready, System.Array.ConvertAll(screens, s => s.Job));
            foreach (JobScreen screen in screens)
            {
                Assert.AreSame(screen, home.JobScreenOf(screen.Job));
                Assert.IsFalse(screen.gameObject.activeSelf, screen.Job);
                Assert.That(screen.transform.GetSiblingIndex(), Is.InRange(list + 1, gift - 1), screen.Job);
                var serialized = new SerializedObject(screen);
                for (SerializedProperty p = serialized.GetIterator(); p.NextVisible(true);)
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.name != "m_Script") Assert.IsNotNull(p.objectReferenceValue, screen.Job + "." + p.name);
            }
        }

        [Test]
        public void GameScene_TheGiftScreen_IsWiredToTheHome_StartsClosed_BetweenTheLaundryAndTheKitScreen()
        {
            var gift = AssertWired<GiftScreen>();
            var home = AssertWired<HomeController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();

            Assert.AreSame(gift, home.Gift);
            Assert.IsFalse(gift.gameObject.activeSelf);
            Assert.AreEqual(canvas.transform, gift.transform.parent, "outside the safe area, so its header reaches the cutout");
            Assert.AreEqual(AssertWired<LaundryScreen>().transform.GetSiblingIndex() + 1, gift.transform.GetSiblingIndex());
            Assert.Less(gift.transform.GetSiblingIndex(), AssertWired<KitScreen>().transform.GetSiblingIndex());
        }

        [Test]
        public void GameScene_TheHelpLoanAndOutcomeScreens_AreWiredToTheHome_StartClosed_AfterTheGift()
        {
            var home = AssertWired<HomeController>();
            var gift = AssertWired<GiftScreen>();
            var help = AssertWired<HelpScreen>();
            var loan = AssertWired<LoanScreen>();
            var outcome = AssertWired<OutcomeScreen>();
            var canvas = Object.FindAnyObjectByType<Canvas>();

            Assert.AreSame(help, home.Help);
            Assert.AreSame(loan, home.Loan);
            Assert.AreSame(outcome, home.Outcome);
            foreach (MonoBehaviour screen in new MonoBehaviour[] { help, loan, outcome })
            {
                Assert.IsFalse(screen.gameObject.activeSelf, screen.name);
                Assert.AreEqual(canvas.transform, screen.transform.parent, screen.name + " sits outside the safe area, so its header reaches the cutout");
            }
            Assert.AreEqual(gift.transform.GetSiblingIndex() + 1, help.transform.GetSiblingIndex());
            Assert.AreEqual(help.transform.GetSiblingIndex() + 1, loan.transform.GetSiblingIndex());
            Assert.AreEqual(loan.transform.GetSiblingIndex() + 1, outcome.transform.GetSiblingIndex());
            Assert.Less(outcome.transform.GetSiblingIndex(), AssertWired<KitScreen>().transform.GetSiblingIndex());
        }

        [Test]
        public void GameScene_ThePrisonSleepsUntilTheGameOpensIt()
        {
            var home = AssertWired<HomeController>();

            Assert.IsFalse(home.IsOpen);
            Assert.IsFalse(home.View.gameObject.activeSelf);
            Assert.AreEqual(home, AssertWired<GameController>().Home);
            Assert.AreEqual(0, home.View.transform.childCount, "nothing is drawn before the first visit");
        }

        [Test]
        public void GameScene_TheEconomyIsTheShippedFile()
        {
            var serialized = new SerializedObject(AssertWired<GameController>());
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath), serialized.FindProperty("economyJson").objectReferenceValue);
        }

        [Test]
        public void GameScene_TheCaughtPanelHasAKitButton_ApartFromTheOthers()
        {
            var hud = AssertWired<Hud>();
            AssertShopButton(hud.CaughtPanel, hud.CaughtButton, hud.CaughtKitButton);
            AssertShopButton(hud.CaughtPanel, hud.CaughtShopButton, hud.CaughtKitButton);
        }

        [Test]
        public void GameScene_TheCaughtPanelHasABackButton_ApartFromTheOthers()
        {
            var hud = AssertWired<Hud>();
            Button back = hud.CaughtBackButton;
            AssertShopButton(hud.CaughtPanel, hud.CaughtButton, back);
            AssertShopButton(hud.CaughtPanel, hud.CaughtKitButton, back);
            AssertShopButton(hud.CaughtPanel, hud.CaughtShopButton, back);
        }

        [Test]
        public void GameScene_TheBackLabel_FitsItsButton()
        {
            var hud = AssertWired<Hud>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            hud.Bind(1, 3, AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view);
            Text label = hud.CaughtBackButton.GetComponentInChildren<Text>();

            Assert.AreEqual("Back to the prison", label.text);
            Assert.IsTrue(label.resizeTextForBestFit, "a longer word shrinks instead of overflowing");
            var drawn = new TextGenerator();
            drawn.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size));
            Assert.AreEqual(label.text.Length, drawn.characterCountVisible);
        }

        [Test]
        public void GameScene_TheLevelsTopBarAndSafeArea_CanBeHiddenForTheHome()
        {
            var hud = AssertWired<Hud>();
            var canvas = Object.FindAnyObjectByType<Canvas>();

            hud.SetShown(false);
            Assert.IsFalse(canvas.transform.Find("TopBar").gameObject.activeSelf);
            Assert.IsFalse(canvas.transform.Find("SafeArea").gameObject.activeSelf);

            hud.SetShown(true);
            Assert.IsTrue(canvas.transform.Find("TopBar").gameObject.activeSelf);
            Assert.IsTrue(canvas.transform.Find("SafeArea").gameObject.activeSelf);
        }

        [Test]
        public void GameScene_TheCaughtPanelHasAShopButton_ApartFromTheMainOne()
        {
            var hud = AssertWired<Hud>();
            AssertShopButton(hud.CaughtPanel, hud.CaughtButton, hud.CaughtShopButton);
        }

        static void AssertShopButton(GameObject panel, Button main, Button shop)
        {
            Assert.IsNotNull(shop, panel.name + " has no shop button");
            Assert.AreEqual(panel.transform, shop.transform.parent);
            Rect inside = ((RectTransform)panel.transform).rect;
            Rect mainBox = InParent(main);
            Rect shopBox = InParent(shop);
            Assert.IsFalse(mainBox.Overlaps(shopBox), panel.name + ": the two buttons overlap");
            foreach (Rect box in new[] { mainBox, shopBox })
                Assert.IsTrue(box.xMin >= inside.xMin && box.xMax <= inside.xMax && box.yMin >= inside.yMin && box.yMax <= inside.yMax, panel.name);
            Assert.AreEqual(shopBox.width, mainBox.width, 1e-3f);
        }

        static Rect InParent(Button button)
        {
            var rect = (RectTransform)button.transform;
            return new Rect((Vector2)rect.localPosition + rect.rect.min, rect.rect.size);
        }

        [Test]
        public void GameScene_StickDrawingNeverBlocksTouches()
        {
            var stick = AssertWired<StickView>();
            foreach (Graphic graphic in stick.GetComponentsInChildren<Graphic>(true))
                Assert.IsFalse(graphic.raycastTarget, graphic.name + " would swallow a touch meant for the stick");
        }

        [Test]
        public void GameScene_ConeMaterialUsesTheMeshShader()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.ConeMaterialPath);

            Assert.IsNotNull(material);
            Assert.AreEqual("Universal Render Pipeline/2D/Mesh2D-Unlit-Default", material.shader.name);
        }

        [Test]
        public void BuildScenes_StillOnlyGame()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(ReleaseSettings.ScenePaths, scenes);
        }

        static T AssertWired<T>() where T : Object
        {
            var found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, "Game scene has no " + typeof(T).Name + ".");
            var serialized = new SerializedObject(found);
            for (SerializedProperty p = serialized.GetIterator(); p.NextVisible(true);)
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name == "m_Script") continue;
                Assert.IsNotNull(p.objectReferenceValue, typeof(T).Name + "." + p.name + " is not wired.");
            }
            return found;
        }
    }
}
