using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor; // UnityEngine.UIElements a aussi un « Cursor »

namespace Imagine.UI
{
    /// <summary>
    /// Un écran de l'interface UI Toolkit (menu principal, pause, options...).
    /// Une classe dérivée construit son contenu dans Build() ; ImagineUI l'empile et le dépile.
    /// </summary>
    public abstract class UIScreen
    {
        public VisualElement Root { get; } = new VisualElement();
        protected ImagineUI UI { get; private set; }
        public bool Built { get; private set; }

        /// <summary>L'élément qui reçoit le focus à l'ouverture (clavier, manette).</summary>
        protected VisualElement FirstFocus;

        internal void Attach(ImagineUI ui)
        {
            UI = ui;
            if (Built) return;
            ImagineTheme.Fill(Root);
            Root.pickingMode = PickingMode.Position; // un écran ouvert arrête les clics (ils n'atteignent pas le jeu)
            Build();
            Built = true;
        }

        protected abstract void Build();

        public virtual void OnShow()
        {
            FirstFocus?.schedule.Execute(() => FirstFocus.Focus());
        }

        public virtual void OnHide() { }

        /// <summary>Échap : true = on peut fermer cet écran (le menu principal, lui, refuse).</summary>
        public virtual bool CanGoBack => true;

        /// <summary>Échap sur un écran qui ne se ferme pas (CanGoBack = false) : il peut s'en servir (étape précédente...).</summary>
        public virtual void OnEscape() { }

        /// <summary>Met le jeu en pause (menus) ; false = le monde continue (inventaire, artisanat : c'est un jeu de survie).</summary>
        public virtual bool PausesGame => true;

        /// <summary>Les touches qui ferment aussi cet écran (Tab ou I pour l'inventaire, C pour l'artisanat).</summary>
        public virtual KeyCode[] CloseKeys => null;
    }

    /// <summary>
    /// LE GESTIONNAIRE D'ÉCRANS de l'interface « Or et cuir » (UI Toolkit).
    ///
    ///   - Crée son UIDocument et ses PanelSettings au lancement : aucun asset à préparer.
    ///     Mise à l'échelle sur une référence de 1920 × 1080.
    ///   - Une PILE d'écrans : menu principal → options ; pause → options...
    ///     Tant qu'un écran est ouvert : la souris est libre, le HUD (GameHUD) se cache, le joueur ne bouge pas.
    ///     Le jeu est en pause seulement si un écran le demande (menus) ; l'inventaire et l'artisanat, eux, laissent le monde tourner.
    ///   - Échap : ferme l'écran du dessus ; en jeu (aucun panneau ouvert), ouvre la pause.
    ///
    /// Les anciens panneaux (inventaire, marchands...) restent en IMGUI pour l'instant (voir docs/09_INTERFACE.md).
    /// </summary>
    public class ImagineUI : MonoBehaviour
    {
        public static ImagineUI Instance { get; private set; }

        /// <summary>Un écran est ouvert : GameHUD, les touches du joueur et la sauvegarde ne réagissent pas.</summary>
        public static bool BlocksGame => Instance != null && Instance.stack.Count > 0;

        /// <summary>Un écran ouvert met le jeu en pause (menu principal, pause, options).</summary>
        public static bool Paused => Instance != null && Instance.stack.Exists(s => s.PausesGame);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [Tooltip("Afficher le menu principal au lancement.")]
        public bool showMainMenu = true;

        private UIDocument document;
        private VisualElement root;
        private readonly List<UIScreen> stack = new List<UIScreen>();
        private bool hudPanelWasOpen;
        private int openedFrame = -1; // la touche qui ouvre un écran ne doit pas le refermer dans la même image
        private HudView hud;
        private DeathOverlay death;
        private MockupOverlay mockup;

        public VisualElement RootElement => root;
        public UIScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        // ================================================================== Création

        /// <summary>Crée l'interface (appelé par TestSceneBuilder).</summary>
        public static ImagineUI Create(bool showMainMenu)
        {
            EnsureEventSystem();
            var go = new GameObject("Interface (UI Toolkit)");
            go.SetActive(false); // le UIDocument doit avoir ses PanelSettings AVANT de s'activer
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = CreatePanelSettings();
            var ui = go.AddComponent<ImagineUI>();
            ui.document = doc;
            ui.showMainMenu = showMainMenu;
            go.SetActive(true);
            return ui;
        }

