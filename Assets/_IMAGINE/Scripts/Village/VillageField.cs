using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le champ du fermier (Hugo) : des parcelles qui passent par quatre étapes.
    ///
    ///   En friche → labourée (houe) → semée (graines) → mûre (après ~1,5 jour, plus vite si on l'arrose).
    ///
    /// La récolte remplit le PANIER du fermier ; il livre le panier à l'auberge (le garde-manger de Gaspard).
    /// Les poules du champ (FarmAnimal) vivent autour du poulailler.
    ///
    /// Un joueur peut récolter une parcelle mûre [E] :
    ///   - si le fermier travaille au champ, c'est un COUP DE MAIN : la récolte va dans son panier et il paie ;
    ///   - sinon, c'est un VOL : le joueur garde les légumes... et si quelqu'un le voit, tout le village le saura.
    /// </summary>
    public class VillageField : MonoBehaviour
    {
        public static VillageField Instance { get; private set; }

        [Header("Récolte")]
        public ItemData produce;
        public ItemData currency;
        [Tooltip("Légumes par parcelle récoltée.")]
        public int yieldPerPlot = 3;
        [Tooltip("Heures de JEU pour qu'une parcelle semée et arrosée soit mûre.")]
        public float growHours = 36f;
        [Tooltip("Sans arrosage depuis plus d'un jour, la pousse ralentit (× ce facteur).")]
        [Range(0.2f, 1f)] public float dryGrowthFactor = 0.5f;
        [Tooltip("Ce que le fermier paie pour une parcelle récoltée à sa place.")]
        public int helpPay = 3;
        public int maxBasket = 24;

        [Header("Lieux")]
        public List<FieldPlot> plots = new List<FieldPlot>();
        [Tooltip("Devant le poulailler (où il jette le grain).")]
        public Vector3 coopSpot;
        public List<FarmAnimal> chickens = new List<FarmAnimal>();
        [Tooltip("La vache du fermier (traite chaque matin).")]
        public FarmAnimal cow;
        [Tooltip("Les œufs visibles dans le nid du poulailler.")]
        public List<GameObject> nestVisuals = new List<GameObject>();

        [Header("Œufs et lait")]
        public ItemData eggItem;
        public ItemData milkItem;
        [Tooltip("Prix d'un œuf vendu par le fermier à un joueur.")]
        public int eggPrice = 3;
        public int maxNestEggs = 10;
        [Tooltip("Lait par traite (une par jour).")]
        public int milkPerMilking = 4;
        public int maxMilk = 8;
        [Tooltip("Le panier posé au bord du champ (visible quand il contient des légumes).")]
        public GameObject basketVisual;

        /// <summary>Le fermier (null = champ abandonné).</summary>
        [NonSerialized] public CommonerBrain farmer;

        /// <summary>Légumes récoltés, pas encore livrés.</summary>
        public int Basket { get; private set; }
        /// <summary>Parcelles pillées pendant que personne ne regardait (le fermier s'en aperçoit au matin).</summary>
        public int StolenUnseen { get; set; }
        /// <summary>Œufs pondus, encore dans le nid (le fermier les ramasse le matin ; un joueur peut les acheter... ou les prendre).</summary>
        public int NestEggs { get; private set; }
        /// <summary>Œufs ramassés et lait trait : livrés à l'auberge avec les légumes.</summary>
        public int Eggs { get; set; }
        public int Milk { get; set; }
        public int MilkedDay { get; set; } = -1;

        public Vector3 Center => transform.position;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            RefreshBasket();
            RefreshNest();
        }

        // ================================================================== Le nid du poulailler

        public void AddNestEgg()
        {
            NestEggs = Mathf.Min(maxNestEggs, NestEggs + 1);
            RefreshNest();
        }

        /// <summary>Vide le nid (le fermier ramasse, ou un joueur prend). Retourne le nombre d'œufs.</summary>
        public int TakeNestEggs(int max = int.MaxValue)
        {
            int taken = Mathf.Clamp(max, 0, NestEggs);
            NestEggs -= taken;
            RefreshNest();
            return taken;
        }

        private void RefreshNest()
        {
            for (int i = 0; i < nestVisuals.Count; i++)
                if (nestVisuals[i] != null) nestVisuals[i].SetActive(i < NestEggs);
        }

        /// <summary>
        /// Un villageois éveillé, assez près pour voir un voleur (le fermier d'abord : il surveille son bien de plus loin).
        /// Null = personne n'a rien vu.
        /// </summary>
        public static VillagerBrain FindWitness(Vector3 where, VillagerBrain owner)
        {
            VillagerBrain best = null;
            float bestDistance = 18f;
            foreach (var npc in NPCAgent.All)
            {
                if (!(npc is VillagerBrain v) || v.Hidden || v.Sleeping) continue;
                float d = NPCAgent.FlatDistance(v.transform.position, where);
                if (v == owner) d -= 6f;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = v;
                }
            }
            return best;
        }

        // ================================================================== Panier

        public void AddToBasket(int amount)
        {
            Basket = Mathf.Clamp(Basket + amount, 0, maxBasket);
            RefreshBasket();
        }

        public int TakeBasket()
        {
            int all = Basket;
            Basket = 0;
            RefreshBasket();
            return all;
        }

        public void SetBasket(int amount)
        {
            Basket = Mathf.Clamp(amount, 0, maxBasket);
            RefreshBasket();
        }

        private void RefreshBasket()
        {
            if (basketVisual != null) basketVisual.SetActive(Basket > 0);
        }

        // ================================================================== Ce qu'il y a à faire

        public enum Task { None, Harvest, Plow, Sow, Water }

        /// <summary>La prochaine parcelle à travailler (la récolte d'abord, puis labourer, semer, arroser).</summary>
        public FieldPlot NextTask(out Task task, Vector3 from)
        {
            foreach (var t in new[] { Task.Harvest, Task.Plow, Task.Sow, Task.Water })
            {
                FieldPlot best = null;
                float bestDistance = float.MaxValue;
                foreach (var plot in plots)
                {
                    if (plot == null || plot.TaskFor() != t) continue;
                    float d = NPCAgent.FlatDistance(from, plot.WorkSpot);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = plot;
                    }
                }
                if (best != null)
                {
                    task = t;
                    return best;
                }
            }
            task = Task.None;
            return null;
        }

        public int RipeCount()
        {
            int n = 0;
            foreach (var plot in plots)
                if (plot != null && plot.CurrentStage == FieldPlot.Stage.Ripe) n++;
            return n;
        }

        // ================================================================== Les poules

        /// <summary>Le fermier jette du grain : les poules accourent.</summary>
        public void CallChickens(Vector3 where)
        {
            foreach (var chicken in chickens)
                if (chicken != null) chicken.ComeTo(where, 25f);
        }

        // ================================================================== Sauvegarde (par le fermier)

        public void Capture(List<string> notes)
        {
            notes.Add($"panier:{Basket}");
            notes.Add($"pille:{StolenUnseen}");
            notes.Add($"ferme:{NestEggs}:{Eggs}:{Milk}:{MilkedDay}");
            for (int i = 0; i < plots.Count; i++)
            {
                FieldPlot p = plots[i];
                if (p == null) continue;
                notes.Add(FormattableString.Invariant($"parcelle:{i}:{(int)p.CurrentStage}:{p.Progress:0.###}:{p.WateredDay}"));
            }
        }

        public void Restore(List<string> notes)
        {
            foreach (var note in notes)
            {
                string[] parts = note.Split(':');
                if (parts[0] == "panier" && parts.Length > 1 && int.TryParse(parts[1], out int basket)) SetBasket(basket);
                else if (parts[0] == "pille" && parts.Length > 1 && int.TryParse(parts[1], out int stolen)) StolenUnseen = stolen;
                else if (parts[0] == "ferme" && parts.Length > 4)
                {
                    int.TryParse(parts[1], out int nest);
                    int.TryParse(parts[2], out int eggs);
                    int.TryParse(parts[3], out int milk);
                    int.TryParse(parts[4], out int milked);
                    NestEggs = Mathf.Clamp(nest, 0, maxNestEggs);
                    Eggs = Mathf.Max(0, eggs);
                    Milk = Mathf.Clamp(milk, 0, maxMilk);
                    MilkedDay = milked;
                    RefreshNest();
                }
                else if (parts[0] == "parcelle" && parts.Length > 4 &&
                         int.TryParse(parts[1], out int index) && index >= 0 && index < plots.Count && plots[index] != null &&
                         int.TryParse(parts[2], out int stage) &&
                         float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float progress) &&
                         int.TryParse(parts[4], out int watered))
                    plots[index].Restore((FieldPlot.Stage)Mathf.Clamp(stage, 0, 3), progress, watered);
            }
        }
    }

    /// <summary>Une parcelle du champ (voir VillageField). Se récolte [E] quand elle est mûre.</summary>
    public class FieldPlot : MonoBehaviour, IInteractable
    {
        public enum Stage { Fallow, Plowed, Sown, Ripe }

        public VillageField field;
        [Tooltip("La terre (sa couleur change : friche, labourée, semée).")]
        public Renderer soil;
        [Tooltip("Les plants (ils grandissent avec la pousse).")]
        public List<Transform> sprouts = new List<Transform>();
        [Tooltip("Les légumes visibles (seulement quand la parcelle est mûre).")]
        public List<GameObject> crops = new List<GameObject>();

        public Color fallowColor = new Color(0.42f, 0.4f, 0.24f);
        public Color plowedColor = new Color(0.3f, 0.21f, 0.13f);
        public Color sownColor = new Color(0.27f, 0.19f, 0.12f);

        public Stage CurrentStage { get; private set; } = Stage.Fallow;
        /// <summary>Pousse, de 0 (semée) à 1 (mûre).</summary>
        public float Progress { get; private set; }
        public int WateredDay { get; private set; } = -99;

        /// <summary>Où se place le fermier pour la travailler (au bord, côté allée).</summary>
        public Vector3 WorkSpot => transform.TransformPoint(new Vector3(0f, 0f, -1.9f));
        public Vector3 LookAt => transform.position + Vector3.up * 0.3f;

        private float lastNow = -1f, nextVisual;
        private Vector3[] sproutScales;

        private void Start()
        {
            sproutScales = new Vector3[sprouts.Count];
            for (int i = 0; i < sprouts.Count; i++) sproutScales[i] = sprouts[i] != null ? sprouts[i].localScale : Vector3.one;
            lastNow = NPCAgent.Now;
            Refresh();
        }

        private void Update()
        {
            float now = NPCAgent.Now;
            float hours = Mathf.Clamp(now - lastNow, 0f, 1f);
            lastNow = now;

            if (CurrentStage == Stage.Sown && field != null && field.growHours > 0f)
            {
                bool watered = NPCAgent.Day - WateredDay <= 1;
                Progress = Mathf.Clamp01(Progress + hours / field.growHours * (watered ? 1f : field.dryGrowthFactor));
                if (Progress >= 1f) CurrentStage = Stage.Ripe;
            }
            if (Time.time >= nextVisual)
            {
                nextVisual = Time.time + 1f;
                Refresh();
            }
        }

        public VillageField.Task TaskFor()
        {
            switch (CurrentStage)
            {
                case Stage.Ripe: return VillageField.Task.Harvest;
                case Stage.Fallow: return VillageField.Task.Plow;
                case Stage.Plowed: return VillageField.Task.Sow;
                case Stage.Sown: return WateredDay == NPCAgent.Day ? VillageField.Task.None : VillageField.Task.Water;
            }
            return VillageField.Task.None;
        }

        // ================================================================== Travaux (par le fermier)

        public void Plow()
        {
            if (CurrentStage != Stage.Fallow) return;
            CurrentStage = Stage.Plowed;
            Refresh();
        }

        public void Sow()
        {
            if (CurrentStage != Stage.Plowed) return;
            CurrentStage = Stage.Sown;
            Progress = 0f;
            Refresh();
        }

        public void WaterIt()
        {
            WateredDay = NPCAgent.Day;
            Refresh();
        }

        /// <summary>Récolte : la parcelle retourne en friche. Retourne le nombre de légumes.</summary>
        public int Harvest()
        {
            if (CurrentStage != Stage.Ripe) return 0;
            CurrentStage = Stage.Fallow;
            Progress = 0f;
            Refresh();
            return field != null ? field.yieldPerPlot : 3;
        }

        public void Restore(Stage stage, float progress, int wateredDay)
        {
            CurrentStage = stage;
            Progress = Mathf.Clamp01(progress);
            WateredDay = wateredDay;
            lastNow = NPCAgent.Now;
            Refresh();
        }

        private void Refresh()
        {
            if (soil != null)
            {
                Color c = CurrentStage == Stage.Fallow ? fallowColor : CurrentStage == Stage.Plowed ? plowedColor : sownColor;
                if (CurrentStage == Stage.Sown && WateredDay == NPCAgent.Day) c *= 0.8f; // terre humide, plus sombre
                c.a = 1f;
                Visuals.SetColor(soil, c);
            }

            bool growing = CurrentStage == Stage.Sown || CurrentStage == Stage.Ripe;
            float size = CurrentStage == Stage.Ripe ? 1f : Mathf.Lerp(0.15f, 0.85f, Progress);
            for (int i = 0; i < sprouts.Count; i++)
            {
                if (sprouts[i] == null) continue;
                sprouts[i].gameObject.SetActive(growing);
                if (sproutScales != null && i < sproutScales.Length) sprouts[i].localScale = sproutScales[i] * size;
            }
            foreach (var crop in crops)
                if (crop != null) crop.SetActive(CurrentStage == Stage.Ripe);
        }

        // ================================================================== Un joueur récolte [E]

        public string Prompt
        {
            get
            {
                CommonerBrain farmer = field != null ? field.farmer : null;
                if (farmer != null && farmer.WatchesField)
                    return $"Aider {farmer.npcName} : récolter la parcelle (+{field.helpPay} or)";
                return farmer != null ? $"Cueillir les légumes (le champ de {farmer.npcName}...)" : "Cueillir les légumes";
            }
        }

        public bool CanInteract => CurrentStage == Stage.Ripe;

        public void Interact(PlayerInteractor player)
        {
            if (CurrentStage != Stage.Ripe || player == null) return;
            ItemData produce = field != null ? field.produce : null;
            CharacterActions.Trigger(player, ActionType.Harvest, gameObject, produce);
            CommonerBrain farmer = field != null ? field.farmer : null;

            if (farmer != null && farmer.WatchesField)
            {
                // Un coup de main : les légumes vont dans son panier, il paie le travail.
                int amount = Harvest();
                field.AddToBasket(amount);
                farmer.OnPlayerHelped(player, amount);
                return;
            }

            // Personne ne l'a autorisé : c'est un vol.
            int stolen = Harvest();
            var inventory = player.GetComponent<Inventory>();
            if (produce != null && stolen > 0)
            {
                int left = inventory != null ? inventory.Add(produce, stolen) : stolen;
                if (left > 0) WorldItem.Spawn(produce, left, player.transform.position + Vector3.up * 0.5f);
            }

            VillagerBrain witness = VillageField.FindWitness(player.transform.position, farmer);
            if (witness != null) CommonerBrain.OnFieldTheft(player.gameObject, witness, farmer, "des légumes dans le champ");
            else if (field != null) field.StolenUnseen++;
            if (witness == null)
                MessageLog.Add($"Vous avez pris {stolen} {produce?.displayName ?? "légumes"}. Personne ne vous a vu... cette fois.", MessageLog.Warning);
        }
    }

    /// <summary>
    /// Le nid du poulailler [E] : le fermier est là → on lui ACHÈTE les œufs ; il n'est pas là → on les PREND (un vol).
    /// </summary>
    public class ChickenCoop : MonoBehaviour, IInteractable
    {
        public VillageField field;

        private CommonerBrain Farmer => field != null ? field.farmer : null;

        /// <summary>Le fermier est éveillé et assez près pour vendre ses œufs.</summary>
        private bool FarmerHere =>
            Farmer != null && !Farmer.Hidden && !Farmer.Sleeping && !Farmer.Injured &&
            NPCAgent.FlatDistance(Farmer.transform.position, transform.position) < 25f;

        public bool CanInteract => field != null && field.NestEggs > 0;

        public string Prompt
        {
            get
            {
                if (field == null) return "Poulailler";
                string owner = Farmer != null ? Farmer.npcName : "du fermier";
                return FarmerHere ? $"Acheter les œufs à {owner} ({field.NestEggs}, {field.eggPrice} or pièce)"
                                  : $"Prendre les œufs ({field.NestEggs}) — le poulailler de {owner}...";
            }
        }

        public void Interact(PlayerInteractor player)
        {
            if (player == null || !CanInteract) return;
            var inventory = player.GetComponent<Inventory>();
            if (inventory == null || field.eggItem == null) return;
            CharacterActions.Trigger(player, ActionType.CollectEggs, gameObject, field.eggItem);

            if (FarmerHere)
            {
                // Un achat : autant d'œufs que la bourse le permet.
                ItemData gold = field.currency;
                int affordable = gold != null ? inventory.Count(gold) / Mathf.Max(1, field.eggPrice) : field.NestEggs;
                int amount = Mathf.Min(field.NestEggs, affordable);
                if (amount <= 0)
                {
                    MessageLog.Add($"Pas assez d'or : un œuf coûte {field.eggPrice} or.", MessageLog.Warning);
                    return;
                }
                int price = amount * field.eggPrice;
                if (gold != null) inventory.Remove(gold, price);
                field.TakeNestEggs(amount);
                int left = inventory.Add(field.eggItem, amount);
                if (left > 0) WorldItem.Spawn(field.eggItem, left, player.transform.position + Vector3.up * 0.5f);
                Farmer.AddTrust(player, 0.02f);
                Farmer.SayIfPlayerNear(AnimalLines.EggsSold(PlayerIdentity.NameOf(player.gameObject), amount, price), 25f);
                MessageLog.Add($"Vous achetez {amount} œufs à {Farmer.npcName} : -{price} or.", MessageLog.Good);
                return;
            }

            // Personne pour les vendre : c'est un vol.
            int stolen = field.TakeNestEggs();
            int rest = inventory.Add(field.eggItem, stolen);
            if (rest > 0) WorldItem.Spawn(field.eggItem, rest, player.transform.position + Vector3.up * 0.5f);
            VillagerBrain witness = VillageField.FindWitness(player.transform.position, Farmer);
            if (witness != null) CommonerBrain.OnFieldTheft(player.gameObject, witness, Farmer, "des œufs dans le poulailler");
            else
            {
                field.StolenUnseen++;
                MessageLog.Add($"Vous avez pris {stolen} œufs. Personne ne vous a vu... cette fois.", MessageLog.Warning);
            }
        }
    }
}
