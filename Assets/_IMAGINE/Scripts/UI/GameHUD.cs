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
        public enum Panel { None, Inventory, Crafting, Shop, Chest }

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
        private StorageChest chest;
        private SurvivalStats survival;
        private PlayerIdentity identity;
        private PlayerRace playerRace;

        private bool showHelp = true;
        private Vector2 craftScroll, shopScroll;
        private float scale = 1f, viewWidth, viewHeight;
        private GUIStyle slotStyle, titleStyle, richStyle, centerStyle, promptStyle, bubbleStyle;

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
        }

        // ------------------------------------------------------------------ Ouverture des menus

        public void Open(Panel panel)
        {
            // On quitte l'écran du coffre : il se referme (animation du couvercle plus tard).
            if (Current == Panel.Chest && panel != Panel.Chest && chest != null) chest.NotifyClosed();

            Current = panel;
            UIState.MenuOpen = panel != Panel.None;
            ApplyCursor();
        }

        public void OpenShop(Merchant m)
        {
            merchant = m;
            Open(Panel.Shop);
        }

        public void OpenChest(StorageChest c)
        {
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

            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I)) Toggle(Panel.Inventory);
            if (Input.GetKeyDown(KeyCode.C)) Toggle(Panel.Crafting);
            if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;
            if (Input.GetKeyDown(KeyCode.F3)) NPCAgent.DebugThoughts = !NPCAgent.DebugThoughts; // ce que pensent les PNJ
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
            if (player == null || CharacterCreator.IsOpen) return;
            EnsureStyles();

            scale = Screen.height / referenceHeight;
            viewWidth = Screen.width / scale;
            viewHeight = referenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            DrawMonsterBars();
            DrawNpcs();
            DrawStatus();
            DrawMessages();
            if (showHelp) DrawHelp();

            if (Current == Panel.None)
            {
                DrawCrosshair();
                DrawPrompt();
            }
            if (building != null && building.IsBuilding) DrawBuildBar();

            switch (Current)
            {
                case Panel.Inventory: DrawInventory(); break;
                case Panel.Crafting: DrawCrafting(); break;
                case Panel.Shop: DrawShop(); break;
                case Panel.Chest: DrawChest(); break;
            }

            if (health != null && health.IsDead) DrawDeathScreen();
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
        }

        private static void Bar(Rect rect, float fill, Color color)
        {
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
            GUI.Box(new Rect(10, 10, 280, 174), "");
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
                "Clic gauche : frapper / récolter\n" +
                "E : interagir / ramasser\n" +
                "Tab ou I : inventaire   C : fabrication\n" +
                "B : construire   Échap : fermer\n" +
                "F5 : sauvegarder   F9 : charger\n" +
                "F3 : voir ce que pensent les PNJ";
            GUI.Box(new Rect(viewWidth - 330, 10, 320, 164), "");
            GUI.Label(new Rect(viewWidth - 320, 14, 300, 160), help, richStyle);
        }

        private void DrawCrosshair()
        {
            GUI.Label(new Rect(viewWidth * 0.5f - 10, viewHeight * 0.5f - 10, 20, 20), "+", centerStyle);
        }

        private void DrawPrompt()
        {
            if (interactor == null || health == null || health.IsDead) return;

            string text = null;
            if (interactor.Current != null) text = $"<b>[E]</b> {interactor.Current.Prompt}";
            else if (interactor.NearbyResource != null) text = $"<b>[Clic gauche]</b> Frapper : {interactor.NearbyResource.HintText}";

            if (text != null) GUI.Box(new Rect(viewWidth * 0.5f - 260, viewHeight * 0.68f, 520, 34), text, promptStyle);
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
                    GUI.Box(new Rect(x - width * 0.5f, y - 24 - height, width, height), content, bubbleStyle);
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
