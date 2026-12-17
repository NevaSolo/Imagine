using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Une plante à cueillir [E] : feuille d'argent, racine amère, fleur de lune...
    /// Elle repousse après un certain nombre d'heures de JEU.
    ///
    ///   nightOnly : la fleur ne s'ouvre que la nuit (elle brille alors doucement).
    ///   owner     : la plante pousse dans le jardin d'un herboriste. La cueillir sous ses yeux le fâche !
    ///
    /// Les PNJ (l'herboriste) cueillent aussi : voir PickBy.
    /// </summary>
    public class HerbPlant : MonoBehaviour, IInteractable
    {
        public static readonly List<HerbPlant> All = new List<HerbPlant>();

        public ItemData herb;
        public int minAmount = 1;
        public int maxAmount = 2;
        [Tooltip("Heures de JEU avant de repousser.")]
        public float regrowHours = 6f;
        [Tooltip("Ne s'ouvre que la nuit (fleur de lune).")]
        public bool nightOnly;
        [Tooltip("Ce qui disparaît une fois cueilli (feuilles, fleur).")]
        public GameObject[] visuals;
        [Tooltip("Lueur de la fleur, la nuit (optionnelle).")]
        public Light glow;

        /// <summary>L'herboriste à qui appartient ce jardin (null = plante sauvage).</summary>
        [NonSerialized] public HerbalistBrain owner;

        public event Action OnPicked;

        private float readyAt = -1f;
        private bool shown = true;
        private float nextRefresh;

        /// <summary>A-t-elle repoussé ?</summary>
        public bool Ripe => NPCAgent.Now >= readyAt;
        /// <summary>Ouverte (une fleur de lune est fermée le jour).</summary>
        public bool IsOpen => !nightOnly || DayNightCycle.IsNight;
        public bool CanPick => herb != null && Ripe && IsOpen;
        public bool InGarden => owner != null;

        /// <summary>La pleine lune : une nuit sur quatre (la nuit commence le soir d'un jour pair...). L'herboriste sort cueillir.</summary>
        public static bool FullMoonTonight
        {
            get
            {
                int night = NPCAgent.Hour >= 12f ? NPCAgent.Day : NPCAgent.Day - 1;
                return night % 4 == 0;
            }
        }

        public string Prompt
        {
            get
            {
                string name = herb != null ? herb.displayName : "Plante";
                if (!Ripe) return $"{name} (repousse)";
                if (!IsOpen) return $"{name} (fermée : elle ne s'ouvre que la nuit)";
                return InGarden ? $"Cueillir : {name} (jardin de {owner.npcName})" : $"Cueillir : {name}";
            }
        }

        public bool CanInteract => herb != null && CanPick;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start() => Refresh(true);

        private void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.5f;
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            bool show = CanPick;
            if (!force && show == shown) return;
            shown = show;
            if (visuals != null)
                foreach (var v in visuals)
                    if (v != null) v.SetActive(show);
            if (glow != null) glow.enabled = show && nightOnly;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanPick) return;
            int amount = UnityEngine.Random.Range(minAmount, maxAmount + 1);
            amount = RaceInstinct.Scale(amount, PlayerRace.Of(player).berryYield); // les Elfes cueillent davantage
            int left = player.Inventory.Add(herb, amount);
            if (amount - left > 0) MessageLog.Add($"+{amount - left} {herb.displayName}", MessageLog.Good);
            if (left > 0) MessageLog.Add("Inventaire plein !", MessageLog.Bad);
            if (left >= amount) return;
            CharacterActions.Trigger(player, ActionType.Harvest, gameObject, herb);
            Pick();
            if (owner != null) owner.OnGardenPicked(player);
        }

        /// <summary>Un PNJ cueille la plante. Retourne la quantité cueillie (0 si elle n'est pas prête).</summary>
        public int PickBy(NPCAgent who)
        {
            if (!CanPick) return 0;
            int amount = UnityEngine.Random.Range(minAmount, maxAmount + 1);
            Pick();
            return amount;
        }

        private void Pick()
        {
            readyAt = NPCAgent.Now + regrowHours;
            Refresh(true);
            OnPicked?.Invoke();
        }

        /// <summary>La plante cueillissable la plus proche de ce point (de ce type, dans ce rayon), ou null.</summary>
        public static HerbPlant Nearest(Vector3 from, float radius, ItemData herb = null, bool wildOnly = true)
        {
            HerbPlant best = null;
            float bestDist = radius;
            foreach (var p in All)
            {
                if (p == null || !p.CanPick || (herb != null && p.herb != herb) || (wildOnly && p.InGarden)) continue;
                float d = NPCAgent.FlatDistance(from, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }
    }
}
