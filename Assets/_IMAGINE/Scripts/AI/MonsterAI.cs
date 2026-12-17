using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// IA simple de monstre sous forme de "machine à états" :
    ///
    ///   Idle (attend) → Wander (se promène) → Chase (poursuit) → Attack (attaque)
    ///                                   ↘ Return (rentre chez lui s'il s'éloigne trop)
    ///   Dead → réapparaît après un délai.
    ///
    /// Pas de NavMesh pour rester simple : le monstre avance en ligne droite.
    /// Étape suivante conseillée : utiliser un NavMeshAgent (voir docs/03_SUITE_DU_DEVELOPPEMENT.md).
    /// </summary>
    [RequireComponent(typeof(Health), typeof(CharacterController))]
    public class MonsterAI : MonoBehaviour
    {
        public enum State { Idle, Wander, Chase, Attack, Return, Dead }

        [Serializable]
        public class LootEntry
        {
            public ItemData item;
            public int min = 1;
            public int max = 1;
            [Range(0f, 1f)] public float chance = 1f;
        }

        [Header("Identité")]
        public string displayName = "Loup";
        [Tooltip("Hauteur de la barre de vie au-dessus du monstre.")]
        public float barHeight = 2f;

        [Header("Déplacement")]
        public float moveSpeed = 2f;
        public float chaseSpeed = 5f;
        public float wanderRadius = 6f;
        [Tooltip("Distance max depuis son point d'apparition avant d'abandonner la poursuite.")]
        public float leashRadius = 25f;

        [Header("Combat")]
        public float detectionRadius = 9f;
        public float attackRange = 1.8f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.3f;

        [Header("La nuit (phase 4)")]
        [Tooltip("Multiplicateurs appliqués en pleine nuit (transition douce au crépuscule).")]
        public float nightDamageMultiplier = 1.5f;
        public float nightSpeedMultiplier = 1.2f;
        public float nightDetectionMultiplier = 1.6f;

        [Header("Mort")]
        public float respawnTime = 45f;
        [Tooltip("Décoché = le monstre disparaît pour toujours à sa mort (monstres uniques).")]
        public bool respawns = true;
        public List<LootEntry> loot = new List<LootEntry>();

        [Header("Animation")]
        [Tooltip("Durée (s) pendant laquelle le corps reste visible après la mort (animation de chute). 0 = disparaît aussitôt.")]
        [Min(0)] public float deathAnimationTime = 0f;

        /// <summary>Tous les monstres de la scène (utilisé par l'interface pour les barres de vie).</summary>
        public static readonly List<MonsterAI> All = new List<MonsterAI>();

        public State CurrentState { get; private set; } = State.Idle;
        public Health HealthComponent { get; private set; }
        public bool IsDead => CurrentState == State.Dead;
        public bool IsInCombat => CurrentState == State.Chase || CurrentState == State.Attack;

        /// <summary>Le dernier à l'avoir frappé (pour savoir QUI l'a vaincu).</summary>
        public GameObject LastAttacker { get; private set; }

        /// <summary>Moment de la dernière attaque (utilisé par LegSwingAnimator pour l'animer).</summary>
        public float LastAttackTime { get; private set; } = -10f;

        /// <summary>Appelé à la mort, avec le vainqueur (peut être null).</summary>
        public event Action<GameObject> OnKilled;

        /// <summary>Ce que le monstre poursuit en ce moment : le joueur, ou un PNJ exposé (marchand en voyage). Peut être null.</summary>
        public GameObject CurrentTarget => target != null ? target.gameObject : null;

        /// <summary>Le monstre est-il "enragé" par la nuit ?</summary>
        public bool IsEnraged => DayNightCycle.NightFactor > 0.5f;

        // Valeurs effectives, renforcées la nuit.
        private float Night => DayNightCycle.NightFactor;
        // L'instinct du joueur compte aussi : un Elfe ou un Renard est repéré de moins loin.
        private float Detection => detectionRadius * Mathf.Lerp(1f, nightDetectionMultiplier, Night) *
                                   (playerRace != null ? playerRace.Instinct.monsterDetection : 1f);
        // Les PNJ n'ont pas d'instinct de race : rayon de base, renforcé la nuit.
        private float NpcDetection => detectionRadius * Mathf.Lerp(1f, nightDetectionMultiplier, Night);
        private float Damage => attackDamage * Mathf.Lerp(1f, nightDamageMultiplier, Night);
        private float ChaseSpeed => chaseSpeed * Mathf.Lerp(1f, nightSpeedMultiplier, Night);

        private CharacterController controller;
        private Transform player;
        private Health playerHealth;
        private PlayerRace playerRace;
        // Cible actuelle : le joueur OU un PNJ exposé (hors du village).
        private Transform target;
        private Health targetHealth;
        private NPCAgent targetNpc;
        private Vector3 home;
        private Vector3 wanderTarget;
        private float stateTimer;
        private float nextAttackTime;
        private float verticalVelocity;
        private Renderer[] renderers;
        private Vector3 baseScale;

        private void Awake()
        {
            HealthComponent = GetComponent<Health>();
            controller = GetComponent<CharacterController>();
            HealthComponent.OnDied += Die;
            HealthComponent.OnDamaged += OnHurt;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            home = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            baseScale = transform.localScale;

            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<Health>();
                playerRace = playerObject.GetComponent<PlayerRace>();
            }
            stateTimer = Random.Range(1f, 3f);
        }

        private void Update()
        {
            if (CurrentState == State.Dead) return;

            bool hasTarget = TargetValid();
            float distToTarget = hasTarget ? FlatDistance(transform.position, target.position) : float.MaxValue;
            float distToHome = FlatDistance(transform.position, home);

            switch (CurrentState)
            {
                case State.Idle:
                    Move(Vector3.zero, 0f);
                    if (TryAcquireTarget()) { SpotTarget(); break; }
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        Vector2 offset = Random.insideUnitCircle * wanderRadius;
                        wanderTarget = home + new Vector3(offset.x, 0f, offset.y);
                        CurrentState = State.Wander;
                    }
                    break;

                case State.Wander:
                    if (TryAcquireTarget()) { SpotTarget(); break; }
                    if (MoveTowards(wanderTarget, moveSpeed))
                    {
                        CurrentState = State.Idle;
                        stateTimer = Random.Range(2f, 5f);
                    }
                    break;

                case State.Chase:
                    float loseRadius = (targetNpc != null ? NpcDetection : Detection) * 1.5f;
                    if (!hasTarget || distToHome > leashRadius || distToTarget > loseRadius)
                    {
                        ClearTarget();
                        CurrentState = State.Return;
                        break;
                    }
                    if (distToTarget <= attackRange) { CurrentState = State.Attack; break; }
                    MoveTowards(target.position, ChaseSpeed);
                    break;

                case State.Attack:
                    if (!hasTarget) { ClearTarget(); CurrentState = State.Return; break; }
                    if (distToTarget > attackRange * 1.2f) { CurrentState = State.Chase; break; }
                    Move(Vector3.zero, 0f);
                    Face(target.position);
                    if (Time.time >= nextAttackTime)
                    {
                        nextAttackTime = Time.time + attackCooldown;
                        LastAttackTime = Time.time;
                        targetHealth.TakeDamage(Damage, gameObject);
                        CharacterActions.Trigger(this, ActionType.Attack, target.gameObject);
                        StartCoroutine(Punch(1.12f));
                    }
                    break;

                case State.Return:
                    if (MoveTowards(home, ChaseSpeed))
                    {
                        HealthComponent.ResetHealth(); // il se soigne en rentrant chez lui
                        CurrentState = State.Idle;
                        stateTimer = 2f;
                    }
                    break;
            }
        }

        // ---------- Cible (joueur ou PNJ) ----------

        private bool TargetValid()
        {
            if (target == null || targetHealth == null || targetHealth.IsDead) return false;
            // Un PNJ rentré au village (ou caché chez lui) n'est plus une proie.
            if (targetNpc != null && (!targetNpc.Exposed || targetNpc.Hidden)) return false;
            return true;
        }

        /// <summary>Cherche une proie : le joueur d'abord, sinon un PNJ exposé (hors du village).</summary>
        private bool TryAcquireTarget()
        {
            if (player != null && playerHealth != null && !playerHealth.IsDead &&
                FlatDistance(transform.position, player.position) < Detection)
            {
                SetTarget(player, playerHealth, null);
                return true;
            }

            float radius = NpcDetection;
            foreach (var npc in NPCAgent.All)
            {
                if (npc == null || !npc.Exposed || npc.Hidden || npc.Health == null || npc.Health.IsDead) continue;
                if (FlatDistance(transform.position, npc.transform.position) < radius)
                {
                    SetTarget(npc.transform, npc.Health, npc);
                    return true;
                }
            }
            return false;
        }

        private void SetTarget(Transform t, Health h, NPCAgent npc)
        {
            target = t;
            targetHealth = h;
            targetNpc = npc;
        }

        private void ClearTarget() => SetTarget(null, null, null);

        // ---------- Déplacement ----------

        /// <summary>Avance vers la cible. Retourne true une fois arrivé.</summary>
        private bool MoveTowards(Vector3 target, float speed)
        {
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.6f)
            {
                Move(Vector3.zero, 0f);
                return true;
            }
            Face(target);
            Move(toTarget.normalized, speed);
            return false;
        }

        private void Move(Vector3 direction, float speed)
        {
            if (!controller.enabled) return;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void Face(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ---------- Dégâts & mort ----------

        /// <summary>Le monstre repère sa cible (joueur ou PNJ) : il rugit puis la poursuit.</summary>
        private void SpotTarget()
        {
            CurrentState = State.Chase;
            CharacterActions.Trigger(this, ActionType.Roar, target != null ? target.gameObject : null);
        }

        private void OnHurt(float amount, GameObject source)
        {
            if (source != null) LastAttacker = source;

            // Un monstre frappé riposte contre celui qui l'a frappé, même s'il n'avait rien vu.
            // (Un joueur qui frappe un loup en train d'attaquer le marchand détourne son attention : c'est le sauvetage.)
            bool busyWithNpc = targetNpc != null && source != null && source.CompareTag("Player");
            if (CurrentState == State.Idle || CurrentState == State.Wander || busyWithNpc)
            {
                Health sourceHealth = source != null ? source.GetComponent<Health>() : null;
                if (sourceHealth != null) SetTarget(source.transform, sourceHealth, source.GetComponent<NPCAgent>());
                else if (player != null) SetTarget(player, playerHealth, null);
                CurrentState = State.Chase;
            }
            StartCoroutine(Punch(0.88f));
        }

        private void Die()
        {
            CurrentState = State.Dead;
            ClearTarget();
            MessageLog.Add($"{displayName} vaincu !", MessageLog.Good);
            DropLoot();
            OnKilled?.Invoke(LastAttacker);

            if (respawns) StartCoroutine(RespawnRoutine());
            else StartCoroutine(VanishRoutine());
        }

        /// <summary>Mort définitive : le corps disparaît puis l'objet est détruit.</summary>
        private IEnumerator VanishRoutine()
        {
            yield return HideCorpse();
            yield return new WaitForSeconds(1f);
            Destroy(gameObject);
        }

        private void DropLoot()
        {
            // Instinct du vainqueur (Renard : plus de butin).
            float luck = PlayerRace.Of(LastAttacker).lootChance;
            foreach (var entry in loot)
            {
                if (entry.item == null || Random.value > Mathf.Clamp01(entry.chance * luck)) continue;
                int amount = Random.Range(entry.min, entry.max + 1);
                if (amount <= 0) continue;

                Vector2 offset = Random.insideUnitCircle * 1.2f;
                Vector3 position = transform.position + new Vector3(offset.x, 0.4f, offset.y);
                WorldItem.Spawn(entry.item, amount, position);
            }
        }

        private IEnumerator RespawnRoutine()
        {
            yield return HideCorpse();
            yield return new WaitForSeconds(respawnTime);

            transform.position = home;
            ClearTarget();
            HealthComponent.ResetHealth();
            SetVisible(true);
            CurrentState = State.Idle;
            stateTimer = 2f;
            CharacterActions.Trigger(this, ActionType.Spawn);
        }

        /// <summary>Laisse le temps à l'animation de mort, puis cache le corps.</summary>
        private IEnumerator HideCorpse()
        {
            controller.enabled = false; // le corps ne bloque plus le passage
            if (deathAnimationTime > 0f) yield return new WaitForSeconds(deathAnimationTime);
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            controller.enabled = visible;
            foreach (var r in renderers) r.enabled = visible;
        }

        private IEnumerator Punch(float factor)
        {
            // Petit effet visuel d'impact (remplacé plus tard par de vraies animations).
            transform.localScale = baseScale * factor;
            yield return new WaitForSeconds(0.1f);
            transform.localScale = baseScale;
        }
    }
}
