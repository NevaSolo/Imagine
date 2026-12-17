using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Transforme un monstre (MonsterAI) en MONSTRE UNIQUE (légendaire) :
    ///   - une fois vaincu, il ne réapparaît JAMAIS, pour aucun joueur (enregistré dans WorldState) ;
    ///   - il donne une récompense unique (une arme qui n'existe qu'en un seul exemplaire) au vainqueur ;
    ///   - toute la population du monde est prévenue de l'exploit.
    ///
    /// Il ne se trouve normalement pas sur la carte : il est invoqué par un UniqueMonsterEvent
    /// (nuit rare, offrande sur un autel caché...).
    /// </summary>
    [RequireComponent(typeof(MonsterAI))]
    public class UniqueMonster : MonoBehaviour
    {
        [Tooltip("Identifiant unique et définitif (ne jamais le changer).")]
        public string uniqueId = "monstre_unique";
        public string title = "Monstre légendaire";
        [Tooltip("Objet unique donné au vainqueur.")]
        public ItemData uniqueReward;

        private MonsterAI ai;

        private void Awake()
        {
            ai = GetComponent<MonsterAI>();
            ai.respawns = false;
            ai.OnKilled += HandleKilled;
        }

        private void Start()
        {
            // Sécurité : s'il a déjà été vaincu (par n'importe qui), il ne doit pas exister.
            if (WorldState.IsMonsterDefeated(uniqueId)) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (ai != null) ai.OnKilled -= HandleKilled;
        }

        private void HandleKilled(GameObject killer)
        {
            string killerName = PlayerIdentity.NameOf(killer);
            WorldState.MarkMonsterDefeated(uniqueId, killerName, title);

            // 🌐 En multijoueur : ce message sera envoyé par le serveur à TOUS les joueurs connectés.
            MessageLog.Add($"★ {title} a été vaincu par {killerName} ! Il ne reviendra jamais.", UniqueColors.Gold);

            GiveReward(killer, killerName);
        }

        private void GiveReward(GameObject killer, string killerName)
        {
            if (uniqueReward == null || WorldState.IsUniqueItemInWorld(uniqueReward.id)) return;

            // La récompense va directement dans l'inventaire du vainqueur (pour ne pas qu'un autre la vole).
            var inventory = killer != null ? killer.GetComponent<Inventory>() : null;
            if (inventory != null && inventory.Add(uniqueReward, 1) == 0) return; // UniqueItemTracker enregistre le propriétaire

            // Inventaire plein : l'objet tombe au sol, et y restera même après avoir quitté le jeu.
            Vector3 position = transform.position + Vector3.up * 0.5f;
            WorldItem.Spawn(uniqueReward, 1, position);
            WorldState.SetOnGround(uniqueReward.id, position, killerName);
            MessageLog.Add($"Inventaire plein : « {uniqueReward.displayName} » est tombé au sol. Ramassez-le vite !", MessageLog.Warning);
        }
    }
}
