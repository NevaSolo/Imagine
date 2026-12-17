using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Clic gauche = frapper devant soi.
    /// Un seul geste pour tout : couper un arbre, miner un rocher ou attaquer un monstre.
    /// Les dégâts / la portée / la vitesse dépendent de l'objet en main (PlayerEquipment).
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class PlayerCombat : MonoBehaviour
    {
        [Tooltip("Endurance consommée par coup (phase 4).")]
        public float attackStaminaCost = 6f;

        public float LastAttackTime { get; private set; } = -10f;

        private PlayerEquipment equipment;
        private Inventory inventory;
        private Health health;
        private SurvivalStats survival;
        private float nextTiredMessage;
        private BuildingSystem building;
        private Transform cameraTransform;
        private float nextAttackTime;

        private readonly Collider[] buffer = new Collider[32];
        private readonly HashSet<Object> alreadyHit = new HashSet<Object>();

        private void Start()
        {
            equipment = GetComponent<PlayerEquipment>();
            inventory = GetComponent<Inventory>();
            health = GetComponent<Health>();
            survival = GetComponent<SurvivalStats>();
            building = GetComponent<BuildingSystem>();
            if (Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (UIState.MenuOpen) return;
            if (health != null && health.IsDead) return;
            if (building != null && building.IsBuilding) return; // en mode construction, le clic sert à placer

            if (Input.GetMouseButtonDown(0) && Time.time >= nextAttackTime) Attack();
        }

        private void Attack()
        {
            if (survival != null && !survival.TryUseStamina(attackStaminaCost))
            {
                if (Time.time >= nextTiredMessage)
                {
                    nextTiredMessage = Time.time + 2f;
                    MessageLog.Add("Trop épuisé pour frapper...", MessageLog.Warning);
                }
                return;
            }

            nextAttackTime = Time.time + equipment.Cooldown;
            LastAttackTime = Time.time;

            // On se tourne dans la direction de la caméra pour frapper là où on vise.
            if (cameraTransform != null)
            {
                Vector3 look = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            }

            // Zone de frappe : une sphère devant le joueur.
            float range = equipment.Range;
            Vector3 center = transform.position + Vector3.up + transform.forward * (range * 0.6f);
            int count = Physics.OverlapSphereNonAlloc(center, range * 0.6f, buffer, ~0, QueryTriggerInteraction.Ignore);

            alreadyHit.Clear();
            bool hitSomething = false;
            ResourceNode hitNode = null;   // pour choisir l'animation (couper / miner / frapper)
            for (int i = 0; i < count; i++)
            {
                Collider col = buffer[i];
                if (col.transform.IsChildOf(transform)) continue; // ne pas se frapper soi-même

                // 1) Ressource ?
                var node = col.GetComponentInParent<ResourceNode>();
                if (node != null)
                {
                    if (alreadyHit.Add(node))
                    {
                        if (hitNode == null) hitNode = node;
                        if (node.Hit(equipment, inventory)) hitSomething = true;
                    }
                    continue;
                }

                // 2) Quelque chose de vivant ?
                var damageable = col.GetComponentInParent<IDamageable>();
                if (damageable is Component comp && !damageable.IsDead && alreadyHit.Add(comp))
                {
                    damageable.TakeDamage(equipment.Damage, gameObject);
                    hitSomething = true;
                }
            }

            // L'objet en main s'use d'un point par coup qui touche (phase 4).
            if (hitSomething) equipment.WearMainHand(1);

            // Animation : couper si on frappe un arbre, miner si c'est un rocher, sinon un coup classique.
            ActionType anim = ActionType.Attack;
            if (hitNode != null && hitNode.bestTool == ToolType.Axe) anim = ActionType.ChopTree;
            else if (hitNode != null && hitNode.bestTool == ToolType.Pickaxe) anim = ActionType.Mine;
            CharacterActions.Trigger(this, anim, hitNode != null ? hitNode.gameObject : null, equipment.MainHand);
        }

        // Visualise la zone de frappe dans la vue Scene (quand le joueur est sélectionné).
        private void OnDrawGizmosSelected()
        {
            var eq = GetComponent<PlayerEquipment>();
            float range = eq != null ? eq.Range : 1.6f;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * (range * 0.6f), range * 0.6f);
        }
    }
}
