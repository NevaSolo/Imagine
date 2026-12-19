using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Interface du prototype, dessinée avec IMGUI (OnGUI) : AUCUN Canvas ni prefab à préparer.
    /// C'est parfait pour tester les systèmes. Plus tard, remplace-la par une vraie interface
    /// (UI Toolkit ou Canvas uGUI) : les systèmes (Inventory, CraftingSystem...) ne changent pas,
    /// seul l'affichage change.
    ///
    /// Touches : [Tab]/[I] inventaire — [C] fabrication — [Échap] fermer — [H] aide
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public enum Panel { None, Inventory, Crafting, Shop, Chest, Smithy, Inn, Apothecary, HuntingCamp, Elder }

        public static GameHUD Instance { get; private set; }
        public Panel Current { get; private set; } = Panel.None;

        [Tooltip("L'interface est mise à l'échelle par rapport à cette hauteur d'écran.")]
        public float referenceHeight = 720f;
        [Tooltip("Objet utilisé comme monnaie (pour afficher l'or du joueur).")]
        public ItemData currency;

        private GameObject player;
        private Health health;
        private Inventory inventory;
        private PlayerEquipment equipment;
        private PlayerInteractor interactor;
        private CraftingSystem crafting;
        private BuildingSystem building;
        private Merchant merchant;
        private Smithy smithy;
        private Inn inn;
        private Apothecary apothecary;
        private HuntingCamp huntingCamp;
        private ElderLectern elderLectern;
        private PlayerBuffs buffs;
        private StorageChest chest;
        private SurvivalStats survival;
        private PlayerIdentity identity;
        private PlayerRace playerRace;

        private bool showHelp = true;
        private Vector2 craftScroll, shopScroll, smithyScroll;
        private int smithyTab;
        private static readonly string[] SmithyTabs = { "Réparer", "Commander", "Fondre", "Vendre des matières", "Mes commandes" };
        private Vector2 innScroll, herbScroll;
        private int herbTab;
        private static readonly string[] HerbTabs = { "Remèdes", "Soins", "Commander", "Vendre des plantes", "Herbier" };
        private int huntTab;
        private Vector2 huntScroll;
        private static readonly string[] HuntTabs = { "Acheter", "Vendre", "Tanner / Fumer", "Primes", "Pistes" };
        private int elderTab;
        private Vector2 elderScroll;
        private static readonly string[] ElderTabs = { "Chroniques", "Légendes", "Bestiaire", "Réputation", "Clans", "Duels" };
        private string clanName = "", clanMotto = "";
        private int clanColor;
        private int innTab;
        private static readonly string[] InnTabs = { "Manger", "Chambre", "Provisions", "Vendre", "Rumeurs" };
        private string sleepText;
        private float sleepStart = -100f;
        private const float SleepFade = 3.5f;
        private float scale = 1f, viewWidth, viewHeight;
        private GUIStyle slotStyle, titleStyle, richStyle, centerStyle, promptStyle, bubbleStyle, bubbleTextStyle, promptTextStyle;

        // Les actions de l'interface sont exécutées dans Update et non pendant OnGUI,
        // pour ne pas modifier les listes pendant qu'Unity les dessine.
        private readonly List<Action> pendingActions = new List<Action>();

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UIState.MenuOpen = false;
        }

        private void Start()
        {
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) Bind(playerObject);
            ApplyCursor();
        }

        public void Bind(GameObject playerObject)
        {
            player = playerObject;
            health = player.GetComponent<Health>();
            inventory = player.GetComponent<Inventory>();
            equipment = player.GetComponent<PlayerEquipment>();
            interactor = player.GetComponent<PlayerInteractor>();
            crafting = player.GetComponent<CraftingSystem>();
            building = player.GetComponent<BuildingSystem>();
            survival = player.GetComponent<SurvivalStats>();
            identity = player.GetComponent<PlayerIdentity>();
            playerRace = player.GetComponent<PlayerRace>();
            buffs = player.GetComponent<PlayerBuffs>();
        }

        // ------------------------------------------------------------------ Ouverture des menus

        public void Open(Panel panel)
        {
            // L'inventaire et l'artisanat ont leurs nouveaux écrans « Or et cuir » (UI Toolkit, voir docs/09_INTERFACE.md).
            if ((panel == Panel.Inventory || panel == Panel.Crafting) && UI.ImagineUI.Instance != null)
            {
                if (Current != Panel.None) Open(Panel.None);
                if (panel == Panel.Inventory) UI.ImagineUI.Instance.OpenInventory();
                else UI.ImagineUI.Instance.OpenCrafting();
                return;
            }

            // On quitte l'écran du coffre : il se referme (animation du couvercle plus tard).
            if (Current == Panel.Chest && panel != Panel.Chest && chest != null) chest.NotifyClosed();

            Current = panel;
            UIState.MenuOpen = panel != Panel.None;
            ApplyCursor();
        }

        public void OpenShop(Merchant m)
        {
            // Le marché a son écran « bronze » (UI Toolkit, voir MarketScreen).
            if (UI.ImagineUI.Instance != null && m != null) { UI.ImagineUI.Instance.OpenMarket(m); return; }
            merchant = m;
            Open(Panel.Shop);
        }

        public void OpenSmithy(Smithy s)
        {
            smithy = s;
            // Une commande est prête ? On ouvre directement l'onglet « Mes commandes ».
            if (s != null && inventory != null && s.ReadyCountFor(inventory) > 0) smithyTab = 4;
            // Les métiers ont leurs écrans « bronze » (UI Toolkit, voir VillageScreens).
            if (UI.ImagineUI.Instance != null && s != null) { UI.ImagineUI.Instance.OpenSmithy(s, smithyTab); return; }
            Open(Panel.Smithy);
        }

        public void OpenInn(Inn i)
        {
            inn = i;
            if (UI.ImagineUI.Instance != null && i != null) { UI.ImagineUI.Instance.OpenInn(i); return; }
            Open(Panel.Inn);
        }

        public void OpenApothecary(Apothecary a)
        {
            apothecary = a;
            // Une préparation est prête ? On ouvre l'onglet « Commander » (où on la récupère).
            if (a != null && inventory != null && a.ReadyCountFor(inventory) > 0) herbTab = 2;
            if (UI.ImagineUI.Instance != null && a != null) { UI.ImagineUI.Instance.OpenApothecary(a, herbTab); return; }
            Open(Panel.Apothecary);
        }

        public void OpenHuntingCamp(HuntingCamp c)
        {
            huntingCamp = c;
            // Une prime remplie ou un travail prêt ? On ouvre directement le bon onglet.
            if (c != null && inventory != null && c.DoneCountFor(inventory) > 0) huntTab = 3;
            else if (c != null && inventory != null && c.ReadyCountFor(inventory) > 0) huntTab = 2;
            if (UI.ImagineUI.Instance != null && c != null) { UI.ImagineUI.Instance.OpenHuntingCamp(c, huntTab); return; }
            Open(Panel.HuntingCamp);
        }

        public void OpenElder(ElderLectern lectern)
        {
            elderLectern = lectern;
            if (UI.ImagineUI.Instance != null && lectern != null) { UI.ImagineUI.Instance.OpenElder(lectern); return; }
            Open(Panel.Elder);
        }

        /// <summary>Un fondu au noir quand le joueur dort à l'auberge.</summary>
        public void ShowSleepOverlay(string text)
        {
            sleepText = text;
            sleepStart = Time.time;
        }

        public void OpenChest(StorageChest c)
        {
            if (UI.ImagineUI.Instance != null && c != null) { UI.ImagineUI.Instance.OpenChest(c); return; }
            if (Current == Panel.Chest && chest != null && chest != c) chest.NotifyClosed();
            chest = c;
            Open(Panel.Chest);
            if (chest != null) chest.NotifyOpened();
        }

        private void Toggle(Panel panel) => Open(Current == panel ? Panel.None : panel);

        private void ApplyCursor()
        {
            Cursor.lockState = UIState.MenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = UIState.MenuOpen;
        }

        private void Update()
        {
            foreach (var action in pendingActions) action();
            pendingActions.Clear();

            if (CharacterCreator.IsOpen) return; // l'écran de création a la main
            if (UI.ImagineUI.BlocksGame) return;  // un menu (principal, pause, options) a la main

            // On écrit dans un champ de texte (nom de clan...) : les touches ne servent pas de raccourcis.
            bool typing = Current == Panel.Elder && GUIUtility.keyboardControl != 0;
            if (!typing)
            {
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I)) Toggle(Panel.Inventory);
                if (Input.GetKeyDown(KeyCode.C)) Toggle(Panel.Crafting);
                if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;
                if (Input.GetKeyDown(KeyCode.F3)) NPCAgent.DebugThoughts = !NPCAgent.DebugThoughts; // ce que pensent les PNJ
            }
            if (Input.GetKeyDown(KeyCode.Escape) && Current != Panel.None) Open(Panel.None);

            // On ferme la boutique si on s'éloigne du marchand.
            if (Current == Panel.Shop && (merchant == null || player == null ||
                Vector3.Distance(player.transform.position, merchant.transform.position) > 6f))
                Open(Panel.None);
            // ...ou si le marchand quitte son étal (pause, danger, voyage, fermeture).
            if (Current == Panel.Shop && merchant != null && !merchant.IsOpen)
            {
                MessageLog.Add($"Marché fermé : {merchant.ClosedReason}.", MessageLog.Warning);
                Open(Panel.None);
            }
            // Pareil pour la forge.
            if (Current == Panel.Smithy && (smithy == null || player == null ||
                Vector3.Distance(player.transform.position, smithy.transform.position) > 6f))
                Open(Panel.None);
            if (Current == Panel.Smithy && smithy != null && !smithy.IsOpen)
            {
                MessageLog.Add($"{smithy.smithyName} fermée : {smithy.ClosedReason}.", MessageLog.Warning);
                Open(Panel.None);
            }
            // Et pour l'herboristerie.
            if (Current == Panel.Apothecary && (apothecary == null || player == null ||
                Vector3.Distance(player.transform.position, apothecary.transform.position) > 6f))
                Open(Panel.None);
            if (Current == Panel.Apothecary && apothecary != null && !apothecary.IsOpen)
            {
                MessageLog.Add($"{apothecary.apothecaryName} fermée : {apothecary.ClosedReason}.", MessageLog.Warning);
                Open(Panel.None);
            }
            // Et pour le camp des chasseurs.
            if (Current == Panel.HuntingCamp && (huntingCamp == null || player == null ||
                Vector3.Distance(player.transform.position, huntingCamp.transform.position) > 7f))
                Open(Panel.None);
            if (Current == Panel.HuntingCamp && huntingCamp != null && !huntingCamp.IsOpen)
            {
                MessageLog.Add($"{huntingCamp.campName} : {huntingCamp.ClosedReason}.", MessageLog.Warning);
                Open(Panel.None);
            }
            // Et pour l'auberge.
            if (Current == Panel.Inn && (inn == null || player == null ||
                Vector3.Distance(player.transform.position, inn.transform.position) > 6f))
                Open(Panel.None);
            if (Current == Panel.Inn && inn != null && !inn.IsOpen)
            {
                MessageLog.Add($"{inn.innName} : {inn.ClosedReason}.", MessageLog.Warning);
                Open(Panel.None);
            }
            // Le Livre du village : près du pupitre ou de l'Ancien.
            if (Current == Panel.Elder && (elderLectern == null || player == null ||
                (Vector3.Distance(player.transform.position, elderLectern.transform.position) > 7f &&
                 (elderLectern.elder == null || Vector3.Distance(player.transform.position, elderLectern.elder.transform.position) > 7f))))
                Open(Panel.None);
            if (Current == Panel.Chest && (chest == null || player == null ||
                Vector3.Distance(player.transform.position, chest.transform.position) > 5f))
                Open(Panel.None);

            // Re-verrouille la souris après un clic dans la fenêtre de jeu (Échap la libère dans l'éditeur).
            if (Current == Panel.None && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
                ApplyCursor();
        }

        // ------------------------------------------------------------------ Dessin

        private void OnGUI()
        {
            if (player == null || CharacterCreator.IsOpen || UI.ImagineUI.BlocksGame) return; // les menus cachent le HUD
            EnsureStyles();

            scale = Screen.height / referenceHeight;
            viewWidth = Screen.width / scale;
            viewHeight = referenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Mort : l'écran de mort (UI Toolkit) occupe tout ; ni aide, ni bulles, ni invite par-dessus.
            if (UI.ImagineUI.Instance != null && health != null && health.IsDead) return;

            DrawMonsterBars();
            DrawNpcs();
            bool toolkitHud = UI.ImagineUI.Instance != null; // le HUD « bronze » (HudView) remplace l'état, les messages et la barre de construction
            if (!toolkitHud)
            {
                DrawStatus();
                DrawMessages();
            }
            if (showHelp) DrawHelp();

            if (Current == Panel.None)
            {
                DrawCrosshair();
                DrawPrompt();
            }
            if (building != null && building.IsBuilding && !toolkitHud) DrawBuildBar();

            switch (Current)
            {
                case Panel.Inventory: DrawInventory(); break;
                case Panel.Crafting: DrawCrafting(); break;
                case Panel.Shop: DrawShop(); break;
                case Panel.Chest: DrawChest(); break;
                case Panel.Smithy: DrawSmithy(); break;
                case Panel.Inn: DrawInn(); break;
                case Panel.Apothecary: DrawApothecary(); break;
                case Panel.HuntingCamp: DrawHuntingCamp(); break;
                case Panel.Elder: DrawElder(); break;
            }

            DrawSleepOverlay();

            if (health != null && health.IsDead && !toolkitHud) DrawDeathScreen(); // sinon : DeathOverlay (UI Toolkit)
        }

        private void EnsureStyles()
        {
            if (slotStyle != null) return;
            slotStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, wordWrap = true, richText = true };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            richStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true };
            centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, richText = true };
            promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter, richText = true };
            bubbleStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true,
                padding = new RectOffset(8, 8, 5, 5),
            };
            // Les mêmes, sans la boîte grise d'IMGUI : le texte posé sur une image du skin.
            var ink = new Color(0.93f, 0.88f, 0.78f);
            bubbleTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true,
                padding = new RectOffset(8, 8, 5, 5),
            };
            bubbleTextStyle.normal.textColor = ink;
            promptTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, richText = true };
            promptTextStyle.normal.textColor = ink;
        }

        private static void Bar(Rect rect, float fill, Color color)
        {
            // Le skin : la jauge du HUD (reflet teinté, cadre à pointe dorée).
            if (UI.UISkin.TryGet("gauge_fill", out var shine) && UI.UISkin.Has("gauge"))
            {
                GUI.color = new Color(0.04f, 0.035f, 0.03f, 0.85f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = new Color(Mathf.Min(1f, color.r * 1.35f), Mathf.Min(1f, color.g * 1.35f), Mathf.Min(1f, color.b * 1.35f), 1f);
                GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(fill), rect.height - 2), shine.texture,
                                ScaleMode.StretchToFill);
                GUI.color = Color.white;
                UI.UISkin.DrawGUI(new Rect(rect.x - 1, rect.y - 1, rect.width + 9, rect.height + 2), "gauge", 0.3f);
                return;
            }
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x + 2, rect.y + 2, (rect.width - 4) * Mathf.Clamp01(fill), rect.height - 4),
                            Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private Rect Centered(float width, float height) =>
            new Rect((viewWidth - width) * 0.5f, (viewHeight - height) * 0.5f, width, height);

        private void DrawStatus()
        {
            GUI.Box(new Rect(10, 10, 280, buffs != null && buffs.Active.Count > 0 ? 194 : 174), "");
            float y = 14;

            // Pseudo et race
            string who = identity != null ? identity.playerName : "Aventurier";
            string raceName = playerRace != null && playerRace.Race != null ? playerRace.Race.FullName : "";
            GUI.Label(new Rect(20, y, 260, 20), $"<b>{who}</b>  <color=#bbbbbb>{raceName}</color>", richStyle);
            y += 22;
            if (DayNightCycle.Instance != null)
            {
                string icon = DayNightCycle.IsNight ? "<color=#9fb4ff>☾ Nuit</color>" : "<color=#ffd54a>☀ Jour</color>";
                GUI.Label(new Rect(20, y, 260, 20), $"{DayNightCycle.Instance.ClockText}   {icon}", richStyle);
                y += 22;
            }
            if (health != null) StatLine(ref y, "Vie", health.Current, health.Max, new Color(0.85f, 0.2f, 0.2f));
            if (survival != null)
            {
                StatLine(ref y, "Faim", survival.Hunger, survival.maxHunger, new Color(0.9f, 0.6f, 0.2f));
                StatLine(ref y, "Soif", survival.Thirst, survival.maxThirst, new Color(0.25f, 0.6f, 1f));
                StatLine(ref y, survival.IsExhausted ? "Épuisé" : "Endurance", survival.Stamina, survival.maxStamina,
                         survival.IsExhausted ? new Color(0.5f, 0.5f, 0.5f) : new Color(0.4f, 0.85f, 0.35f));
            }

            string hand = "mains nues";
            if (equipment != null && equipment.MainHand != null)
                hand = equipment.MainHand.displayName + DurabilityText(equipment.MainHandSlot);
            string armor = "aucune";
            if (equipment != null && equipment.Armor != null)
                armor = equipment.Armor.displayName + DurabilityText(equipment.ArmorSlot);
            int gold = currency != null && inventory != null ? inventory.Count(currency) : 0;
            GUI.Label(new Rect(20, y, 260, 20), $"En main : <b>{hand}</b>", richStyle);
            GUI.Label(new Rect(20, y + 18, 260, 20), $"Armure : <b>{armor}</b>   Or : <color=#ffd54a>{gold}</color>", richStyle);

            // Les bonus de l'auberge (Reposé, Bien nourri, plat du jour...).
            if (buffs != null && buffs.Active.Count > 0)
            {
                var parts = new List<string>();
                foreach (var b in buffs.Active)
                    parts.Add($"<color={(b.harmful ? "#ff6a6a" : "#9fe39f")}>{b.displayName} {Mathf.CeilToInt(b.HoursLeft)}h</color>");
                GUI.Label(new Rect(20, y + 38, 260, 20), string.Join(" · ", parts), richStyle);
            }
        }

        private void StatLine(ref float y, string label, float value, float max, Color color)
        {
            GUI.Label(new Rect(20, y - 2, 80, 18), label, richStyle);
            Bar(new Rect(100, y + 2, 180, 12), max > 0f ? value / max : 0f, color);
            y += 18;
        }

        private static string DurabilityText(InventorySlot slot)
        {
            if (slot == null || slot.IsEmpty || !slot.item.HasDurability) return "";
            float ratio = (float)slot.durability / slot.item.maxDurability;
            string color = ratio > 0.5f ? "#bbbbbb" : ratio > 0.15f ? "#ffbf4a" : "#ff6060";
            return $" <color={color}>({slot.durability}/{slot.item.maxDurability})</color>";
        }

        private void DrawMessages()
        {
            var entries = MessageLog.Entries;
            float y = viewHeight - 34;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                float age = Time.time - entries[i].time;
                if (age > 8f) continue;
                Color c = entries[i].color;
                c.a = Mathf.Clamp01(8f - age); // disparaît doucement
                GUI.color = c;
                GUI.Label(new Rect(14, y, 620, 22), entries[i].text, richStyle);
                y -= 20;
            }
            GUI.color = Color.white;
        }

        private void DrawHelp()
        {
            const string help =
                "<b>Commandes</b>  ([H] masquer)\n" +
                "ZQSD / WASD : bouger   Maj : courir   Espace : sauter\n" +
                "Souris : caméra   Molette : zoom\n" +
                "Clic gauche : frapper   Clic droit maintenu : garde\n" +
                "E : interagir / ramasser\n" +
                "Tab ou I : inventaire   C : fabrication\n" +
                "B : construire   M : carte   Échap : fermer\n" +
                "F5 : sauvegarder   F9 : charger\n" +
                "F3 : voir ce que pensent les PNJ";
            // Avec l'interface Toolkit, le coin haut-droit appartient à la minimap :
            // l'aide descend en bas à droite (au-dessus de la barre de construction).
            float y = UI.ImagineUI.Instance != null ? viewHeight - 174 - 150 : 10;
            // En mode construction, le panneau du bâtiment (HUD Toolkit) occupe le bas à droite : l'aide monte au-dessus.
            if (UI.ImagineUI.Instance != null && building != null && building.IsBuilding) y -= 60;
            if (!UI.UISkin.DrawGUI(new Rect(viewWidth - 334, y - 4, 328, 172), "panel", 0.4f))
                GUI.Box(new Rect(viewWidth - 330, y, 320, 164), "");
            GUI.Label(new Rect(viewWidth - 320, y + 4, 300, 160), help, richStyle);
        }

        private void DrawCrosshair()
        {
            GUI.Label(new Rect(viewWidth * 0.5f - 10, viewHeight * 0.5f - 10, 20, 20), "+", centerStyle);

            // Arc en main : le viseur montre aussi les flèches qui restent.
            ItemData hand = equipment != null ? equipment.MainHand : null;
            if (hand != null && hand.isRanged && hand.ammo != null && inventory != null)
            {
                int arrows = inventory.Count(hand.ammo);
                GUI.Label(new Rect(viewWidth * 0.5f - 60, viewHeight * 0.5f + 12, 120, 20),
                          arrows > 0 ? $"<b>{arrows}</b> {hand.ammo.displayName.ToLower()}" : "<color=#ff7a6a>plus de flèches</color>",
                          centerStyle);
            }
        }

        private void DrawPrompt()
        {
            if (interactor == null || health == null || health.IsDead) return;

            string text = null;
            if (interactor.Current != null) text = $"<b>[E]</b> {interactor.Current.Prompt}";
            else if (interactor.NearbyResource != null) text = $"<b>[Clic gauche]</b> Frapper : {interactor.NearbyResource.HintText}";

            if (text == null) return;
            var rect = new Rect(viewWidth * 0.5f - 260, viewHeight * 0.68f, 520, 34);
            // Le skin : la ligne de liste de la maquette sous le texte ; sinon la boîte IMGUI.
            if (UI.UISkin.DrawGUI(rect, "row", 0.45f)) GUI.Label(rect, text, promptTextStyle);
            else GUI.Box(rect, text, promptStyle);
        }

        private void DrawMonsterBars()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead) continue;
                Vector3 worldPos = monster.transform.position + Vector3.up * monster.barHeight;
                if (Vector3.Distance(cam.transform.position, worldPos) > 30f) continue;

                Vector3 screen = cam.WorldToScreenPoint(worldPos);
                if (screen.z < 0f) continue; // derrière la caméra

                float x = screen.x / scale, y = (Screen.height - screen.y) / scale;
                string monsterName = monster.IsEnraged ? $"<color=#ff6060>{monster.displayName} (enragé)</color>" : monster.displayName;
                var unique = monster.GetComponent<UniqueMonster>();
                if (unique != null) monsterName = $"<color={UniqueColors.GoldHex}><b>★ {unique.title} ★</b></color>";
                GUI.Label(new Rect(x - 110, y - 20, 220, 18), monsterName, centerStyle);
                Bar(new Rect(x - 40, y, 80, 8), monster.HealthComponent.Normalized, new Color(0.9f, 0.25f, 0.2f));
            }
        }

        // Nom des PNJ, bulles de dialogue et (touche F3) ce qu'ils pensent.
        private void DrawNpcs()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            foreach (var speech in NPCSpeech.All)
            {
                NPCAgent npc = speech != null ? speech.Agent : null;
                if (npc == null || npc.Hidden) continue;
                Vector3 worldPos = npc.transform.position + Vector3.up * speech.bubbleHeight;
                float distance = Vector3.Distance(cam.transform.position, worldPos);
                if (distance > 28f) continue;

                Vector3 screen = cam.WorldToScreenPoint(worldPos);
                if (screen.z < 0f) continue; // derrière la caméra
                float x = screen.x / scale, y = (Screen.height - screen.y) / scale;

                if (distance < 16f || NPCAgent.DebugThoughts)
                    GUI.Label(new Rect(x - 110, y - 18, 220, 18), $"<b>{npc.npcName}</b> <color=#c8c8c8>({npc.role})</color>", centerStyle);

                if (NPCAgent.DebugThoughts)
                    GUI.Label(new Rect(x - 160, y, 320, 34),
                              $"<color=#9fd3ff><i>{npc.Thought}</i></color>\n<color=#aaaaaa>faim {npc.hunger:0.0} · soif {npc.thirst:0.0} · fatigue {npc.fatigue:0.0} · {npc.personality.Describe()}</color>",
                              centerStyle);

                if (speech.IsTalking)
                {
                    GUIContent content = new GUIContent(speech.Text);
                    float width = Mathf.Min(300f, bubbleStyle.CalcSize(content).x + 20f);
                    float height = bubbleStyle.CalcHeight(content, width);
                    var bubble = new Rect(x - width * 0.5f, y - 24 - height, width, height);
                    // Le skin : un petit panneau de cuir et d'or ; sinon la boîte IMGUI.
                    if (UI.UISkin.DrawGUI(bubble, "panel", 0.25f)) GUI.Label(bubble, content, bubbleTextStyle);
                    else GUI.Box(bubble, content, bubbleStyle);
                }
            }
        }

        private void DrawBuildBar()
        {
            var list = building.buildings;
            float height = 56 + list.Count * 20;
            var rect = new Rect(viewWidth * 0.5f - 300, viewHeight - height - 40, 600, height);
            GUI.Box(rect, "");
            GUILayout.BeginArea(new Rect(rect.x + 10, rect.y + 6, rect.width - 20, rect.height - 12));
            GUILayout.Label("<b>MODE CONSTRUCTION</b>   [1-9] choisir   [R] tourner   [Clic G] placer   [Clic D / B] quitter", richStyle);
            for (int i = 0; i < list.Count; i++)
            {
                string line = $"{i + 1}. {list[i].displayName}  —  {building.CostText(list[i])}";
                if (i == building.SelectedIndex) line = $"<color=#7dff7d><b>▶ {line}</b></color>";
                GUILayout.Label(line, richStyle);
            }
            string statusColor = building.CanPlaceHere ? "#7dff7d" : "#ff7d7d";
            GUILayout.Label($"État : <color={statusColor}>{building.Status}</color>", richStyle);
            GUILayout.EndArea();
        }

        private void DrawDeathScreen()
        {
            GUI.color = new Color(0.3f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, viewWidth, viewHeight), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var style = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 36 };
            GUI.Label(new Rect(0, viewHeight * 0.4f, viewWidth, 60), "Vous êtes mort", style);
        }

        // ------------------------------------------------------------------ Inventaire

        private void DrawInventory()
        {
            Rect window = Centered(560, 450);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            GUILayout.Label("Inventaire", titleStyle);
            GUILayout.Label("Clic : utiliser / équiper / manger      Maj + Clic : jeter au sol      [Tab] fermer", richStyle);
            GUILayout.Space(6);
            DrawGrid(inventory, 6, index =>
            {
                if (Event.current.shift) pendingActions.Add(() => DropSlot(index));
                else pendingActions.Add(() => equipment.UseSlot(index));
            }, true);
            GUILayout.Space(4);
            GUILayout.Label(GUI.tooltip, richStyle); // description de l'objet survolé
            GUILayout.EndArea();
        }

        /// <summary>Dessine les cases d'un inventaire en grille. onClick reçoit le numéro de la case.</summary>
        private void DrawGrid(Inventory inv, int columns, Action<int> onClick, bool showEquipped)
        {
            var slots = inv.Slots;
            for (int row = 0; row * columns < slots.Count; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < columns; col++)
                {
                    int index = row * columns + col;
                    if (index >= slots.Count) break;

                    InventorySlot slot = slots[index];
                    string label = "", tooltip = "";
                    if (!slot.IsEmpty)
                    {
                        string name = slot.item.isUnique
                            ? $"<color={UniqueColors.GoldHex}>★ {slot.item.displayName}</color>"
                            : slot.item.displayName;
                        label = slot.item.HasDurability
                            ? $"{name}\n{DurabilityText(slot)}"
                            : $"{name}\n<b>x{slot.amount}</b>";
                        if (showEquipped && equipment.IsEquippedSlot(index)) label += "\n<color=#7dff7d>[équipé]</color>";
                        tooltip = ItemTooltip(slot.item);
                    }

                    if (GUILayout.Button(new GUIContent(label, tooltip), slotStyle, GUILayout.Width(84), GUILayout.Height(66)) && !slot.IsEmpty)
                        onClick(index);
                }
                GUILayout.EndHorizontal();
            }
        }

        private static string ItemTooltip(ItemData item)
        {
            string text = $"<b>{item.displayName}</b> — {item.description}";
            if (item.isUnique)
            {
                text = $"<color={UniqueColors.GoldHex}><b>★ {item.displayName}</b> — OBJET UNIQUE : un seul exemplaire au monde. " +
                       "Ne peut être ni vendu, ni jeté.</color>";
                if (!string.IsNullOrEmpty(item.lore)) text += $"\n<i>{item.lore}</i>";
                var record = WorldState.GetUniqueItem(item.id);
                if (record != null) text += $"\nObtenu pour la première fois par {record.firstObtainedBy} ({record.firstObtainedAt}).";
            }
            return text;
        }

        private void DropSlot(int index)
        {
            var slot = inventory.Slots[index];
            if (!slot.IsEmpty && slot.item.isUnique)
            {
                MessageLog.Add("Un objet unique ne peut pas être jeté. Rangez-le dans un coffre si besoin.", MessageLog.Warning);
                return;
            }
            InventorySlot taken = inventory.TakeSlot(index);
            if (taken == null) return;
            Vector3 pos = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.4f;
            WorldItem.Spawn(taken.item, taken.amount, pos, taken.durability);
            MessageLog.Add($"Jeté : {taken.item.displayName} x{taken.amount}");
        }

        // ------------------------------------------------------------------ Fabrication

        private void DrawCrafting()
        {
            Rect window = Centered(580, 460);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            GUILayout.Label("Fabrication", titleStyle);
            GUILayout.Label("Certaines recettes demandent d'être près d'un Établi ou d'une Forge (au village, ou construits par vous).", richStyle);

            craftScroll = GUILayout.BeginScrollView(craftScroll);
            foreach (var recipe in crafting.knownRecipes)
            {
                if (recipe == null) continue;

                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.BeginVertical();
                GUILayout.Label($"<b>{recipe.DisplayName}</b> x{recipe.resultAmount}", richStyle);

                var parts = new List<string>();
                foreach (var ing in recipe.ingredients)
                {
                    int owned = crafting.CountOwned(ing.item);
                    string color = owned >= ing.amount ? "#7dff7d" : "#ff7d7d";
                    parts.Add($"<color={color}>{ing.item.displayName} {owned}/{ing.amount}</color>");
                }
                GUILayout.Label(string.Join("   ", parts), richStyle);

                string stationColor = crafting.HasStation(recipe) ? "#bbbbbb" : "#ff7d7d";
                GUILayout.Label($"<color={stationColor}>Lieu : {RecipeData.StationName(recipe.requiredStation)}</color>", richStyle);
                GUILayout.EndVertical();

                GUI.enabled = crafting.CanCraft(recipe);
                if (GUILayout.Button("Fabriquer", GUILayout.Width(110), GUILayout.Height(48)))
                {
                    RecipeData r = recipe;
                    pendingActions.Add(() => crafting.Craft(r));
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ Marché

        private void DrawShop()
        {
            if (merchant == null) return;

            Rect window = Centered(640, 440);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            int gold = inventory.Count(merchant.currency);
            GUILayout.Label($"{merchant.merchantName} — Marché", titleStyle);
            GUILayout.Label($"Étal rempli à <b>{Mathf.RoundToInt(merchant.StockRatio * 100f)} %</b>" +
                            (merchant.EmptyCount > 0 ? $"   <color=#ff9a6a>{merchant.EmptyCount} article(s) en rupture</color>" : ""),
                            richStyle);
            GUILayout.Label($"Votre or : <color=#ffd54a><b>{gold}</b></color>      [Échap] fermer", richStyle);

            shopScroll = GUILayout.BeginScrollView(shopScroll);
            GUILayout.BeginHorizontal();

            // Colonne ACHETER
            GUILayout.BeginVertical(GUILayout.Width(295));
            GUILayout.Label("<b>Acheter</b>", richStyle);
            foreach (var entry in merchant.stock)
            {
                if (entry.item == null) continue;
                int price = merchant.BuyPrice(entry, inventory);
                GUI.enabled = gold >= price && entry.InStock;
                string label = entry.InStock
                    ? $"{entry.item.displayName} (x{entry.quantity}) — {price} or"
                    : $"{entry.item.displayName} — <color=#ff9a6a>Rupture de stock</color>";
                if (GUILayout.Button(label, slotStyle, GUILayout.Height(28)))
                {
                    Merchant.ShopEntry e = entry;
                    pendingActions.Add(() => merchant.Buy(e, inventory));
                }
                GUI.enabled = true;
            }
            GUILayout.EndVertical();

            // Colonne VENDRE (un bouton par type d'objet possédé)
            GUILayout.BeginVertical(GUILayout.Width(295));
            GUILayout.Label("<b>Vendre (1 unité)</b>", richStyle);
            var listed = new HashSet<ItemData>();
            foreach (var slot in inventory.Slots)
            {
                if (slot.IsEmpty || !merchant.CanSell(slot.item) || !listed.Add(slot.item)) continue;
                ItemData item = slot.item;
                string label = $"{item.displayName} (x{inventory.Count(item)}) — +{merchant.SellPrice(item, inventory)} or";
                if (GUILayout.Button(label, GUILayout.Height(28)))
                    pendingActions.Add(() => merchant.Sell(item, inventory));
            }
            if (listed.Count == 0) GUILayout.Label("Rien à vendre pour l'instant.", richStyle);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ Forge

        private void DrawSmithy()
        {
            if (smithy == null) return;

            Rect window = Centered(700, 470);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            int gold = inventory.Count(smithy.currency);
            GUILayout.Label(smithy.smithyName, titleStyle);

            string fire = smithy.IsHot ? "<color=#ffa040>chaude</color>"
                        : smithy.heat > 0.05f ? $"<color=#ffcf80>chauffe ({Mathf.RoundToInt(smithy.heat * 100f)} %)</color>"
                        : "<color=#9a9a9a>froide</color>";
            GUILayout.Label($"Forge : {fire}    Réserve : bois <b>{smithy.fuel}</b>/{smithy.maxFuel} · minerai <b>{smithy.ore}</b>/{smithy.maxOre} · lingots <b>{smithy.ingots}</b>/{smithy.maxIngots}",
                            richStyle);
            GUILayout.Label($"Votre or : <color=#ffd54a><b>{gold}</b></color>      [Échap] fermer", richStyle);

            int ready = smithy.ReadyCountFor(inventory);
            SmithyTabs[4] = ready > 0 ? $"Mes commandes ({ready} prête{(ready > 1 ? "s" : "")})" : "Mes commandes";
            smithyTab = GUILayout.Toolbar(smithyTab, SmithyTabs, GUILayout.Height(26));
            GUILayout.Space(4);

            smithyScroll = GUILayout.BeginScrollView(smithyScroll);
            switch (smithyTab)
            {
                case 0: DrawSmithyRepair(gold); break;
                case 1: DrawSmithyForge(gold); break;
                case 2: DrawSmithySmelt(); break;
                case 3: DrawSmithySell(); break;
                default: DrawSmithyOrders(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // Tous les objets usés de l'inventaire.
        private void DrawSmithyRepair(int gold)
        {
            GUILayout.Label("L'objet est confié à la forge, puis récupéré remis à neuf (onglet « Mes commandes »).", richStyle);
            bool any = false;
            var slots = inventory.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty || !slot.item.HasDurability || slot.durability >= slot.item.maxDurability) continue;
                any = true;
                string problem = smithy.RepairProblem(slot, inventory);
                int price = problem == null ? smithy.RepairPrice(slot, inventory) : 0;
                string equipped = equipment != null && equipment.IsEquippedSlot(i) ? " <color=#9fd3ff>(équipé)</color>" : "";
                string label = problem == null
                    ? $"{slot.item.displayName}{equipped} — usure {slot.durability}/{slot.item.maxDurability} — <b>{price} or</b>"
                    : $"{slot.item.displayName}{equipped} — <color=#ff9a6a>{problem}</color>";
                GUI.enabled = problem == null && gold >= price;
                if (GUILayout.Button(label, slotStyle, GUILayout.Height(28)))
                {
                    int index = i;
                    pendingActions.Add(() => smithy.Repair(index, inventory));
                }
                GUI.enabled = true;
            }
            if (!any) GUILayout.Label("Aucun objet usé dans votre inventaire.", richStyle);
        }

        private void DrawSmithyForge(int gold)
        {
            ItemData ingot = smithy.ingotItem;
            GUILayout.Label($"Apportez les lingots (vous en avez <b>{inventory.Count(ingot)}</b>) et payez la façon. " +
                            $"Il vous en manque ? La forge les fournit à {smithy.IngotPrice(inventory)} or pièce.", richStyle);
            foreach (var recipe in smithy.recipes)
            {
                if (recipe == null || recipe.result == null) continue;
                string problem = smithy.ForgeProblem(recipe, inventory);
                int price = smithy.ForgePrice(recipe, inventory);
                int missing = smithy.MissingIngots(recipe, inventory);
                string ingots = missing > 0 ? $"{recipe.ingots} lingots (dont {missing} de la forge)" : $"{recipe.ingots} lingots";
                string label = problem == null
                    ? $"{recipe.result.displayName} — {ingots} — <b>{price} or</b> — ≈ {recipe.hours:0.#} h de travail"
                    : $"{recipe.result.displayName} — <color=#ff9a6a>{problem}</color>";
                GUI.enabled = problem == null && gold >= price;
                if (GUILayout.Button(label, slotStyle, GUILayout.Height(28)))
                {
                    SmithRecipe r = recipe;
                    pendingActions.Add(() => smithy.Commission(r, inventory));
                }
                GUI.enabled = true;
            }
        }

        private void DrawSmithySmelt()
        {
            ItemData ore = smithy.oreItem;
            if (ore == null) return;
            GUILayout.Label($"{smithy.oreForOneIngot} {ore.displayName.ToLower()} → 1 lingot. " +
                            $"Gratuit : la forge garde {Mathf.Max(0, smithy.oreForOneIngot - 2)} minerai(s) pour sa peine. " +
                            $"Vous avez <b>{inventory.Count(ore)}</b> minerai(s).", richStyle);
            string problem = smithy.SmeltProblem(inventory);
            GUI.enabled = problem == null;
            string label = problem == null ? $"Fondre {smithy.oreForOneIngot} minerais → 1 lingot de fer" : $"<color=#ff9a6a>{problem}</color>";
            if (GUILayout.Button(label, slotStyle, GUILayout.Height(28)))
                pendingActions.Add(() => smithy.Smelt(inventory));
            GUI.enabled = true;
        }

        private void DrawSmithySell()
        {
            GUILayout.Label("La forge rachète bois, minerai et lingots. Elle paie plus cher quand elle en manque.", richStyle);
            foreach (var item in new[] { smithy.fuelItem, smithy.oreItem, smithy.ingotItem })
            {
                if (item == null) continue;
                int have = inventory.Count(item);
                bool full = smithy.StockOf(item) >= smithy.MaxOf(item);
                string label = full
                    ? $"{item.displayName} — <color=#9a9a9a>la forge en a assez</color>"
                    : $"{item.displayName} (x{have}) — <b>+{smithy.MaterialPrice(item, inventory)} or</b>";
                GUI.enabled = have > 0 && !full;
                if (GUILayout.Button(label, slotStyle, GUILayout.Height(28)))
                {
                    ItemData material = item;
                    pendingActions.Add(() => smithy.SellMaterial(material, inventory));
                }
                GUI.enabled = true;
            }
        }

        private void DrawSmithyOrders()
        {
            var mine = smithy.OrdersOf(inventory);
            if (mine.Count == 0)
            {
                GUILayout.Label("Aucune commande en cours.", richStyle);
                return;
            }
            foreach (var order in mine)
            {
                if (order.Ready)
                {
                    if (GUILayout.Button($"<color=#8aff8a><b>PRÊTE</b></color> — {order.Title} — Récupérer", slotStyle, GUILayout.Height(28)))
                    {
                        SmithOrder o = order;
                        pendingActions.Add(() => smithy.Collect(o, inventory));
                    }
                }
                else
                {
                    GUILayout.Label($"{order.Title} — {Mathf.RoundToInt(order.Progress * 100f)} % — {smithy.ReadyEstimate(order)}", richStyle);
                }
            }
        }

        // ------------------------------------------------------------------ Herboristerie

        private void DrawApothecary()
        {
            Apothecary a = apothecary;
            if (a == null) return;

            Rect window = Centered(700, 470);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            int gold = inventory.Count(a.currency);
            GUILayout.Label($"{a.apothecaryName} — chez {a.HerbalistName}", titleStyle);
            GUILayout.Label($"Réserve : feuilles <b>{a.leaves}</b>/{a.maxLeaves} · racines <b>{a.roots}</b>/{a.maxRoots} · fleurs de lune <b>{a.flowers}</b>/{a.maxFlowers}",
                            richStyle);
            GUILayout.Label($"Votre or : <color=#ffd54a><b>{gold}</b></color>      [Échap] fermer", richStyle);

            int ready = a.ReadyCountFor(inventory);
            HerbTabs[2] = ready > 0 ? $"Commander ({ready} prête{(ready > 1 ? "s" : "")})" : "Commander";
            herbTab = GUILayout.Toolbar(herbTab, HerbTabs, GUILayout.Height(26));
            GUILayout.Space(4);

            herbScroll = GUILayout.BeginScrollView(herbScroll);
            switch (herbTab)
            {
                case 0: DrawHerbRemedies(a); break;
                case 1: DrawHerbCare(a); break;
                case 2: DrawHerbOrders(a); break;
                case 3: DrawHerbSell(a); break;
                default: DrawHerbal(a); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHerbRemedies(Apothecary a)
        {
            GUILayout.Label("Ce qui est sur les étagères. Le stock se refait au chaudron.", richStyle);
            foreach (var entry in a.shelf)
            {
                if (entry.item == null) continue;
                Merchant.ShopEntry e = entry;
                string problem = entry.quantity <= 0 ? "épuisé" : null;
                InnButton($"{entry.item.displayName} (x{entry.quantity}) — <b>{a.RemedyPrice(entry, inventory)} or</b>\n<color=#bbbbbb>{entry.item.description}</color>",
                          problem, () => a.BuyRemedy(e, inventory));
            }
        }

        private void DrawHerbCare(Apothecary a)
        {
            var buffs = PlayerBuffs.Of(inventory);
            bool poisoned = buffs != null && buffs.IsPoisoned;
            string state = health != null ? $"Vie : <b>{Mathf.CeilToInt(health.Current)}</b>/{Mathf.CeilToInt(health.Max)}" : "";
            if (poisoned) state += "   <color=#ff6a6a><b>Empoisonné</b></color>";
            GUILayout.Label(state, richStyle);
            GUILayout.Label($"Elle referme vos plaies et chasse le poison. Gratuit si vous êtes à moins de {Mathf.RoundToInt(a.freeHealBelow * 100f)} % de vie.",
                            richStyle);
            string problem = a.HealProblem(inventory);
            int price = problem == null ? a.HealPrice(inventory) : 0;
            InnButton(price > 0 ? $"Se faire soigner — <b>{price} or</b>" : "Se faire soigner — <color=#8aff8a>gratuit</color>", problem, () => a.Heal(inventory));
        }

        private void DrawHerbOrders(Apothecary a)
        {
            GUILayout.Label("Apportez les plantes : elle prépare le remède au chaudron.", richStyle);
            foreach (var recipe in a.OrderableRecipes())
            {
                HerbRecipe r = recipe;
                InnButton($"{recipe.result.displayName} — {Apothecary.IngredientsText(recipe, a)} + <b>{a.OrderPrice(recipe, inventory)} or</b>",
                          a.OrderProblem(recipe, inventory), () => a.Commission(r, inventory));
            }

            var mine = a.OrdersOf(inventory);
            if (mine.Count == 0) return;
            GUILayout.Space(8);
            GUILayout.Label("<b>Mes préparations</b>", richStyle);
            foreach (var order in mine)
            {
                if (order.Ready)
                {
                    HerbOrder o = order;
                    if (GUILayout.Button($"<color=#8aff8a><b>PRÊTE</b></color> — {order.Item.displayName} — Récupérer", slotStyle, GUILayout.Height(28)))
                        pendingActions.Add(() => a.Collect(o, inventory));
                }
                else
                {
                    GUILayout.Label($"{order.Item.displayName} — {Mathf.RoundToInt(order.Progress * 100f)} % — {a.ReadyEstimate(order)}", richStyle);
                }
            }
        }

        private void DrawHerbSell(Apothecary a)
        {
            GUILayout.Label("Elle rachète les plantes. Plus sa réserve est vide, plus elle paie.", richStyle);
            foreach (var item in new[] { a.leafItem, a.rootItem, a.flowerItem })
            {
                if (item == null) continue;
                ItemData herb = item;
                int have = inventory.Count(item);
                string problem = have <= 0 ? "vous n'en avez pas" : a.StockOf(item) >= a.MaxOf(item) ? "elle en a assez" : null;
                InnButton($"{item.displayName} (x{have}) — <b>+{a.HerbPrice(item, inventory)} or</b>", problem, () => a.SellHerb(herb, inventory));
            }
        }

        private void DrawHerbal(Apothecary a)
        {
            foreach (var note in a.herbalNotes) GUILayout.Label("• " + note, richStyle);
            GUILayout.Space(8);
            GUILayout.Label($"<b>Ses recettes</b> (il faut sa confiance) — {a.teachPrice} or la leçon :", richStyle);
            foreach (var recipe in a.teachable)
            {
                if (recipe == null) continue;
                RecipeData r = recipe;
                var ingredients = new List<string>();
                foreach (var i in recipe.ingredients) ingredients.Add($"{i.amount} {i.item.displayName.ToLower()}");
                InnButton($"Apprendre : {recipe.DisplayName} ({RecipeData.StationName(recipe.requiredStation)} : {string.Join(" + ", ingredients)})",
                          a.TeachProblem(recipe, inventory), () => a.Teach(r, inventory));
            }
        }

        // ------------------------------------------------------------------ Camp des chasseurs

        private void DrawHuntingCamp()
        {
            HuntingCamp c = huntingCamp;
            if (c == null) return;

            Rect window = Centered(700, 480);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            int gold = inventory.Count(c.currency);
            GUILayout.Label($"{c.campName} — chez {c.HunterName}", titleStyle);
            GUILayout.Label($"Réserve : viande <b>{c.meat}</b>/{c.maxMeat} · peaux <b>{c.hides}</b>/{c.maxHides} · crocs <b>{c.fangs}</b>/{c.maxFangs} · bois de cerf <b>{c.antlers}</b>/{c.maxAntlers}",
                            richStyle);
            GUILayout.Label($"Votre or : <color=#ffd54a><b>{gold}</b></color>      [Échap] fermer", richStyle);

            int ready = c.ReadyCountFor(inventory);
            int done = c.DoneCountFor(inventory);
            HuntTabs[2] = ready > 0 ? $"Tanner / Fumer ({ready} prêt{(ready > 1 ? "s" : "")})" : "Tanner / Fumer";
            HuntTabs[3] = done > 0 ? $"Primes ({done} à réclamer)" : c.BattueActive ? "Primes (battue !)" : "Primes";
            huntTab = GUILayout.Toolbar(huntTab, HuntTabs, GUILayout.Height(26));
            GUILayout.Space(4);

            huntScroll = GUILayout.BeginScrollView(huntScroll);
            switch (huntTab)
            {
                case 0: DrawHuntBuy(c); break;
                case 1: DrawHuntSell(c); break;
                case 2: DrawHuntOrders(c); break;
                case 3: DrawHuntBounties(c); break;
                default: DrawHuntTracks(c); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHuntBuy(HuntingCamp c)
        {
            GUILayout.Label("Ce que le camp produit. La viande séchée et le cuir viennent de sa chasse.", richStyle);
            foreach (var entry in c.shelf)
            {
                if (entry.item == null) continue;
                Merchant.ShopEntry e = entry;
                int amount = c.BuyAmount(entry);
                string problem = amount <= 0 ? "épuisé" : null;
                string lot = c.BundleOf(entry.item) > 1 ? $" — lot de {Mathf.Max(amount, 1)}" : "";
                InnButton($"{entry.item.displayName} (x{entry.quantity}){lot} — <b>{(amount > 0 ? c.BuyPrice(entry, inventory) : entry.price)} or</b>\n<color=#bbbbbb>{entry.item.description}</color>",
                          problem, () => c.Buy(e, inventory));
            }
        }

        private void DrawHuntSell(HuntingCamp c)
        {
            GUILayout.Label("Il rachète votre chasse. Plus sa réserve est vide, plus il paie. Il aime qu'on rapporte ce qu'on tue.", richStyle);
            foreach (var item in new[] { c.meatItem, c.hideItem, c.fangItem, c.antlerItem })
            {
                if (item == null) continue;
                ItemData game = item;
                int have = inventory.Count(item);
                string problem = have <= 0 ? "vous n'en avez pas" : c.StockOf(item) >= c.MaxOf(item) ? "il en a assez" : null;
                InnButton($"{item.displayName} (x{have}) — <b>+{c.SellPrice(item, inventory)} or</b>", problem, () => c.Sell(game, inventory));
            }
        }

        private void DrawHuntOrders(HuntingCamp c)
        {
            GUILayout.Label($"Déposez vos peaux ou votre viande (jusqu'à {c.maxPerOrder} à la fois) : c'est prêt quelques heures plus tard.", richStyle);
            foreach (var kind in new[] { HuntOrderKind.Tan, HuntOrderKind.Smoke })
            {
                HuntOrderKind k = kind;
                int amount = c.OrderAmount(kind, inventory);
                string problem = c.OrderProblem(kind, inventory);
                string verb = kind == HuntOrderKind.Tan ? "Tanner" : "Fumer";
                string price = problem == null ? $" — <b>{c.OrderPrice(kind, amount, inventory)} or</b>" : "";
                InnButton($"{verb} : {Mathf.Max(amount, 1)} × {c.InputOf(kind).displayName.ToLower()} → {c.ResultOf(kind).displayName.ToLower()} ({Mathf.RoundToInt(c.HoursOf(kind))} h){price}",
                          problem, () => c.Commission(k, inventory));
            }

            var mine = c.OrdersOf(inventory);
            if (mine.Count == 0) return;
            GUILayout.Space(8);
            GUILayout.Label("<b>Mes affaires au camp</b>", richStyle);
            foreach (var order in mine)
            {
                if (order.Ready)
                {
                    HuntOrder o = order;
                    if (GUILayout.Button($"<color=#8aff8a><b>PRÊT</b></color> — {order.Title} — Récupérer", slotStyle, GUILayout.Height(28)))
                        pendingActions.Add(() => c.Collect(o, inventory));
                }
                else GUILayout.Label($"{order.Title} — prêt vers {NPCAgent.HourText(order.readyAt % 24f)}", richStyle);
            }
        }

        private void DrawHuntBounties(HuntingCamp c)
        {
            HuntBounty today = c.TodayBounty;
            if (today != null)
            {
                GUILayout.Label("<b>Prime du jour</b>", richStyle);
                InnButton($"{today.Label} — <b>{today.reward} or</b>", c.AcceptProblem(false, inventory), () => c.Accept(false, inventory));
            }
            if (c.BattueActive)
            {
                GUILayout.Space(4);
                GUILayout.Label($"<color=#ffb060><b>Battue !</b></color> {c.WolvesNearCamp()} loups rôdent autour du camp. Abattez-en autour du camp aujourd'hui.", richStyle);
                InnButton($"{c.battueBounty.Label} autour du camp — <b>{c.battueBounty.reward} or</b>", c.AcceptProblem(true, inventory), () => c.Accept(true, inventory));
            }

            var mine = c.BountiesOf(inventory);
            if (mine.Count == 0) return;
            GUILayout.Space(8);
            GUILayout.Label("<b>Mes primes</b>", richStyle);
            foreach (var bounty in mine)
            {
                if (bounty.Done)
                {
                    HuntBounty b = bounty;
                    if (GUILayout.Button($"<color=#8aff8a><b>REMPLIE</b></color> — {bounty.Label} — Réclamer {bounty.reward} or", slotStyle, GUILayout.Height(28)))
                        pendingActions.Add(() => c.Claim(b, inventory));
                }
                else GUILayout.Label($"{bounty.Label}{(bounty.battue ? " (battue)" : "")} — {bounty.progress}/{bounty.count}", richStyle);
            }
        }

        private void DrawHuntTracks(HuntingCamp c)
        {
            foreach (var note in c.trackNotes) GUILayout.Label("• " + note, richStyle);
            GUILayout.Space(4);
            bool trusted = c.brain == null || c.brain.TrustOf(inventory) >= c.liveTracksTrust;
            GUILayout.Label(trusted ? $"<b>Ce matin :</b> {c.LiveTracks()}"
                                    : "<color=#bbbbbb>« Ce que j'ai vu ce matin ? Reviens quand je te connaîtrai mieux. »</color>", richStyle);
            GUILayout.Space(8);
            GUILayout.Label($"<b>Ce qu'il peut t'apprendre</b> (il faut sa confiance) — {c.teachPrice} or la leçon :", richStyle);
            foreach (var recipe in c.teachable)
            {
                if (recipe == null) continue;
                RecipeData r = recipe;
                var ingredients = new List<string>();
                foreach (var i in recipe.ingredients) ingredients.Add($"{i.amount} {i.item.displayName.ToLower()}");
                InnButton($"Apprendre : {recipe.DisplayName} ({RecipeData.StationName(recipe.requiredStation)} : {string.Join(" + ", ingredients)})",
                          c.TeachProblem(recipe, inventory), () => c.Teach(r, inventory));
            }
        }

        // ------------------------------------------------------------------ L'Ancien : le Livre du village

        private void DrawElder()
        {
            ElderLectern l = elderLectern;
            if (l == null) return;
            ElderBrain elder = l.elder;

            Rect window = Centered(720, 490);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            GUILayout.Label($"{l.bookName} — tenu par {l.ElderName}", titleStyle);

            ReputationRank rank = VillageReputation.RankOf(player.transform);
            ClanRecord clan = ClanRegistry.ClanOf(player.transform);
            string clanText = clan != null ? $" · clan <color={ClanRegistry.Hex(clan.banner)}><b>« {clan.name} »</b></color>" : "";
            string festival = VillageFestival.Today ? " · <color=#ffd54a><b>Jour de fête !</b></color>"
                            : VillageFestival.Tomorrow ? " · <color=#ffd54a>Fête demain</color>"
                            : $" · prochaine fête : jour {VillageFestival.NextFestivalDay()}";
            GUILayout.Label($"Jour {NPCAgent.Day} · Votre titre : <b>{VillageReputation.Title(rank)}</b>{clanText}{festival}", richStyle);
            GUILayout.Label(l.ElderPresent ? $"{l.ElderName} est au village (approchez-vous de lui pour ses services).      [Échap] fermer"
                                           : $"<color=#ff9a6a>{l.ElderAbsentReason}.</color> Le Livre se lit quand même.      [Échap] fermer", richStyle);

            elderTab = GUILayout.Toolbar(elderTab, ElderTabs, GUILayout.Height(26));
            GUILayout.Space(4);

            elderScroll = GUILayout.BeginScrollView(elderScroll);
            switch (elderTab)
            {
                case 0: DrawElderChronicle(elder); break;
                case 1: DrawElderLegends(elder); break;
                case 2: DrawElderBestiary(); break;
                case 3: DrawElderReputation(rank); break;
                case 4: DrawElderClans(elder, clan); break;
                default: DrawElderDuels(elder); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawElderChronicle(ElderBrain elder)
        {
            if (elder != null && elder.NewsDay == NPCAgent.Day && elder.TodayNews.Count > 0)
            {
                GUILayout.Label("<b>Les nouvelles du jour</b> (recueillies pendant son tour du village)", richStyle);
                foreach (var line in elder.TodayNews) GUILayout.Label("• " + line, richStyle);
                GUILayout.Space(6);
            }

            var pages = VillageChronicle.Pages;
            if (pages.Count == 0)
            {
                GUILayout.Label("<i>Le Livre est encore vierge. Les grands exploits, les sauvetages, les clans y seront écrits.</i>", richStyle);
                return;
            }
            GUILayout.Label("<b>Les pages du Livre</b> (les plus récentes d'abord)", richStyle);
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                ChronicleEntry e = pages[i];
                GUILayout.Label($"<color=#999999>Jour {e.day}</color>  <color={VillageChronicle.KindColor(e.kind)}><b>{VillageChronicle.KindName(e.kind)}</b></color> — {e.text}", richStyle);
            }
        }

        private void DrawElderLegends(ElderBrain elder)
        {
            GUILayout.Label("Les légendes de l'Ancien ne sont pas des contes : ce sont des indices. Il les raconte aussi le soir, au feu de camp.", richStyle);
            GUILayout.Space(4);
            foreach (var legend in ElderLines.Legends)
            {
                ElderLegend lg = legend;
                bool heard = elder != null && elder.HasHeard(player.transform, legend);
                bool allowed = elder == null || elder.CanHear(player.transform, legend);
                if (heard)
                {
                    GUILayout.Label($"<b>« {legend.title} »</b> — {legend.summary}", richStyle);
                    if (elder != null) InnButton($"Réécouter « {legend.title} »", elder.LegendProblem(player.transform, legend), () => elder.TellLegend(player.transform, lg));
                }
                else if (!allowed)
                    GUILayout.Label($"<color=#888888><b>« {legend.title} »</b> — {ElderLines.NotYetLegend()} (titre requis : « {VillageReputation.Title(legend.minRank)} »)</color>", richStyle);
                else if (elder != null)
                    InnButton($"Écouter « {legend.title} »", elder.LegendProblem(player.transform, legend), () => elder.TellLegend(player.transform, lg));
                GUILayout.Space(2);
            }
        }

        private void DrawElderBestiary()
        {
            GUILayout.Label($"Le bestiaire du village : chaque espèce s'y écrit la première fois qu'elle est abattue. {Bestiary.KnownCount()} / {Bestiary.Entries.Length} fiches.", richStyle);
            GUILayout.Space(4);
            foreach (var entry in Bestiary.Entries)
            {
                string star = entry.unique ? "<color=#c58aff>★</color> " : "";
                if (!Bestiary.Known(entry.id))
                {
                    GUILayout.Label($"<color=#888888>{star}<b>???</b> — {entry.zone}. Personne ne l'a encore abattu.</color>", richStyle);
                    GUILayout.Space(2);
                    continue;
                }
                GUILayout.Label($"{star}<b>{entry.name}</b> <color=#999999>— {entry.zone}</color>", richStyle);
                GUILayout.Label(entry.description, richStyle);
                GUILayout.Label($"<color=#ffd54a>Le conseil de l'Ancien :</color> {entry.advice}", richStyle);
                GUILayout.Label($"<color=#999999>Butin : {entry.loot}</color>", richStyle);
                GUILayout.Space(6);
            }
        }

        private void DrawElderReputation(ReputationRank rank)
        {
            float value = VillageReputation.Of(player.transform);
            GUILayout.Label($"<b>{VillageReputation.Title(rank)}</b> — réputation au village : <b>{Mathf.RoundToInt(value * 100f)} %</b>", richStyle);
            Rect bar = GUILayoutUtility.GetRect(600, 16);
            Bar(bar, (value + 1f) * 0.5f, value >= 0f ? new Color(0.4f, 0.8f, 0.4f) : new Color(0.85f, 0.35f, 0.3f));
            GUILayout.Label(VillageReputation.Perks(rank), richStyle);
            string next = VillageReputation.NextStep(player.transform);
            if (next != null) GUILayout.Label($"<color=#bbbbbb>Prochain titre : {next}</color>", richStyle);
            float deeds = VillageReputation.Deeds(NPCAgent.PlayerIdOf(player.transform));
            if (deeds > 0f) GUILayout.Label($"<color=#bbbbbb>Dont exploits écrits dans le Livre : +{Mathf.RoundToInt(deeds * 100f)} %</color>", richStyle);
            if (VillageFestival.Today) GUILayout.Label($"<color=#ffd54a>Jour de fête : -{Mathf.RoundToInt(VillageFestival.Discount * 100f)} % chez tous les villageois.</color>", richStyle);

            GUILayout.Space(8);
            GUILayout.Label("<b>Ce que pense chaque villageois</b>", richStyle);
            foreach (var npc in NPCAgent.All)
            {
                if (!(npc is VillagerBrain v)) continue;
                float trust = v.TrustOf(player.transform);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{v.npcName} <color=#999999>({v.role.ToLower()})</color>", richStyle, GUILayout.Width(220));
                Rect r = GUILayoutUtility.GetRect(300, 14);
                Bar(r, (trust + 1f) * 0.5f, trust >= 0f ? new Color(0.4f, 0.75f, 0.9f) : new Color(0.85f, 0.35f, 0.3f));
                GUILayout.Label($"{Mathf.RoundToInt(trust * 100f)} %", richStyle, GUILayout.Width(60));
                GUILayout.EndHorizontal();
            }
        }

        private void DrawElderClans(ElderBrain elder, ClanRecord clan)
        {
            if (clan != null)
            {
                GUILayout.Label($"<b>Votre clan : <color={ClanRegistry.Hex(clan.banner)}>« {clan.name} »</color></b>", richStyle);
                if (!string.IsNullOrEmpty(clan.motto)) GUILayout.Label($"<i>« {clan.motto} »</i>", richStyle);
                GUILayout.Label($"Fondé le jour {clan.foundedDay} par {clan.founderName}. Membres : {string.Join(", ", clan.memberNames)}.", richStyle);
                GUILayout.Label("<color=#bbbbbb>Inviter d'autres joueurs : avec le multijoueur.</color>", richStyle);
                if (elder != null) InnButton("Quitter le clan", null, () => elder.LeaveClan(player.transform));
            }
            else
            {
                GUILayout.Label($"Fonder un clan : l'Ancien le bénit et l'inscrit au registre ; tous les villageois salueront ses membres. " +
                                $"Il faut être « {VillageReputation.Title(ClanRegistry.RequiredRank)} » et payer <b>{ClanRegistry.FoundingFee} or</b>.", richStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Nom du clan :", richStyle, GUILayout.Width(110));
                clanName = GUILayout.TextField(clanName ?? "", ClanRegistry.MaxNameLength, GUILayout.Width(300));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Devise :", richStyle, GUILayout.Width(110));
                clanMotto = GUILayout.TextField(clanMotto ?? "", ClanRegistry.MaxMottoLength, GUILayout.Width(450));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Bannière :", richStyle, GUILayout.Width(110));
                var names = new string[ClanRegistry.BannerColorNames.Length];
                for (int i = 0; i < names.Length; i++)
                    names[i] = $"<color={ClanRegistry.Hex(ClanRegistry.BannerColors[i])}>■</color> {ClanRegistry.BannerColorNames[i]}";
                clanColor = GUILayout.SelectionGrid(clanColor, names, 4, slotStyle, GUILayout.Width(450));
                GUILayout.EndHorizontal();

                string problem = elder != null ? elder.FoundClanProblem(player.transform, clanName, clanMotto, currency) : "l'Ancien n'est pas là";
                string n = clanName, m = clanMotto;
                int c = clanColor;
                InnButton($"Fonder le clan — <b>{ClanRegistry.FoundingFee} or</b>", problem, () =>
                {
                    if (elder != null && elder.FoundClan(player.transform, n, m, c, currency))
                    {
                        clanName = "";
                        clanMotto = "";
                        GUIUtility.keyboardControl = 0;
                    }
                });
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Le registre des clans</b>", richStyle);
            if (ClanRegistry.All.Count == 0) GUILayout.Label("<i>Aucun clan pour l'instant.</i>", richStyle);
            foreach (var record in ClanRegistry.All)
                GUILayout.Label($"<color={ClanRegistry.Hex(record.banner)}>■</color> <b>{record.name}</b> — {record.memberIds.Count} membre{(record.memberIds.Count > 1 ? "s" : "")}, " +
                                $"fondé le jour {record.foundedDay} par {record.founderName}{(string.IsNullOrEmpty(record.motto) ? "" : $" — <i>« {record.motto} »</i>")}", richStyle);
        }

        private void DrawElderDuels(ElderBrain elder)
        {
            GUILayout.Label("<b>Le duel officiel</b> (arbitré par l'Ancien) : sous 30 % de vie, hors du cercle ou en abandonnant, on perd. " +
                            "<color=#ff9a6a>Le perdant perd son équipement</color> (arme et armure), une arme unique change de porteur. " +
                            "Personne ne meurt. <color=#bbbbbb>Entre joueurs : avec le multijoueur.</color>", richStyle);
            GUILayout.Space(6);

            DuelArena arena = DuelArena.Instance;
            GUILayout.Label("<b>Duel d'entraînement</b> contre un villageois volontaire — mêmes règles, <color=#8aff8a>sans rien perdre</color>. " +
                            "Allez au cercle de la place.", richStyle);
            if (arena == null) GUILayout.Label("<i>Pas de cercle de duel.</i>", richStyle);
            else if (arena.Active)
                GUILayout.Label($"Duel en cours contre <b>{(arena.Opponent != null ? arena.Opponent.npcName : "?")}</b> — " +
                                (arena.Fighting ? "combattez !" : "entrez dans le cercle de la place."), richStyle);
            else
            {
                foreach (var v in arena.Volunteers())
                {
                    VillagerBrain opponent = v;
                    InnButton($"Défier {v.npcName} ({v.role.ToLower()})", arena.ChallengeProblem(player.transform, v),
                              () => arena.Challenge(player.transform, opponent));
                }
            }

            GUILayout.Space(8);
            GUILayout.Label($"<b>Concours de tir de la fête</b> (jours de fête, {NPCAgent.HourText(VillageFestival.ContestFrom)} - {NPCAgent.HourText(VillageFestival.ContestTo)}) : " +
                            $"{VillageFestival.ContestShots} flèches dans la cible de la place, plus on tire de loin plus ça rapporte. " +
                            $"Battez le score de Rurik : <b>{VillageFestival.ContestPrize} or</b> et une page du Livre.", richStyle);
            if (VillageFestival.Today) GUILayout.Label($"Score de Rurik aujourd'hui : <b>{VillageFestival.RurikScore(NPCAgent.Day)}</b>", richStyle);
            string contestProblem = elder != null ? elder.ContestProblem(player.transform) : "l'Ancien n'est pas là";
            InnButton("S'inscrire au concours de tir", contestProblem, () => { if (elder != null) elder.RegisterContest(player.transform); });
        }

        // ------------------------------------------------------------------ Auberge

        private void DrawInn()
        {
            if (inn == null) return;

            Rect window = Centered(680, 460);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            int gold = inventory.Count(inn.currency);
            GUILayout.Label($"{inn.innName} — chez {inn.KeeperName}", titleStyle);
            InnDish dish = inn.TodaysDish;
            string dishText = dish != null ? $"{dish.displayName} ({inn.DishPortions} part{(inn.DishPortions > 1 ? "s" : "")})" : "pas encore prêt";
            GUILayout.Label($"Plat du jour : <b>{dishText}</b>    Garde-manger : <b>{inn.food}</b>/{inn.maxFood} · gourdes <b>{inn.flasks}</b>/{inn.maxFlasks}",
                            richStyle);
            GUILayout.Label($"Votre or : <color=#ffd54a><b>{gold}</b></color>      [Échap] fermer", richStyle);

            innTab = GUILayout.Toolbar(innTab, InnTabs, GUILayout.Height(26));
            GUILayout.Space(4);

            innScroll = GUILayout.BeginScrollView(innScroll);
            switch (innTab)
            {
                case 0: DrawInnEat(); break;
                case 1: DrawInnRoom(); break;
                case 2: DrawInnProvisions(); break;
                case 3: DrawInnSell(); break;
                default: DrawInnRumors(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void InnButton(string label, string problem, Action action)
        {
            GUI.enabled = problem == null;
            string text = problem == null ? label : $"{label}  <color=#ff9a6a>— {problem}</color>";
            if (GUILayout.Button(text, slotStyle, GUILayout.Height(34))) pendingActions.Add(action);
            GUI.enabled = true;
        }

        private void DrawInnEat()
        {
            GUILayout.Label($"Un repas remplit la faim et la soif et donne « Bien nourri » ({Mathf.RoundToInt(inn.wellFedHours)} h : la vie remonte doucement).",
                            richStyle);
            InnButton($"Repas chaud — <b>{inn.MealPrice(inventory)} or</b>", inn.MealProblem(), () => inn.Meal(inventory));
            InnDish dish = inn.TodaysDish;
            string dishLabel = dish != null
                ? $"{dish.displayName} — <b>{inn.DishPrice(inventory)} or</b>\n<color=#bbbbbb>{dish.description}</color>"
                : "Plat du jour";
            InnButton(dishLabel, inn.DishProblem(), () => inn.Dish(inventory));
        }

        private void DrawInnRoom()
        {
            if (inn.HasRoom(inventory))
            {
                GUILayout.Label($"Votre chambre est louée jusqu'au <b>{inn.RoomUntilText(inventory)}</b>. Vous y réapparaîtrez si vous mourez.", richStyle);
                bool night = NPCAgent.Hour >= 18f || NPCAgent.Hour < 6f;
                InnButton(night ? "Dormir jusqu'au matin (7h00)" : "Faire une sieste (3 h)", inn.SleepProblem(inventory), () => inn.Sleep(inventory));
                InnButton($"Prolonger de {Mathf.RoundToInt(inn.roomDays)} jours — <b>{inn.RoomPrice(inventory)} or</b>", null, () => inn.RentRoom(inventory));
            }
            else
            {
                GUILayout.Label($"Une chambre pour {Mathf.RoundToInt(inn.roomDays)} jours : vous pouvez y dormir (la nuit passe, vous êtes soigné et « Reposé ») " +
                                "et vous y réapparaissez si vous mourez.", richStyle);
                InnButton($"Louer une chambre — <b>{inn.RoomPrice(inventory)} or</b>", null, () => inn.RentRoom(inventory));
            }
        }

        private void DrawInnProvisions()
        {
            GUILayout.Label("De quoi tenir pendant une expédition.", richStyle);
            foreach (var item in new[] { inn.cookedMeat, inn.waterFlask })
            {
                if (item == null) continue;
                ItemData provision = item;
                InnButton($"{item.displayName} — <b>{inn.ProvisionPrice(item, inventory)} or</b>", inn.ProvisionProblem(item),
                          () => inn.BuyProvision(provision, inventory));
            }
        }

        private void DrawInnSell()
        {
            GUILayout.Label("L'aubergiste rachète de quoi cuisiner. Plus son garde-manger est vide, plus il paie.", richStyle);
            foreach (var item in new[] { inn.rawMeat, inn.berries, inn.vegetables, inn.eggs, inn.milk })
            {
                if (item == null) continue;
                int have = inventory.Count(item);
                ItemData food = item;
                string problem = have <= 0 ? "vous n'en avez pas" : inn.food >= inn.maxFood ? "garde-manger plein" : null;
                InnButton($"{item.displayName} (x{have}) — <b>+{inn.FoodPrice(item, inventory)} or</b>", problem, () => inn.SellFood(food, inventory));
            }
        }

        private void DrawInnRumors()
        {
            InnButton("Les nouvelles du village (gratuit)", null, () => inn.News(inventory));
            int price = inn.TipPrice(inventory);
            InnButton(price > 0 ? $"Un indice sur le monde — <b>{price} or</b>" : "Un indice sur le monde — <color=#8aff8a>offert aux habitués</color>",
                      null, () => inn.Tip(inventory));
            if (!string.IsNullOrEmpty(inn.LastTold))
            {
                GUILayout.Space(8);
                GUILayout.Label($"<i>« {inn.LastTold} »</i>", richStyle);
            }
        }

        private void DrawSleepOverlay()
        {
            float age = Time.time - sleepStart;
            if (age >= SleepFade) return;
            // Noir complet au début, puis le jour revient doucement.
            float alpha = age < 1f ? 1f : 1f - (age - 1f) / (SleepFade - 1f);
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, viewWidth, viewHeight), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            UI.UISkin.DrawGUI(new Rect(viewWidth * 0.5f - 230, viewHeight * 0.5f - 28, 460, 56), "banner", 0.5f); // le titre en bannière
            GUI.Label(new Rect(0, viewHeight * 0.5f - 15, viewWidth, 30), $"<size=20>{sleepText}</size>", centerStyle);
            GUI.color = Color.white;
        }

        // ------------------------------------------------------------------ Coffre

        private void DrawChest()
        {
            if (chest == null) return;

            Rect window = Centered(900, 450);
            GUI.Box(window, "");
            GUILayout.BeginArea(new Rect(window.x + 12, window.y + 10, window.width - 24, window.height - 20));
            GUILayout.Label(chest.chestName, titleStyle);
            GUILayout.Label("Cliquez sur une case pour la déplacer de l'autre côté.      [Échap] fermer", richStyle);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label("<b>Votre inventaire</b>", richStyle);
            DrawGrid(inventory, 6, index => pendingActions.Add(() => inventory.TransferSlotTo(index, chest.Storage)), true);
            GUILayout.EndVertical();

            GUILayout.Space(16);

            GUILayout.BeginVertical();
            GUILayout.Label("<b>Coffre</b>", richStyle);
            DrawGrid(chest.Storage, 4, index => pendingActions.Add(() => chest.Storage.TransferSlotTo(index, inventory)), false);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label(GUI.tooltip, richStyle);

            GUILayout.EndArea();
        }
    }
}
