using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// ÉVÉNEMENT UNIQUE : la seule façon de faire apparaître un monstre unique.
    ///
    /// Deux déclencheurs possibles :
    ///   • Night    : certaines nuits seulement (à partir du jour X, avec une probabilité par nuit),
    ///                le monstre apparaît à un endroit choisi au hasard parmi plusieurs.
    ///                Au lever du soleil, s'il n'est pas en combat, il s'évanouit... jusqu'à une autre nuit.
    ///   • Offering : un autel caché ; il faut apporter une offrande (objets rares) et appuyer sur [E].
    ///
    /// Dès que le monstre unique est vaincu, l'événement s'éteint pour toujours.
    /// </summary>
    public class UniqueMonsterEvent : MonoBehaviour, IInteractable
    {
        public enum Trigger { Night, Offering }

        [Header("Monstre")]
        [Tooltip("Doit être identique au uniqueId du UniqueMonster.")]
        public string uniqueMonsterId;
        [Tooltip("Modèle du monstre (prefab, ou objet désactivé dans la scène).")]
        public GameObject monsterTemplate;
        [Tooltip("Endroits possibles d'apparition (un est tiré au hasard).")]
        public List<Vector3> spawnPositions = new List<Vector3>();
        public Trigger trigger = Trigger.Night;
        [Tooltip("Message (indice) affiché quand le monstre apparaît.")]
        [TextArea] public string appearMessage = "Une présence terrifiante s'éveille...";

        [Header("Déclencheur : nuit")]
        public int firstDay = 2;
        [Range(0f, 1f)] public float chancePerNight = 0.35f;
        public string dawnMessage = "La créature s'évanouit avec l'aube...";
        [Tooltip("Durée (s) de l'animation de disparition à l'aube avant que le monstre soit retiré. 0 = immédiat.")]
        [Min(0)] public float despawnDelay = 0f;

        [Header("Déclencheur : offrande")]
        public string altarName = "Autel ancien";
        public List<ItemAmount> offering = new List<ItemAmount>();

        private GameObject current;
        private int lastRolledNight = -1;

        private bool Finished => WorldState.IsMonsterDefeated(uniqueMonsterId);

        // ------------------------------------------------------------------ Déclencheur : nuit

        private void Update()
        {
            if (trigger != Trigger.Night || Finished || DayNightCycle.Instance == null) return;

            var cycle = DayNightCycle.Instance;
            // Une nuit commence le soir du jour N et finit le matin du jour N+1 : on lui donne le numéro N.
            int nightNumber = cycle.Hour >= 12f ? cycle.Day : cycle.Day - 1;

            if (DayNightCycle.IsNight)
            {
                if (current == null && lastRolledNight != nightNumber)
                {
                    lastRolledNight = nightNumber; // un seul tirage par nuit
                    if (nightNumber >= firstDay && Random.value <= chancePerNight) Spawn();
                }
            }
            else if (current != null)
            {
                var ai = current.GetComponent<MonsterAI>();
                if (ai != null && !ai.IsDead && !ai.IsInCombat)
                {
                    ai.enabled = false; // il cesse d'agir pendant qu'il s'évanouit
                    CharacterActions.Trigger(ai, ActionType.Despawn);
                    Destroy(current, despawnDelay);
                    current = null;
                    MessageLog.Add(dawnMessage);
                }
            }
        }

        // ------------------------------------------------------------------ Déclencheur : offrande

        public string Prompt
        {
            get
            {
                if (Finished) return $"{altarName} (silencieux à jamais)";
                if (current != null) return $"{altarName} (le gardien est éveillé !)";
                return $"{altarName} — Offrande : {OfferingText()}";
            }
        }

        public bool CanInteract => trigger == Trigger.Offering;

        public void Interact(PlayerInteractor player)
        {
            if (trigger != Trigger.Offering) return;
            if (Finished)
            {
                MessageLog.Add("L'autel est froid. Ce qui dormait ici a été vaincu.");
                return;
            }
            if (current != null)
            {
                MessageLog.Add("Le gardien est déjà éveillé !", MessageLog.Warning);
                return;
            }
            foreach (var o in offering)
            {
                if (!player.Inventory.Has(o.item, o.amount))
                {
                    MessageLog.Add($"L'autel réclame : {OfferingText()}", MessageLog.Warning);
                    return;
                }
            }
            foreach (var o in offering) player.Inventory.Remove(o.item, o.amount);
            CharacterActions.Trigger(player, ActionType.Offering, gameObject);
            Spawn();
        }

        private string OfferingText()
        {
            var parts = new List<string>();
            foreach (var o in offering)
                if (o.item != null) parts.Add($"{o.amount} {o.item.displayName}");
            return string.Join(", ", parts);
        }

        // ------------------------------------------------------------------ Apparition

        private void Spawn()
        {
            if (monsterTemplate == null || Finished) return;

            Vector3 position = spawnPositions.Count > 0
                ? spawnPositions[Random.Range(0, spawnPositions.Count)]
                : transform.position + transform.forward * 4f;

            current = Instantiate(monsterTemplate, position + Vector3.up * 0.2f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            current.name = monsterTemplate.name.Replace("Modèle - ", "");
            current.SetActive(true);
            CharacterActions.Trigger(current.transform, ActionType.Spawn);

            // 🌐 En multijoueur : annonce envoyée à tous les joueurs du serveur.
            MessageLog.Add(appearMessage, new Color(0.8f, 0.6f, 1f));
        }
    }
}
