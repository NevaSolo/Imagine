using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    // ------------------------------------------------------------------------------------------
    // Les classes ci-dessous ne contiennent QUE des données simples (texte, nombres, Vector3, listes).
    // JsonUtility sait les transformer en texte JSON et inversement.
    // Règle : on enregistre des "id" (ex : "hache_pierre"), jamais des objets Unity.
    // ------------------------------------------------------------------------------------------

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string savedAt;          // date lisible, pour information
        public int day = 1;
        public float hour = 8f;
        public PlayerSave player = new PlayerSave();
        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<NPCSave> npcs = new List<NPCSave>(); // absent des anciennes sauvegardes : liste vide, aucun souci
    }

    [Serializable]
    public class PlayerSave
    {
        public Vector3 position;
        public float rotationY;
        public float health;
        public float hunger;
        public float thirst;
        public float stamina;
        public int mainHandSlot = -1;
        public int armorSlot = -1;
        public List<SlotSave> inventory = new List<SlotSave>();
        public List<BuffSave> buffs = new List<BuffSave>(); // bonus de l'auberge (absent des anciennes sauvegardes : aucun souci)
        public List<string> learnedRecipes = new List<string>(); // recettes apprises auprès de l'herboriste (id de l'objet fabriqué)
    }

    [Serializable]
    public class BuffSave
    {
        public string id;
        public float until;             // heures de jeu depuis le jour 1
    }

    [Serializable]
    public class SlotSave
    {
        public string itemId;           // vide = case vide (on garde les cases vides pour conserver l'ordre)
        public int amount;
        public int durability;
    }

    [Serializable]
    public class BuildingSave
    {
        public string buildingId;
        public Vector3 position;
        public float rotationY;
        public List<SlotSave> storage = new List<SlotSave>(); // contenu si c'est un coffre
    }

    /// <summary>
    /// État d'un PNJ : besoins, blessure, confiance envers chaque joueur, voyage prévu,
    /// stock (marchand) ou réserve de matières, commandes et caisse pour l'armurerie (forgeron).
    /// </summary>
    [Serializable]
    public class NPCSave
    {
        public string npcId;
        public float hunger, thirst, fatigue;
        public float injuredUntil = -1f;
        public int plannedTripDay = -1;
        public string plannedDestination;
        public List<TrustSave> trust = new List<TrustSave>();
        public List<StockSave> stock = new List<StockSave>();
        public List<SmithOrderSave> orders = new List<SmithOrderSave>(); // forgeron : carnet de commandes
        public List<StockSave> crate = new List<StockSave>();            // forgeron : caisse pour l'armurerie
        public float heat;                                               // forgeron : chaleur du foyer
        public int food = -1;                                            // aubergiste : garde-manger (-1 = rien d'enregistré)
        public int flasks;                                               // aubergiste : gourdes remplies
        public int dishDay = -1, dishIndex, dishPortions;                 // aubergiste : plat du jour
        public List<RentalSave> rentals = new List<RentalSave>();        // aubergiste : chambres louées
        public int festivalAnnounced = -1;                               // l'Ancien : dernière fête annoncée (jour)
        public List<string> notes = new List<string>();                  // l'Ancien : légendes entendues, remerciements, contests...
    }

    /// <summary>Une chambre louée à l'auberge (le joueur y réapparaît jusqu'à la fin de la location).</summary>
    [Serializable]
    public class RentalSave
    {
        public string playerId;
        public float until;             // heures de jeu depuis le jour 1
    }

    /// <summary>Une commande de la forge (réparation, objet forgé, fonte).</summary>
    [Serializable]
    public class SmithOrderSave
    {
        public int kind;                 // SmithOrderKind
        public string itemId;
        public int amount;
        public int durability;
        public string ownerId;           // vide = travail de l'atelier
        public string ownerName;
        public float workTotal;
        public float workLeft;
    }

    [Serializable]
    public class TrustSave
    {
        public string playerId;
        public float trust;
    }

    [Serializable]
    public class StockSave
    {
        public string itemId;
        public int quantity;
    }
}
