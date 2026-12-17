using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le camp des gobelins pillards, à l'ouest de la route de la carrière.
    ///
    ///   Les gobelins tendent des embuscades aux marchands sur la route : un marchand rattrapé par eux perd une partie
    ///   de sa cargaison, qui finit dans le COFFRE du camp (voir VillagerBrain.Knockdown, MonsterAI.stealsCargo).
    ///   Battus, ils s'enfuient vers le camp. Le coffre se pille comme n'importe quel coffre.
    /// </summary>
    public class GoblinCamp : MonoBehaviour
    {
        public static GoblinCamp Instance { get; private set; }

        public string campName = "le camp des gobelins";
        public StorageChest chest;
        public List<MonsterAI> goblins = new List<MonsterAI>();

        public Vector3 Center => transform.position;

        /// <summary>Tous les gobelins sont à terre (en attendant que d'autres arrivent).</summary>
        public bool Empty => goblins.Count > 0 && goblins.TrueForAll(g => g == null || g.IsDead);

        private bool wasEmpty;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Range le butin volé dans le coffre (ce qui ne rentre pas tombe à côté).</summary>
        public void Stash(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return;
            int left = chest != null && chest.Storage != null ? chest.Storage.Add(item, amount) : amount;
            if (left > 0)
            {
                Vector3 at = chest != null ? chest.transform.position : transform.position;
                WorldItem.Spawn(item, left, at + Vector3.up * 0.5f + Vector3.right * 0.8f);
            }
        }

        private void Update()
        {
            bool empty = Empty;
            if (empty && !wasEmpty)
                MessageLog.Add($"Plus un gobelin debout : {campName} est sans défense... pour un temps. Le coffre est à vous.", MessageLog.Good);
            wasEmpty = empty;
        }
    }
}
