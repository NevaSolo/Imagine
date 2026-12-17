using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le tas de bois du bûcheron (Brann), à côté de sa maison.
    ///
    ///   Il le remplit en coupant du bois à l'orée de la forêt ;
    ///   il en livre à la forge de Tora quand elle manque de combustible ;
    ///   chaque soir, il porte des bûches au feu de camp (sans lui, le feu du soir est maigre).
    ///
    /// Un joueur peut y VENDRE son bois [E] : Brann laisse quelques pièces dans la boîte en fer du tas.
    /// </summary>
    public class Woodpile : MonoBehaviour, IInteractable
    {
        public static Woodpile Instance { get; private set; }

        public ItemData wood;
        public ItemData currency;
        public int logs = 8;
        public int maxLogs = 20;
        [Tooltip("Ce que Brann paie pour une bûche apportée par un joueur.")]
        public int pricePerLog = 2;
        [Tooltip("Bûches portées au feu de camp chaque soir.")]
        public int campfireLogs = 2;
        [Tooltip("Les bûches visibles (une par tranche du tas).")]
        public List<GameObject> logVisuals = new List<GameObject>();

        [NonSerialized] public CommonerBrain woodcutter;

        /// <summary>Le dernier jour où le feu de camp a reçu ses bûches.</summary>
        public int CampfireFedDay { get; set; } = -1;
        public bool CampfireFedToday => CampfireFedDay == NPCAgent.Day;
        public bool Full => logs >= maxLogs;
        public float Fill => maxLogs > 0 ? logs / (float)maxLogs : 0f;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Start() => Refresh();

        public int Add(int amount)
        {
            int added = Mathf.Clamp(amount, 0, maxLogs - logs);
            logs += added;
            Refresh();
            return added;
        }

        public int Take(int amount)
        {
            int taken = Mathf.Clamp(amount, 0, logs);
            logs -= taken;
            Refresh();
            return taken;
        }

        public void SetLogs(int amount)
        {
            logs = Mathf.Clamp(amount, 0, maxLogs);
            Refresh();
        }

        private void Refresh()
        {
            int visible = logVisuals.Count == 0 ? 0 : Mathf.CeilToInt(Fill * logVisuals.Count);
            for (int i = 0; i < logVisuals.Count; i++)
                if (logVisuals[i] != null) logVisuals[i].SetActive(i < visible);
        }

        // ================================================================== Un joueur vend son bois [E]

        private string Owner => woodcutter != null ? woodcutter.npcName : "le bûcheron";

        public string Prompt =>
            Full ? $"Tas de bois de {Owner} ({logs}/{maxLogs}) — plein"
                 : $"Tas de bois de {Owner} ({logs}/{maxLogs}) — vendre votre bois ({pricePerLog} or la bûche)";

        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            var inventory = player != null ? player.GetComponent<Inventory>() : null;
            if (inventory == null || wood == null) return;
            if (Full)
            {
                MessageLog.Add($"Le tas de bois de {Owner} est plein.", MessageLog.Warning);
                return;
            }
            int have = inventory.Count(wood);
            if (have <= 0)
            {
                MessageLog.Add($"Vous n'avez pas de bois. {Owner} rachète chaque bûche {pricePerLog} or.", MessageLog.Warning);
                return;
            }

            int amount = Mathf.Min(have, maxLogs - logs);
            inventory.Remove(wood, amount);
            Add(amount);
            int pay = amount * pricePerLog;
            if (currency != null && pay > 0)
            {
                int left = inventory.Add(currency, pay);
                if (left > 0) WorldItem.Spawn(currency, left, player.transform.position + Vector3.up * 0.5f);
            }
            CharacterActions.Trigger(player, ActionType.CarryLoad, gameObject, wood);
            MessageLog.Add($"Vous déposez {amount} bois sur le tas de {Owner} : +{pay} or.", MessageLog.Good);
            if (woodcutter != null) woodcutter.OnWoodBrought(player, amount);
        }
    }
}
