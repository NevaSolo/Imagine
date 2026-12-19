using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Clic gauche = frapper devant soi. Clic droit maintenu (arme ou outil en main) = garde : 70 % des coups de face arrêtés.
    /// Un seul geste pour tout : couper un arbre, miner un rocher ou attaquer un monstre.
    /// Les dégâts / la portée / la vitesse dépendent de l'objet en main (PlayerEquipment).
    ///
    /// Avec un ARC en main : clic gauche = tirer une flèche vers le centre de l'écran (voir Projectile).
    /// Chaque tir consomme une flèche de l'inventaire ; plus lent qu'une épée, mais on touche de loin.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class PlayerCombat : MonoBehaviour
    {
        [Tooltip("Endurance consommée par coup (phase 4).")]
        public float attackStaminaCost = 6f;

        public float LastAttackTime { get; private set; } = -10f;

        [Header("Garde (clic droit maintenu, un objet en main)")]
        [Tooltip("Part des dégâts arrêtés quand on est en garde et que le coup vient de devant.")]
        [Range(0f, 1f)] public float guardBlock = 0.7f;
        [Tooltip("Endurance perdue à chaque coup paré.")]
        public float guardStaminaPerHit = 5f;
        [Tooltip("Demi-angle (degrés) devant soi couvert par la garde.")]
        public float guardAngle = 75f;

        /// <summary>En garde : bouclier levé, face à la caméra, on se déplace en pas de côté.</summary>
        public bool IsGuarding { get; private set; }

        private PlayerEquipment equipment;
        private Inventory inventory;
        private Health health;
        private SurvivalStats survival;
        private float nextTiredMessage;
        private BuildingSystem building;
        private Transform cameraTransform;
        private float nextAttackTime;

        private readonly Collider[] buffer = new Collider[32];
        private readonly RaycastHit[] aimHits = new RaycastHit[16];
        private float nextAmmoMessage;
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

        private void OnEnable()
        {
            var h = GetComponent<Health>();
            if (h != null) h.incomingDamageScale = GuardScale;
        }

        private void OnDisable()
        {
            var h = GetComponent<Health>();
            if (h != null && h.incomingDamageScale == GuardScale) h.incomingDamageScale = null;
            IsGuarding = false;
        }

        /// <summary>Un coup reçu de face pendant la garde : en grande partie arrêté (et un peu d'endurance perdue).</summary>
        private float GuardScale(GameObject source)
        {
            if (!IsGuarding || source == null) return 1f;
            Vector3 to = Vector3.ProjectOnPlane(source.transform.position - transform.position, Vector3.up);
            if (to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) > guardAngle) return 1f; // pris de côté ou de dos
            if (survival != null && !survival.TryUseStamina(guardStaminaPerHit))
            {
                IsGuarding = false; // à bout de souffle, la garde cède
                MessageLog.Add("Trop épuisé : la garde cède !", MessageLog.Warning);
                return 1f;
            }
            return 1f - guardBlock;
        }

        // Le pas en avant des frappes, posé sur le modèle animé (qui peut être reconstruit : changement d'apparence).
        private float nextStrikeCheck;
        private void EnsureStrikeStep()
        {
            if (Time.time < nextStrikeCheck) return;
            nextStrikeCheck = Time.time + 0.5f;
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null && anim.GetComponent<StrikeRootMotion>() == null)
                anim.gameObject.AddComponent<StrikeRootMotion>();
        }

        private void Update()
        {
            EnsureStrikeStep();
            IsGuarding = false;
            if (UIState.MenuOpen) return;
            if (health != null && health.IsDead) return;
            if (building != null && building.IsBuilding) return; // en mode construction, le clic sert à placer

            // Garde : clic droit maintenu, avec une arme ou un outil de corps à corps en main.
            ItemData held = equipment != null ? equipment.MainHand : null;
            IsGuarding = Input.GetMouseButton(1) && held != null && !held.isRanged
                         && (survival == null || !survival.IsExhausted);

            if (Input.GetMouseButtonDown(0) && Time.time >= nextAttackTime) Attack();
        }

        private void Attack()
        {
            if (equipment.MainHand != null && equipment.MainHand.isRanged)
            {
                Shoot(equipment.MainHand);
                return;
            }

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

                    // Les effets de l'arme : renverser (Défense de Grondefer), empoisonner (Croc-Venin).
                    ItemData weapon = equipment.MainHand;
                    var monster = comp.GetComponentInParent<MonsterAI>();
                    if (weapon != null && monster != null && !monster.IsDead)
                    {
                        if (weapon.knockback > 0f) monster.Knockback(transform.position, weapon.knockback, 0.6f);
                        if (weapon.poisonDamage > 0f) monster.ApplyPoison(weapon.poisonDamage, weapon.poisonSeconds, gameObject);
                    }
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

        // ------------------------------------------------------------------ Tir à l'arc

        private void Shoot(ItemData bow)
        {
            ItemData ammo = bow.ammo;
            if (ammo != null && (inventory == null || !inventory.Has(ammo, 1)))
            {
                nextAttackTime = Time.time + 0.4f;
                if (Time.time >= nextAmmoMessage)
                {
                    nextAmmoMessage = Time.time + 2f;
                    MessageLog.Add($"Plus de {ammo.displayName.ToLower()} ! (Rurik en vend au camp des chasseurs)", MessageLog.Warning);
                }
                return;
            }
            if (survival != null && !survival.TryUseStamina(attackStaminaCost))
            {
                if (Time.time >= nextTiredMessage)
                {
                    nextTiredMessage = Time.time + 2f;
                    MessageLog.Add("Trop épuisé pour bander l'arc...", MessageLog.Warning);
                }
                return;
            }

            nextAttackTime = Time.time + equipment.Cooldown;
            LastAttackTime = Time.time;
            if (ammo != null) inventory.Remove(ammo, 1);

            // On vise le centre de l'écran : on cherche ce que la caméra regarde, puis on tire depuis l'épaule vers ce point.
            Vector3 shoulder = transform.position + Vector3.up * 1.45f;
            Vector3 aim = AimPoint(shoulder, bow.maxRange);
            Vector3 look = Vector3.ProjectOnPlane(aim - transform.position, Vector3.up);
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);

            Vector3 start = shoulder + transform.forward * 0.5f;
            Vector3 direction = (aim - start).normalized;
            Projectile.Launch(start, direction * bow.projectileSpeed, equipment.Damage, gameObject, ammo, bow.maxRange);

            equipment.WearMainHand(1); // l'arc s'use à chaque tir
            CharacterActions.Trigger(this, ActionType.ShootArrow, null, bow);
        }

        /// <summary>Le point visé : le premier obstacle au centre de l'écran (devant le joueur), sinon à portée maximale.</summary>
        private Vector3 AimPoint(Vector3 shoulder, float range)
        {
            if (cameraTransform == null) return shoulder + transform.forward * range;

            var ray = new Ray(cameraTransform.position, cameraTransform.forward);
            float cameraToPlayer = Vector3.Distance(cameraTransform.position, shoulder);
            Vector3 point = ray.GetPoint(cameraToPlayer + range);
            int count = Physics.RaycastNonAlloc(ray, aimHits, cameraToPlayer + range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = aimHits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                // Ce qui est entre la caméra et le joueur (un buisson derrière lui) ne compte pas.
                if (Vector3.Dot(hit.point - shoulder, cameraTransform.forward) < 0.5f) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    point = hit.point;
                }
            }
            return point;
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
