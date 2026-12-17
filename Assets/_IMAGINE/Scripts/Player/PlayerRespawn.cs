using System.Collections;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Mort et réapparition du joueur au village (ou dans sa chambre louée à l'auberge : voir Inn).
    /// Pour l'instant on ne perd rien. Idée pour plus tard : perdre une partie de l'inventaire
    /// (sauf en duel où la règle sera "le perdant perd son équipement").
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerMovement))]
    public class PlayerRespawn : MonoBehaviour
    {
        public float respawnDelay = 3f;
        public Vector3 spawnPoint;

        private Health health;
        private PlayerMovement movement;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            health.OnDied += HandleDeath;
        }

        private void Start()
        {
            if (spawnPoint == Vector3.zero) spawnPoint = transform.position;
        }

        private void OnDestroy()
        {
            if (health != null) health.OnDied -= HandleDeath;
        }

        private void HandleDeath() => StartCoroutine(RespawnRoutine());

        private IEnumerator RespawnRoutine()
        {
            MessageLog.Add("Vous êtes mort...", MessageLog.Bad);
            yield return new WaitForSeconds(respawnDelay);
            Vector3? room = Inn.RespawnPointFor(gameObject);
            movement.Teleport(room ?? spawnPoint);
            health.ResetHealth();
            var survival = GetComponent<SurvivalStats>();
            if (survival != null) survival.RefillForRespawn();
            MessageLog.Add(room.HasValue ? "Vous vous réveillez dans votre chambre, à l'auberge." : "Vous vous réveillez au village.");
            CharacterActions.Trigger(this, ActionType.Respawn);
        }
    }
}