        /// <summary>
        /// La souris, le clavier et la manette passent par un EventSystem. Sans lui, Unity 6 compte sur les
        /// « actions du projet » de l'Input System, que le projet n'a pas : l'interface ne recevait alors aucun clic ni aucune touche.
        /// </summary>
        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(); // actions par défaut : souris, clavier, manette
#else
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
        }

        private static PanelSettings CreatePanelSettings()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Imagine - PanelSettings";
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 10;
            // Un thème vide : toutes nos briques sont stylées par le code (ImagineTheme).
            settings.themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            return settings;
        }

        private void Awake()
        {
            Instance = this;
            if (document == null) document = GetComponent<UIDocument>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            EnsureRoot();
            if (showMainMenu && stack.Count == 0) ShowMainMenu();
        }

        /// <summary>La racine de l'interface (prête dès la création : un écran peut être ouvert avant Start).</summary>
        private void EnsureRoot()
        {
            if (root != null) return;
            if (document == null) document = GetComponent<UIDocument>();
            root = document.rootVisualElement;
            ImagineTheme.Fill(root);
            root.pickingMode = PickingMode.Ignore; // sans écran ouvert, les clics vont au jeu
            ImagineTheme.SetFont(root, ImagineTheme.TextFont);
            root.style.color = ImagineTheme.Encre;
            root.style.fontSize = 18f;
            // Le minimum du thème Unity (les ScrollView coupent et défilent) : Resources/UI/ImagineBase.uss.
            var baseSheet = Resources.Load<StyleSheet>("UI/ImagineBase");
            if (baseSheet != null) root.styleSheets.Add(baseSheet);
            hud = new HudView();
            root.Insert(0, hud); // sous les écrans
            death = new DeathOverlay();
            root.Insert(1, death);
            // F12 : la maquette en transparence par-dessus tout (éditeur et builds de développement).
            if (MockupOverlay.Available) { mockup = new MockupOverlay(); root.Add(mockup); }
        }

        // ================================================================== La pile d'écrans

        public void Push(UIScreen screen)
        {
            if (screen == null) return;
            EnsureRoot();
            if (stack.Count == 0) EnterMenuMode();
            if (Top != null)
            {
                Top.OnHide();
                Top.Root.style.display = DisplayStyle.None;
            }
            screen.Attach(this);
            if (screen.Root.parent != root) root.Add(screen.Root);
            screen.Root.style.display = DisplayStyle.Flex;
            stack.Add(screen);
            openedFrame = Time.frameCount;
            ApplyPause();
            screen.OnShow();
        }

        /// <summary>Ferme l'écran du dessus (retour à l'écran précédent, ou au jeu).</summary>
        public void Pop()
        {
            if (stack.Count == 0) return;
            UIScreen top = Top;
            stack.RemoveAt(stack.Count - 1);
            top.OnHide();
            top.Root.RemoveFromHierarchy();
            if (Top != null)
            {
                Top.Root.style.display = DisplayStyle.Flex;
                ApplyPause();
                Top.OnShow();
            }
            else ExitMenuMode();
        }

        /// <summary>Ferme tous les écrans et rend la main au jeu.</summary>
        public void CloseAll()
        {
            while (stack.Count > 0)
            {
                UIScreen top = Top;
                stack.RemoveAt(stack.Count - 1);
                top.OnHide();
                top.Root.RemoveFromHierarchy();
            }
            ExitMenuMode();
        }

        /// <summary>Retour au menu principal (depuis la pause, après la personnalisation...).</summary>
        public void ShowMainMenu()
        {
            while (stack.Count > 0)
            {
                UIScreen top = Top;
                stack.RemoveAt(stack.Count - 1);
                top.OnHide();
                top.Root.RemoveFromHierarchy();
            }
            Push(new MainMenuScreen());
        }

        public void OpenPause() => Push(new PauseScreen());

        /// <summary>L'inventaire (Tab, I) et l'artisanat (C, établi, forge, feu de camp). Un seul à la fois.</summary>
        public void OpenInventory() => OpenGameScreen(new InventoryScreen());
        public void OpenCrafting() => OpenGameScreen(new CraftingScreen());
        public void OpenMarket(Merchant merchant) => OpenGameScreen(new MarketScreen(merchant));
        public void OpenBuild() => OpenGameScreen(new BuildScreen());
        public void OpenWorldMap() => OpenGameScreen(new WorldMapScreen());

        /// <summary>Les métiers du village (forge, auberge, herboristerie, camp, Livre de l'Ancien) et le coffre.</summary>
        public void OpenSmithy(Smithy s, int tab) => OpenGameScreen(new SmithyScreen(s, tab));
        public void OpenInn(Inn i) => OpenGameScreen(new InnScreen(i));
        public void OpenApothecary(Apothecary a, int tab) => OpenGameScreen(new ApothecaryScreen(a, tab));
        public void OpenHuntingCamp(HuntingCamp c, int tab) => OpenGameScreen(new HuntingCampScreen(c, tab));
        public void OpenElder(ElderLectern l) => OpenGameScreen(new ElderScreen(l));
        public void OpenChest(StorageChest c) => OpenGameScreen(new ChestScreen(c));

        private void OpenGameScreen(UIScreen screen)
        {
            if (stack.Count > 0 && Top.GetType() == screen.GetType()) return;
            if (stack.Count > 0 && !Top.PausesGame) Pop(); // l'inventaire ouvert laisse la place à l'artisanat, et l'inverse
            if (Paused) return;                            // pas d'inventaire par-dessus un menu
            Push(screen);
        }

        // ================================================================== Pause, souris, HUD

        private void EnterMenuMode()
        {
            // Un panneau du HUD ouvert se referme d'abord (il re-verrouillerait la souris après nous).
            if (GameHUD.Instance != null && GameHUD.Instance.Current != GameHUD.Panel.None)
                GameHUD.Instance.Open(GameHUD.Panel.None);
            UIState.MenuOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Pause si au moins un écran ouvert la demande.</summary>
        private void ApplyPause() => Time.timeScale = Paused ? 0f : 1f;

        private void ExitMenuMode()
        {
            Time.timeScale = 1f;
            UIState.MenuOpen = false;
            if (GameHUD.Instance != null) GameHUD.Instance.Open(GameHUD.Panel.None); // re-verrouille la souris
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // ================================================================== Échap

        private void Update()
        {
            mockup?.Tick();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (stack.Count > 0)
                {
                    if (Top.CanGoBack) Pop();
                    else Top.OnEscape();
                }
                // En jeu : la pause, si rien d'autre n'utilise Échap (un panneau du HUD vient de se fermer, la création...).
                else if (!CharacterCreator.IsOpen && !hudPanelWasOpen && !PlayerIsDead()) OpenPause();
            }

            // En jeu, rien d'ouvert : M ouvre la carte du monde ; 1 à 8, la barre d'objets.
            else if (stack.Count == 0 && !CharacterCreator.IsOpen && !hudPanelWasOpen && !UIState.MenuOpen && !PlayerIsDead())
            {
                if (Input.GetKeyDown(KeyCode.M)) OpenWorldMap();
                else hud?.HandleHotbarKeys();
            }

            // Les touches qui ferment l'écran du dessus (Tab ou I : inventaire ; C : artisanat), et qui passent de l'un à l'autre.
            else if (stack.Count > 0 && !Top.PausesGame && Time.frameCount != openedFrame)
            {
                KeyCode[] keys = Top.CloseKeys;
                bool closed = false;
                if (keys != null)
                    foreach (var key in keys)
                        if (Input.GetKeyDown(key)) { Pop(); closed = true; break; }
                if (!closed && Top is InventoryScreen && Input.GetKeyDown(KeyCode.C)) OpenCrafting();
                else if (!closed && Top is CraftingScreen && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))) OpenInventory();
            }

            // La pause garde la main même si un autre script relâche la souris.
            if (stack.Count > 0 && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void LateUpdate()
        {
            // Les écrans s'ajoutent à la racine après la maquette : elle repasse devant.
            if (mockup != null && mockup.resolvedStyle.display == DisplayStyle.Flex && mockup.parent != null
                && mockup.parent.IndexOf(mockup) != mockup.parent.childCount - 1) mockup.BringToFront();
            hud?.Tick(stack.Count == 0 && (GameHUD.Instance == null || GameHUD.Instance.Current == GameHUD.Panel.None));
            death?.Tick(!CharacterCreator.IsOpen && PlayerIsDead());
            // Retenu pour l'image suivante : Échap qui ferme l'inventaire ne doit pas ouvrir la pause.
            hudPanelWasOpen = GameHUD.Instance != null && GameHUD.Instance.Current != GameHUD.Panel.None;
        }

        private static bool PlayerIsDead()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var health = player != null ? player.GetComponent<Health>() : null;
            return health != null && health.IsDead;
        }
    }
}
