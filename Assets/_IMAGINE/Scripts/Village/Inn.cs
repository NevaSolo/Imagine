using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Imagine
{
    /// <summary>Un plat du jour : il change chaque jour et donne un bonus en plus de « Bien nourri ».</summary>
    [Serializable]
    public class InnDish
    {
        public string displayName = "Ragoût du chasseur";
        [TextArea] public string description;
        [Tooltip("Bonus donné (voir PlayerBuffs.Create).")]
        public string buffId = "ragout";
        public float buffHours = 12f;
    }

    /// <summary>Une place assise à une table de l'auberge.</summary>
    [Serializable]
    public class InnSeat
    {
        public Vector3 spot;
        public Vector3 lookAt;
        [Tooltip("Où se tient l'aubergiste pour servir cette place.")]
        public Vector3 serveSpot;
        [NonSerialized] public NPCAgent occupant;
        [NonSerialized] public bool wantsService;
        [NonSerialized] public bool ordersMeal;
    }

    /// <summary>
    /// L'auberge (sur le comptoir) : le cœur social du village.
    ///
    ///   Manger      : repas chaud (« Bien nourri » : la vie remonte doucement) ou plat du jour (bonus en plus, quantité limitée).
    ///   Chambre     : on la loue quelques jours ; on y dort (soigné, « Reposé ») et on y RÉAPPARAÎT après une mort.
    ///                 En solo, dormir la nuit fait passer la nuit. 🌐 En multijoueur, seulement le bonus.
    ///   Provisions  : viande cuite et gourdes d'eau pour partir en expédition.
    ///   Vendre      : l'auberge rachète viande crue et baies (garde-manger), plus cher quand il est presque vide.
    ///   Rumeurs     : les nouvelles du village (gratuites) et des indices utiles (payants, offerts aux habitués).
    ///
    /// Les tables accueillent aussi les villageois (repas, soirées) : l'aubergiste vient les servir.
    /// L'aubergiste lui-même (sa journée, ses gestes, ses répliques) est dans InnkeeperBrain.
    /// </summary>
    public class Inn : MonoBehaviour, IInteractable
    {
        /// <summary>L'auberge du village (une seule pour l'instant).</summary>
        public static Inn Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public string innName = "Auberge";
        public ItemData currency;

        [Header("Bâtiment")]
        [Tooltip("Le bâtiment : sert à savoir si un point est DANS l'auberge.")]
        public Transform building;
        [Tooltip("Demi-largeur (x) et demi-profondeur (z) de la salle, dans le repère du bâtiment.")]
        public Vector2 halfSize = new Vector2(3.9f, 2.9f);
        public Vector3 doorOutside;
        public Vector3 doorInside;
        [Tooltip("Devant la porte des chambres : on y dort, on y réapparaît, les villageois s'y abritent.")]
        public Vector3 roomSpot;
        public List<InnSeat> seats = new List<InnSeat>();

        [Header("Garde-manger")]
        [Tooltip("Portions de nourriture en réserve (un repas = une portion).")]
        public int food = 16;
        public int maxFood = 30;
        public int flasks = 6;
        public int maxFlasks = 6;
        public ItemData rawMeat;
        public ItemData berries;
        [Tooltip("Les légumes du champ (le fermier les livre chaque jour).")]
        public ItemData vegetables;
        public int foodPerVegetables = 2;
        [Tooltip("Les œufs et le lait de la ferme (le fermier les livre avec ses légumes).")]
        public ItemData eggs;
        public ItemData milk;
        public int foodPerEgg = 1;
        public int foodPerMilk = 2;
        public int foodPerMeat = 2;
        public int foodPerBerries = 1;

        [Header("Menu")]
        public int mealPrice = 8;
        public float mealHunger = 60f;
        public float mealThirst = 35f;
        public int dishPrice = 15;
        public float dishHunger = 85f;
        public float dishThirst = 45f;
        public int dishPortionsPerDay = 6;
        public List<InnDish> dishes = new List<InnDish>();
        [Tooltip("Durée du bonus « Bien nourri », en heures de jeu.")]
        public float wellFedHours = 24f;
        public ItemData cookedMeat;
        public int cookedMeatPrice = 12;
        public ItemData waterFlask;
        public int flaskPrice = 6;

        [Header("Chambres et rumeurs")]
        public int roomPrice = 20;
        [Tooltip("Durée d'une location, en jours de jeu.")]
        public float roomDays = 3f;
        [Tooltip("Durée du bonus « Reposé » après une nuit, en heures de jeu.")]
        public float restedHours = 24f;
        public int tipPrice = 5;

        [Header("Ambiance")]
        public List<Light> lamps = new List<Light>();
        public float lampLumens = 500f;
        public Renderer hearthEmbers;
        public Light hearthLight;
        public float hearthLumens = 700f;
        [Tooltip("Le toit disparaît (il garde son ombre) quand le joueur entre : la caméra voit la salle.")]
        public List<Renderer> roof = new List<Renderer>();

        /// <summary>L'aubergiste. Null = auberge toujours ouverte.</summary>
        [NonSerialized] public InnkeeperBrain brain;

        public event Action OnChanged;

        // ------------------------------------------------------------------ État

        public int DishDay { get; private set; } = -1;
        public int DishIndex { get; private set; }
        public int DishPortions { get; private set; }
        public bool LampsLit { get; private set; }
        public bool FireLit { get; private set; }
        /// <summary>Ce que l'aubergiste vient de raconter (affiché dans l'onglet Rumeurs).</summary>
        public string LastTold { get; private set; } = "";

        private Transform player;
        private bool roofHidden;
        private readonly Dictionary<string, float> rentals = new Dictionary<string, float>();
        private readonly Dictionary<string, int> tipsTold = new Dictionary<string, int>();

        /// <summary>Le plat du jour, s'il a été cuisiné aujourd'hui.</summary>
        public InnDish TodaysDish => DishDay == NPCAgent.Day && dishes.Count > 0 ? dishes[DishIndex % dishes.Count] : null;

        public bool IsOpen => brain == null || brain.ServiceOpen;
        /// <summary>Les villageois peuvent venir s'attabler.</summary>
        public bool WelcomesVillagers => brain == null || brain.TavernOpen;
        public string ClosedReason => brain != null ? brain.ClosedReason : "";
        public string KeeperName => brain != null ? brain.npcName : innName;

        public string Prompt => IsOpen ? $"{innName} (manger, dormir, rumeurs)" : $"{innName} — {ClosedReason}";
        public bool CanInteract => true;

        public bool LowFood => food <= Mathf.CeilToInt(maxFood * 0.2f);
        public Vector3 ShelterSpot => roomSpot;
        /// <summary>Devant la porte, dehors / juste derrière la porte, dedans (on n'entre que par là).</summary>
        public Vector3 DoorOutside => doorOutside;
        public Vector3 DoorInside => doorInside;

        // ================================================================== Mise en place

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            SetLamps(false);
            SetFire(false);
        }

        private void Update()
        {
            if (player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go == null) return;
                player = go.transform;
            }
            bool hide = IsInside(player.position);
            if (hide == roofHidden) return;
            roofHidden = hide;
            foreach (var r in roof)
                if (r != null) r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        /// <summary>Ce point est-il dans la salle de l'auberge ?</summary>
        public bool IsInside(Vector3 position)
        {
            if (building == null) return false;
            Vector3 local = building.InverseTransformPoint(position);
            return Mathf.Abs(local.x) < halfSize.x && Mathf.Abs(local.z) < halfSize.y && local.y > -1f && local.y < 4f;
        }

        // ================================================================== Interaction

        public void Interact(PlayerInteractor player)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"{innName} : {ClosedReason}.", MessageLog.Warning);
                return;
            }
            if (brain != null && brain.Refuses(player))
            {
                brain.Say(InnLines.Refuse());
                MessageLog.Add($"{KeeperName} refuse de vous servir après la bagarre. Revenez plus tard (ou faites-vous pardonner).", MessageLog.Warning);
                return;
            }
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);
            if (brain != null)
            {
                brain.AttendTo(player.transform, 4f);
                CharacterActions.Trigger(brain, ActionType.Greet, player.gameObject);
            }
            if (GameHUD.Instance != null) GameHUD.Instance.OpenInn(this);
        }

        private bool CheckOpen(Component who)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"{innName} : {ClosedReason}.", MessageLog.Warning);
                return false;
            }
            if (brain != null && brain.Refuses(who))
            {
                brain.Say(InnLines.Refuse());
                return false;
            }
            return true;
        }

        private bool Refuse(string text)
        {
            MessageLog.Add(text, MessageLog.Warning);
            if (brain != null) brain.Say(text);
            return false;
        }

        private void Changed() => OnChanged?.Invoke();

        private float Mood(Component who) => brain != null ? brain.PriceFactorFor(who) : 1f;
        private float SellMood(Component who) => brain != null ? brain.SellFactorFor(who) : 1f;
        private static string IdOf(Component who) => NPCAgent.PlayerIdOf(who) ?? "joueur";

        private int Price(int basePrice, Component who) => Mathf.Max(1, Mathf.RoundToInt(basePrice * Mood(who)));

        private bool Pay(Inventory inventory, int price)
        {
            if (inventory.Has(currency, price))
            {
                inventory.Remove(currency, price);
                return true;
            }
            MessageLog.Add("Pas assez d'or.", MessageLog.Warning);
            return false;
        }

        // ================================================================== Manger

        public int MealPrice(Component who) => Price(mealPrice, who);
        public int DishPrice(Component who) => Price(dishPrice, who);

        public string MealProblem() => food <= 0 ? "Le garde-manger est vide... Rapportez-moi de la viande ou des baies !" : null;

        public string DishProblem()
        {
            if (TodaysDish == null) return "Le plat du jour n'est pas encore prêt.";
            if (DishPortions <= 0) return "Plus de plat du jour, tout est parti ! Revenez demain.";
            return null;
        }

        public bool Meal(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            string problem = MealProblem();
            if (problem != null) return Refuse(problem);
            int price = MealPrice(inventory);
            if (!Pay(inventory, price)) return false;

            food--;
            Feed(inventory, mealHunger, mealThirst);
            PlayerBuffs.Of(inventory)?.Add("bien_nourri", wellFedHours);
            Changed();
            MessageLog.Add($"Repas chaud (-{price} or) : vous êtes bien nourri.", MessageLog.Good);
            if (brain != null) brain.OnServed(inventory, "un repas chaud");
            return true;
        }

        public bool Dish(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            string problem = DishProblem();
            if (problem != null) return Refuse(problem);
            int price = DishPrice(inventory);
            if (!Pay(inventory, price)) return false;

            InnDish dish = TodaysDish;
            DishPortions--;
            Feed(inventory, dishHunger, dishThirst);
            var buffs = PlayerBuffs.Of(inventory);
            if (buffs != null)
            {
                buffs.Add("bien_nourri", wellFedHours);
                buffs.Add(dish.buffId, dish.buffHours);
            }
            Changed();
            MessageLog.Add($"{dish.displayName} (-{price} or) : {dish.description}", MessageLog.Good);
            if (brain != null) brain.OnServed(inventory, dish.displayName.ToLower());
            return true;
        }

        private static void Feed(Component who, float hunger, float thirst)
        {
            var survival = who.GetComponentInParent<SurvivalStats>();
            if (survival != null) survival.Eat(hunger, thirst);
            CharacterActions.Trigger(who, ActionType.Eat);
        }

        // ================================================================== Chambres

        public int RoomPrice(Component who) => Price(roomPrice, who);

        public bool HasRoom(Component who) =>
            who != null && rentals.TryGetValue(IdOf(who), out float until) && until > NPCAgent.Now;

        public string RoomUntilText(Component who)
        {
            if (!rentals.TryGetValue(IdOf(who), out float until) || until <= NPCAgent.Now) return "";
            return $"jour {Mathf.FloorToInt(until / 24f) + 1}, {NPCAgent.HourText(until % 24f)}";
        }

        /// <summary>Où ce joueur réapparaît après une mort (sa chambre louée), ou null.</summary>
        public static Vector3? RespawnPointFor(GameObject player)
        {
            if (Instance == null || player == null || !Instance.HasRoom(player.transform)) return null;
            return Instance.roomSpot + Vector3.up * 0.1f;
        }

        public bool RentRoom(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            int price = RoomPrice(inventory);
            if (!Pay(inventory, price)) return false;

            string id = IdOf(inventory);
            float start = rentals.TryGetValue(id, out float until) && until > NPCAgent.Now ? until : NPCAgent.Now;
            rentals[id] = start + roomDays * 24f; // louer encore prolonge la location
            Changed();
            MessageLog.Add($"Chambre louée (-{price} or) jusqu'au {RoomUntilText(inventory)}. Vous y réapparaîtrez si vous mourez.", MessageLog.Good);
            if (brain != null) brain.OnRoomRented(inventory);
            return true;
        }

        public string SleepProblem(Component who)
        {
            if (!HasRoom(who)) return "Il faut d'abord louer une chambre.";
            foreach (var monster in MonsterAI.All)
                if (monster != null && !monster.IsDead && monster.IsInCombat && monster.CurrentTarget == who.gameObject)
                    return "Pas avec un monstre à vos trousses !";
            return null;
        }

        /// <summary>
        /// Dormir dans sa chambre : la nuit passe (jusqu'à 7h), ou une sieste de 3 h le jour.
        /// Le joueur est soigné et reçoit « Reposé ». 🌐 En multijoueur, le temps ne pourra pas sauter : seulement le bonus.
        /// </summary>
        public bool Sleep(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            string problem = SleepProblem(inventory);
            if (problem != null) return Refuse(problem);

            float hour = NPCAgent.Hour;
            int day = NPCAgent.Day;
            bool night = hour >= 18f || hour < 6f;
            int wakeDay = night && hour >= 18f ? day + 1 : day;
            float wakeHour = night ? 7f : hour + 3f;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.SetTime(wakeDay, wakeHour);

            GameObject player = inventory.gameObject;
            var health = player.GetComponent<Health>();
            if (health != null) health.ResetHealth();
            var movement = player.GetComponent<PlayerMovement>();
            if (movement != null) movement.Teleport(roomSpot + Vector3.up * 0.1f);
            PlayerBuffs.Of(inventory)?.Add("repose", night ? restedHours : restedHours * 0.25f);

            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.Open(GameHUD.Panel.None);
                GameHUD.Instance.ShowSleepOverlay(night ? "Vous dormez à poings fermés..." : "Une petite sieste...");
            }
            MessageLog.Add(night ? $"Vous vous réveillez reposé, jour {wakeDay} à 7h00." : "Vous vous réveillez reposé après une sieste.",
                           MessageLog.Good);
            if (brain != null) brain.OnPlayerSlept(inventory, night);
            return true;
        }

        // ================================================================== Provisions

        public string ProvisionProblem(ItemData item)
        {
            if (item == cookedMeat && food <= 0) return "Plus de viande au garde-manger.";
            if (item == waterFlask && flasks <= 0) return "Plus de gourdes remplies. Repassez demain matin.";
            return null;
        }

        public int ProvisionPrice(ItemData item, Component who) =>
            Price(item == cookedMeat ? cookedMeatPrice : flaskPrice, who);

        public bool BuyProvision(ItemData item, Inventory inventory)
        {
            if (inventory == null || item == null || (item != cookedMeat && item != waterFlask) || !CheckOpen(inventory)) return false;
            string problem = ProvisionProblem(item);
            if (problem != null) return Refuse(problem);
            int price = ProvisionPrice(item, inventory);
            if (!Pay(inventory, price)) return false;

            if (inventory.Add(item, 1) > 0)
            {
                inventory.Add(currency, price); // remboursement
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            if (item == cookedMeat) food--;
            else flasks--;
            Changed();
            MessageLog.Add($"Acheté à l'auberge : {item.displayName} (-{price} or)", MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, inventory.gameObject, item);
            return true;
        }

        // ================================================================== Racheter de quoi cuisiner

        public bool Buys(ItemData item) => item != null && FoodValue(item) > 0;

        private int FoodValue(ItemData item) =>
            item == null ? 0 : item == rawMeat ? foodPerMeat : item == berries ? foodPerBerries : item == vegetables ? foodPerVegetables
            : item == eggs ? foodPerEgg : item == milk ? foodPerMilk : 0;

        public int FoodPrice(ItemData item, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, item.value) * Mathf.Lerp(1.6f, 0.7f, food / (float)maxFood) *
                                          SellMood(who) * PlayerRace.Of(who).sellPrice));

        public bool SellFood(ItemData item, Inventory inventory)
        {
            if (inventory == null || !Buys(item) || !CheckOpen(inventory)) return false;
            if (food >= maxFood) return Refuse("Mon garde-manger est plein, merci !");
            if (!inventory.Has(item, 1)) return false;

            int price = FoodPrice(item, inventory); // calculé AVANT de remplir le garde-manger
            inventory.Remove(item, 1);
            inventory.Add(currency, price);
            food = Mathf.Min(maxFood, food + FoodValue(item));
            Changed();
            MessageLog.Add($"Vendu à l'auberge : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, inventory.gameObject, item);
            if (brain != null) brain.OnFoodBought(inventory, item);
            return true;
        }

        /// <summary>Range ce qui a été rapporté de voyage. Retourne le nombre d'objets vraiment rangés.</summary>
        public int AddSupplies(ItemData item, int amount)
        {
            int per = FoodValue(item);
            if (per <= 0 || amount <= 0) return 0;
            int stored = 0;
            while (stored < amount && food < maxFood)
            {
                food = Mathf.Min(maxFood, food + per);
                stored++;
            }
            Changed();
            return stored;
        }

        // ================================================================== Rumeurs

        public int TipPrice(Component who)
        {
            // Un habitué a droit aux indices gratuitement.
            if (brain != null && brain.TrustOf(who) >= 0.35f) return 0;
            return Price(tipPrice, who);
        }

        public bool News(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            LastTold = brain != null ? InnLines.VillageNews(brain) : InnLines.VillageNews(null);
            if (brain != null) brain.Say(LastTold, 7f);
            Changed();
            return true;
        }

        public bool Tip(Inventory inventory)
        {
            if (inventory == null || !CheckOpen(inventory)) return false;
            int price = TipPrice(inventory);
            if (price > 0 && !Pay(inventory, price)) return false;

            // Chaque joueur entend les indices dans l'ordre (il ne réentend les premiers qu'après les avoir tous eus).
            string id = IdOf(inventory);
            tipsTold.TryGetValue(id, out int index);
            LastTold = InnLines.Tip(index);
            tipsTold[id] = index + 1;

            if (brain != null)
            {
                brain.AttendTo(inventory.transform, 4f);
                brain.Say(LastTold, 8f);
            }
            MessageLog.Add($"Indice{(price > 0 ? $" (-{price} or)" : " (offert)")} : {LastTold}", new Color(0.85f, 0.8f, 1f));
            Changed();
            return true;
        }

        // ================================================================== Tables (villageois)

        private InnSeat SeatOf(NPCAgent who) => seats.Find(s => s.occupant == who && who != null);

        /// <summary>Réserve une place libre (ou rend celle qu'il a déjà).</summary>
        public bool TryTakeSeat(NPCAgent who, out Vector3 spot, out Vector3 lookAt)
        {
            InnSeat seat = SeatOf(who) ?? seats.Find(s => s.occupant == null);
            spot = seat != null ? seat.spot : Vector3.zero;
            lookAt = seat != null ? seat.lookAt : Vector3.zero;
            if (seat == null) return false;
            seat.occupant = who;
            return true;
        }

        public void LeaveSeat(NPCAgent who)
        {
            foreach (var seat in seats)
            {
                if (seat.occupant != who) continue;
                seat.occupant = null;
                seat.wantsService = false;
            }
        }

        /// <summary>S'installer à sa place, commander et attendre d'être servi (25 s au plus).</summary>
        public IEnumerator SitAndOrder(NPCAgent who, string note, bool meal = true)
        {
            InnSeat seat = SeatOf(who);
            if (seat == null) yield break;
            who.Note = "va à l'auberge";
            yield return who.WalkTo(seat.spot, false, 0.3f);
            who.FacingPoint = seat.lookAt;
            yield return who.Do(ActionType.Sit);
            who.Note = note + " (attend d'être servi)";
            CallForService(who, meal);
            float end = Time.time + 25f;
            while (seat.wantsService && seat.occupant == who && Time.time < end) yield return null;
            seat.wantsService = false;
            who.Note = note;
        }

        public void CallForService(NPCAgent who, bool meal = false)
        {
            InnSeat seat = SeatOf(who);
            if (seat == null) return;
            seat.wantsService = true;
            seat.ordersMeal = meal;
        }

        /// <summary>La prochaine table qui attend l'aubergiste.</summary>
        public InnSeat NextServiceRequest() => seats.Find(s => s.wantsService && s.occupant != null);

        /// <summary>L'aubergiste a servi cette table (un repas prend une portion au garde-manger).</summary>
        public void Served(InnSeat seat)
        {
            if (seat == null) return;
            if (seat.ordersMeal && food > 0) food--;
            seat.wantsService = false;
            Changed();
        }

        /// <summary>Un autre villageois attablé (pour discuter), ou null.</summary>
        public NPCAgent SeatNeighbour(NPCAgent who)
        {
            foreach (var seat in seats)
                if (seat.occupant != null && seat.occupant != who && !seat.occupant.Hidden) return seat.occupant;
            return null;
        }

        public void ClearSeats()
        {
            foreach (var seat in seats)
            {
                seat.occupant = null;
                seat.wantsService = false;
            }
        }

        // ================================================================== Cuisine et ambiance

        /// <summary>Le matin : la marmite du plat du jour (prend des portions au garde-manger).</summary>
        public InnDish CookDishOfTheDay()
        {
            if (dishes.Count == 0) return null;
            DishDay = NPCAgent.Day;
            DishIndex = NPCAgent.Day % dishes.Count;
            DishPortions = Mathf.Min(dishPortionsPerDay, food);
            food -= DishPortions;
            Changed();
            return TodaysDish;
        }

        /// <summary>Le matin : les gourdes sont remplies au puits.</summary>
        public void RefillFlasks()
        {
            flasks = maxFlasks;
            Changed();
        }

        public void SetLamps(bool on)
        {
            LampsLit = on;
            foreach (var lamp in lamps)
            {
                if (lamp == null) continue;
                lamp.enabled = on;
                lamp.intensity = lampLumens;
            }
        }

        public void SetFire(bool on)
        {
            FireLit = on;
            if (hearthEmbers != null)
                Visuals.SetColor(hearthEmbers, on ? new Color(1f, 0.45f, 0.1f) : new Color(0.16f, 0.13f, 0.11f));
            if (hearthLight != null)
            {
                hearthLight.enabled = on;
                hearthLight.intensity = hearthLumens;
            }
        }

        // ================================================================== Sauvegarde

        public void Capture(NPCSave save)
        {
            save.food = food;
            save.flasks = flasks;
            save.dishDay = DishDay;
            save.dishIndex = DishIndex;
            save.dishPortions = DishPortions;
            save.rentals.Clear();
            foreach (var pair in rentals)
                if (pair.Value > NPCAgent.Now) save.rentals.Add(new RentalSave { playerId = pair.Key, until = pair.Value });
        }

        public void Restore(NPCSave save)
        {
            if (save.food >= 0)
            {
                food = Mathf.Clamp(save.food, 0, maxFood);
                flasks = Mathf.Clamp(save.flasks, 0, maxFlasks);
                DishDay = save.dishDay;
                DishIndex = save.dishIndex;
                DishPortions = Mathf.Max(0, save.dishPortions);
            }
            rentals.Clear();
            if (save.rentals != null)
                foreach (var r in save.rentals)
                    if (!string.IsNullOrEmpty(r.playerId)) rentals[r.playerId] = r.until;
            ClearSeats();
            SetLamps(false);
            SetFire(false);
            Changed();
        }
    }
}
