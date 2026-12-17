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

    /// <summary>État d'un PNJ (marchand...) : besoins, blessure, confiance envers chaque joueur, stock, voyage prévu.</summary>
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
