using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// IA de monstre sous forme de "machine à états" (voir docs/07_PNJ_ET_MARCHAND.md, partie « Les monstres ») :
    ///
    ///   Idle (attend) → Wander (se promène) → Chase (poursuit) → Windup (prépare son coup) → Recover (souffle)
    ///                 ↘ Warn (l'ours prévient)   ↘ Special (bond, charge, coup au sol, toile, chute du plafond)
    ///                                             ↘ Stunned (étourdi)   ↘ Flee (s'enfuit, très blessé)
    ///   Return (rentre chez lui) · Downed (à terre, se relèvera) · Dormant (le jour, pour les créatures de la nuit)
    ///   Dead → réapparaît après un délai.
    ///
    /// Le caractère (temper) dit qui il attaque : tout ce qui passe (Aggressive), seulement qui l'approche ou le frappe
    /// (Passive : le sanglier), ou après avoir prévenu (Territorial : l'ours).
    /// Les coups sont ANNONCÉS (une fraction de seconde de préparation) : on peut reculer pour les esquiver.
    /// Pas de NavMesh : il avance en ligne droite et fait un pas de côté quand il est bloqué.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(CharacterController))]
    public class MonsterAI : MonoBehaviour
    {
        public enum State { Idle, Wander, Warn, Chase, Windup, Recover, Special, Stunned, Flee, Return, Downed, Dormant, Dead }
        public enum Temper { Aggressive, Passive, Territorial }
        public enum SpecialAttack { None, Pounce, Charge, GroundSlam, Web, Drop }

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
        [Tooltip("Espèce, pour le bestiaire du Livre de l'Ancien (« loup », « sanglier »...). Vide = absent du bestiaire.")]
        public string speciesId = "";
        [Tooltip("Hauteur de la barre de vie au-dessus du monstre.")]
        public float barHeight = 2f;

        [Header("Déplacement")]
        public float moveSpeed = 2f;
        public float chaseSpeed = 5f;
        public float wanderRadius = 6f;
        [Tooltip("Distance max depuis son point d'apparition avant d'abandonner la poursuite.")]
        public float leashRadius = 25f;

        [Header("Caractère")]
        public Temper temper = Temper.Aggressive;
        [Tooltip("Passif / territorial : il attaque quiconque s'approche à moins de cette distance.")]
        public float provokeRadius = 4f;
        [Tooltip("Territorial : secondes d'avertissement (il se dresse, grogne) avant d'attaquer.")]
        public float warnSeconds = 3f;
        [Tooltip("Sous cette part de vie, il s'enfuit (0 = jamais : le golem).")]
        [Range(0f, 0.9f)] public float fleeHealth = 0f;
        public float fleeSeconds = 6f;
        [Tooltip("Coché : il s'enfuit vers chez lui (les gobelins rentrent au camp). Sinon : loin de son agresseur.")]
        public bool fleeToHome;

        [Header("Combat")]
        public float detectionRadius = 9f;
        public float attackRange = 1.8f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.3f;
        [Tooltip("Préparation du coup (s) : le coup est annoncé, on peut reculer pour l'esquiver.")]
        public float attackWindup = 0.4f;
        [Tooltip("Chance qu'une morsure empoisonne le joueur (0 = jamais). Voir PlayerBuffs.Poison.")]
        [Range(0f, 1f)] public float poisonChance = 0f;
        [Tooltip("Durée du poison, en heures de JEU.")]
        public float poisonHours = 2f;

        [Header("Attaque spéciale")]
        public SpecialAttack special = SpecialAttack.None;
        public float specialCooldown = 7f;
        public float specialMinRange = 3f;
        public float specialMaxRange = 8f;
        [Tooltip("Préparation de l'attaque spéciale (s) : c'est le moment de s'écarter.")]
        public float specialWindup = 0.7f;
        public float specialDamageMultiplier = 1.5f;
        [Tooltip("Coup au sol, chute du plafond : rayon des dégâts.")]
        public float specialRadius = 3.5f;
        [Tooltip("Charge : vitesse (× vitesse de poursuite) et distance.")]
        public float chargeSpeedMultiplier = 2.4f;
        public float chargeDistance = 14f;
        [Tooltip("Charge : étourdi s'il percute un obstacle (secondes).")]
        public float stunSeconds = 1.5f;
        [Tooltip("Force de la bousculade (charge, coup au sol).")]
        public float knockbackForce = 3f;
        [Tooltip("Message quand il s'étourdit contre un obstacle (vide = aucun).")]
        public string stunMessage = "";

        [Header("Meute")]
        [Tooltip("Même identifiant = même meute : le premier qui repère une proie hurle et appelle les autres.")]
        public string packId = "";
        public float packCallRadius = 35f;

        [Header("Résistance")]
        [Tooltip("Hors combat, il regagne cette part de sa vie max par seconde (il ne guérit plus d'un coup).")]
        public float regenPerSecond = 0.01f;
        [Tooltip("Étourdi, il encaisse plus (× dégâts reçus).")]
        public float stunnedDamageMultiplier = 1.5f;

        [Header("La nuit")]
        [Tooltip("Multiplicateurs appliqués en pleine nuit (transition douce au crépuscule).")]
        public float nightDamageMultiplier = 1.5f;
        public float nightSpeedMultiplier = 1.2f;
        public float nightDetectionMultiplier = 1.6f;
        [Tooltip("Coché : il sort du sol à la nuit tombée et y retourne à l'aube (les squelettes des ruines).")]
        public bool nightOnly;

        [Header("Mort")]
        public float respawnTime = 45f;
        [Tooltip("Décoché = le monstre disparaît pour toujours à sa mort (monstres uniques, meute de la lune rouge).")]
        public bool respawns = true;
        public List<LootEntry> loot = new List<LootEntry>();
        [Tooltip("Coché : la première fois, il tombe à terre et se relève... sauf si on l'achève pendant qu'il est à terre.")]
        public bool reviveOnce;
        public float reviveDelay = 6f;

        [Header("Gobelins")]
        [Tooltip("Coché : un marchand rattrapé perd sa cargaison au profit du camp (voir GoblinCamp).")]
        public bool stealsCargo;

        [Header("Invocation")]
        [Tooltip("Créature appelée au combat (les petites araignées de la Reine). Vide = aucune.")]
        public GameObject minionTemplate;
        public int maxMinions = 3;
        public float summonCooldown = 18f;

        [Header("Animation")]
        [Tooltip("Durée (s) pendant laquelle le corps reste visible après la mort (animation de chute). 0 = disparaît aussitôt.")]
        [Min(0)] public float deathAnimationTime = 0f;

        /// <summary>Tous les monstres de la scène (utilisé par l'interface pour les barres de vie).</summary>
        public static readonly List<MonsterAI> All = new List<MonsterAI>();

        /// <summary>Un monstre vient de mourir (le monstre, le vainqueur — peut être null).</summary>
        public static event Action<MonsterAI, GameObject> AnyKilled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            AnyKilled = null;
        }

        public State CurrentState { get; private set; } = State.Idle;
        public Health HealthComponent { get; private set; }
        /// <summary>Mort, ou endormi sous terre (le jour) : il n'est pas là.</summary>
        public bool IsDead => CurrentState == State.Dead || CurrentState == State.Dormant;
        public bool IsInCombat =>
            CurrentState == State.Chase || CurrentState == State.Windup || CurrentState == State.Recover ||
            CurrentState == State.Special || CurrentState == State.Stunned || CurrentState == State.Warn;
        public bool IsStunned => CurrentState == State.Stunned;

        /// <summary>Le dernier à l'avoir frappé (pour savoir QUI l'a vaincu).</summary>
        public GameObject LastAttacker { get; private set; }

        /// <summary>Moment de la dernière attaque (utilisé par LegSwingAnimator pour l'animer).</summary>
        public float LastAttackTime { get; private set; } = -10f;

        /// <summary>Appelé à la mort, avec le vainqueur (peut être null).</summary>
        public event Action<GameObject> OnKilled;

        /// <summary>Ce que le monstre poursuit en ce moment : le joueur, un PNJ exposé, une bête du village. Peut être null.</summary>
        public GameObject CurrentTarget => target != null ? target.gameObject : null;

        /// <summary>Le monstre est-il "enragé" par la nuit ?</summary>
        public bool IsEnraged => DayNightCycle.NightFactor > 0.5f;

        public Vector3 Home => home;

        // Valeurs effectives, renforcées la nuit.
        private float Night => DayNightCycle.NightFactor;
        // L'instinct du joueur compte aussi : un Elfe ou un Renard est repéré de moins loin.
        private float Detection => detectionRadius * Mathf.Lerp(1f, nightDetectionMultiplier, Night) *
                                   (playerRace != null ? playerRace.Instinct.monsterDetection : 1f) *
                                   (playerBuffs != null ? playerBuffs.DetectionMultiplier : 1f); // élixir de nuit
        // Les PNJ n'ont pas d'instinct de race : rayon de base, renforcé la nuit.
        private float NpcDetection => detectionRadius * Mathf.Lerp(1f, nightDetectionMultiplier, Night);
        private float Damage => attackDamage * Mathf.Lerp(1f, nightDamageMultiplier, Night);
        private float ChaseSpeed => chaseSpeed * Mathf.Lerp(1f, nightSpeedMultiplier, Night);

        private CharacterController controller;
        private Transform player;
        private Health playerHealth;
        private PlayerRace playerRace;
        private PlayerBuffs playerBuffs;
        // Cible actuelle : le joueur, un PNJ exposé (hors du village) ou une bête du village sans protection.
        private Transform target;
        private Health targetHealth;
        private NPCAgent targetNpc;
        private FarmAnimal targetAnimal;
        private Vector3 home;
        private bool homeSet;
        private Vector3 wanderTarget;
        private float stateTimer;
        private float verticalVelocity;
        private Renderer[] renderers;
        private Vector3 baseScale;
        private float baseDamageTaken = 1f;

        private bool fled, revived, pendingKill;
        private float nextWarn, nextSpecial, nextWebMessage, nextSummon, nextDownedMessage;
        private int specialPhase;
        private bool specialHit;
        private Vector3 specialDir, chargeCheckPos;
        private float chargeCheckAt;
        private float poisonDps, poisonUntil;
        private GameObject poisoner;
        private readonly List<MonsterAI> minions = new List<MonsterAI>();

        // Contourner un obstacle
        private Vector3 lastMovePosition, detourDir;
        private float stuckTime, detourUntil;
        private int detourSide = 1;

        // ================================================================== Mise en place

        private void Awake()
        {
            HealthComponent = GetComponent<Health>();
            controller = GetComponent<CharacterController>();
            HealthComponent.OnDied += Die;
            HealthComponent.OnDamaged += OnHurt;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void OnDestroy()
        {
            if (HealthComponent != null)
            {
                HealthComponent.OnDied -= Die;
                HealthComponent.OnDamaged -= OnHurt;
            }
        }

        private void Start()
        {
            if (!homeSet) home = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            baseScale = transform.localScale;
            baseDamageTaken = HealthComponent.damageTakenMultiplier;
            HealthComponent.cannotDie = reviveOnce; // il tombe à terre au lieu de mourir (la première fois)
            lastMovePosition = transform.position;

            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<Health>();
                playerRace = playerObject.GetComponent<PlayerRace>();
                playerBuffs = playerObject.GetComponent<PlayerBuffs>();
            }
            stateTimer = Random.Range(1f, 3f);

            if (nightOnly && !DayNightCycle.IsNight) GoDormant(false);
        }

        /// <summary>Change son « chez lui » (la meute de la lune rouge vise le village).</summary>
        public void SetHome(Vector3 position)
        {
            home = position;
            homeSet = true;
        }

        // ================================================================== Cerveau

        private void Update()
        {
            if (CurrentState == State.Dead) return;

            // Achevé pendant qu'il était à terre.
            if (pendingKill)
            {
                pendingKill = false;
                HealthComponent.cannotDie = false;
                HealthComponent.Drain(HealthComponent.Max * 10f);
                return;
            }

            // Les créatures de la nuit dorment sous terre le jour.
            if (nightOnly)
            {
                if (CurrentState == State.Dormant)
                {
                    if (DayNightCycle.IsNight) Wake();
                    return;
                }
                if (!DayNightCycle.IsNight && !IsInCombat && CurrentState != State.Downed)
                {
                    GoDormant(true);
                    return;
                }
            }

            float dt = Time.deltaTime;
            TickPoison(dt);
            if (CurrentState == State.Dead) return;
            if (!IsInCombat && CurrentState != State.Flee && CurrentState != State.Downed && regenPerSecond > 0f)
                HealthComponent.Heal(HealthComponent.Max * regenPerSecond * dt);
            TickSummon();

            bool hasTarget = TargetValid();
            float distToTarget = hasTarget ? FlatDistance(transform.position, target.position) : float.MaxValue;
            float distToHome = FlatDistance(transform.position, home);

            switch (CurrentState)
            {
                case State.Idle:
                    Move(Vector3.zero, 0f);
                    if (TryAcquireTarget()) break;
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        Vector2 offset = Random.insideUnitCircle * wanderRadius;
                        wanderTarget = home + new Vector3(offset.x, 0f, offset.y);
                        CurrentState = State.Wander;
                    }
                    break;

                case State.Wander:
                    if (TryAcquireTarget()) break;
                    if (MoveTowards(wanderTarget, moveSpeed))
                    {
                        CurrentState = State.Idle;
                        stateTimer = Random.Range(2f, 5f);
                    }
                    break;

                case State.Warn:
                    // L'ours se dresse et grogne : « va-t'en ». Celui qui reste, ou s'approche, est attaqué.
                    if (!hasTarget || distToTarget > Detection * 1.25f)
                    {
                        ClearTarget();
                        CurrentState = State.Idle;
                        stateTimer = 2f;
                        break;
                    }
                    Move(Vector3.zero, 0f);
                    Face(target.position);
                    stateTimer -= dt;
                    if (distToTarget < provokeRadius || (stateTimer <= 0f && distToTarget < Detection * 0.8f)) SpotTarget();
                    else if (stateTimer <= -3f)
                    {
                        ClearTarget(); // il s'est éloigné : l'ours retourne à ses affaires
                        CurrentState = State.Idle;
                    }
                    break;

                case State.Chase:
                    if (fleeHealth > 0f && !fled && HealthComponent.Normalized < fleeHealth)
                    {
                        StartFlee();
                        break;
                    }
                    float loseRadius = (targetNpc != null || targetAnimal != null ? NpcDetection : Detection) * 1.5f;
                    if (!hasTarget || distToHome > leashRadius || distToTarget > loseRadius)
                    {
                        ClearTarget();
                        CurrentState = State.Return;
                        break;
                    }
                    if (CanUseSpecial(distToTarget)) { StartSpecial(); break; }
                    if (distToTarget <= attackRange) { StartWindup(); break; }
                    MoveTowards(ChasePoint(distToTarget), ChaseSpeed);
                    break;

                case State.Windup:
                    if (!hasTarget) { ClearTarget(); CurrentState = State.Return; break; }
                    Move(Vector3.zero, 0f);
                    Face(target.position);
                    stateTimer -= dt;
                    if (stateTimer <= 0f) Strike(distToTarget);
                    break;

                case State.Recover:
                    Move(Vector3.zero, 0f);
                    if (hasTarget) Face(target.position);
                    stateTimer -= dt;
                    if (stateTimer <= 0f) CurrentState = hasTarget ? State.Chase : State.Return;
                    break;

                case State.Special:
                    UpdateSpecial(dt, hasTarget, distToTarget);
                    break;

                case State.Stunned:
                    Move(Vector3.zero, 0f);
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        HealthComponent.damageTakenMultiplier = baseDamageTaken;
                        CurrentState = hasTarget ? State.Chase : State.Return;
                    }
                    break;

                case State.Flee:
                    stateTimer -= dt;
                    Vector3 fleeTo;
                    if (fleeToHome) fleeTo = home;
                    else
                    {
                        Vector3 from = hasTarget ? target.position : transform.position - transform.forward;
                        Vector3 away = transform.position - from;
                        away.y = 0f;
                        fleeTo = transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 6f;
                    }
                    bool arrived = MoveTowards(fleeTo, ChaseSpeed * 1.1f);
                    if (stateTimer <= 0f || (fleeToHome && arrived))
                    {
                        ClearTarget();
                        CurrentState = State.Return;
                    }
                    break;

                case State.Return:
                    if (MoveTowards(home, Mathf.Max(moveSpeed, ChaseSpeed * 0.6f)))
                    {
                        fled = false;
                        CurrentState = State.Idle;
                        stateTimer = 2f;
                    }
                    break;

                case State.Downed:
                    Move(Vector3.zero, 0f);
                    stateTimer -= dt;
                    if (stateTimer <= 0f) Revive();
                    break;
            }
        }

        // ================================================================== Cible (joueur, PNJ, bête)

        private bool TargetValid()
        {
            if (target == null || targetHealth == null || targetHealth.IsDead) return false;
            // Un PNJ rentré au village (ou caché chez lui) n'est plus une proie.
            if (targetNpc != null && (!targetNpc.Exposed || targetNpc.Hidden)) return false;
            // Une bête du village rentrée à l'abri (ou emportée) n'est plus une proie.
            if (targetAnimal != null && !targetAnimal.IsPrey) return false;
            return true;
        }

        /// <summary>Cherche une proie : le joueur d'abord, sinon un PNJ exposé, sinon une bête du village sans protection.</summary>
        private bool TryAcquireTarget()
        {
            if (player != null && playerHealth != null && !playerHealth.IsDead)
            {
                float d = FlatDistance(transform.position, player.position);
                if (d < Detection)
                {
                    switch (temper)
                    {
                        case Temper.Aggressive:
                            SetTarget(player, playerHealth, null);
                            SpotTarget();
                            return true;
                        case Temper.Passive:
                            // Le sanglier ne s'en prend qu'à qui vient trop près.
                            if (d < provokeRadius * Mathf.Lerp(1f, 1.3f, Night))
                            {
                                SetTarget(player, playerHealth, null);
                                SpotTarget();
                                return true;
                            }
                            break;
                        case Temper.Territorial:
                            SetTarget(player, playerHealth, null);
                            if (d < provokeRadius) { SpotTarget(); return true; }
                            if (Time.time < nextWarn) { ClearTarget(); break; }
                            nextWarn = Time.time + warnSeconds + 8f;
                            CurrentState = State.Warn;
                            stateTimer = warnSeconds;
                            CharacterActions.Trigger(this, ActionType.RearUp, player.gameObject);
                            return true;
                    }
                }
            }

            if (temper == Temper.Passive) return false; // un sanglier ne chasse pas

            float radius = NpcDetection;
            foreach (var npc in NPCAgent.All)
            {
                if (npc == null || !npc.Exposed || npc.Hidden || npc.Health == null || npc.Health.IsDead) continue;
                if (FlatDistance(transform.position, npc.transform.position) < radius)
                {
                    SetTarget(npc.transform, npc.Health, npc);
                    SpotTarget();
                    return true;
                }
            }

            // Une bête du village sans protection : une poule loin du poulailler, l'âne sur la route...
            foreach (var animal in FarmAnimal.All)
            {
                if (animal == null || !animal.IsPrey) continue;
                if (FlatDistance(transform.position, animal.transform.position) < radius * 0.8f)
                {
                    SetTarget(animal.transform, animal.HealthComponent, null);
                    targetAnimal = animal;
                    SpotTarget();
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
            targetAnimal = null;
        }

        private void ClearTarget() => SetTarget(null, null, null);

        /// <summary>Le monstre repère sa cible : il rugit (ou hurle, pour appeler sa meute), puis la poursuit.</summary>
        private void SpotTarget()
        {
            CurrentState = State.Chase;
            GameObject prey = target != null ? target.gameObject : null;
            if (string.IsNullOrEmpty(packId))
            {
                CharacterActions.Trigger(this, ActionType.Roar, prey);
                return;
            }
            CharacterActions.Trigger(this, ActionType.Howl, prey);
            foreach (var m in All)
            {
                if (m == null || m == this || m.packId != packId || m.IsDead) continue;
                if (m.CurrentState != State.Idle && m.CurrentState != State.Wander && m.CurrentState != State.Return) continue;
                if (FlatDistance(m.transform.position, transform.position) > packCallRadius) continue;
                m.JoinHunt(this);
            }
        }

        /// <summary>Un membre de la meute a hurlé : il le rejoint sur la même proie.</summary>
        public void JoinHunt(MonsterAI caller)
        {
            if (caller == null || caller.target == null || IsDead) return;
            target = caller.target;
            targetHealth = caller.targetHealth;
            targetNpc = caller.targetNpc;
            targetAnimal = caller.targetAnimal;
            CurrentState = State.Chase;
            CharacterActions.Trigger(this, ActionType.Roar, target.gameObject);
        }

        /// <summary>La meute encercle : chacun vise un côté différent de la proie avant de mordre.</summary>
        private Vector3 ChasePoint(float distToTarget)
        {
            if (string.IsNullOrEmpty(packId) || distToTarget < 3.5f) return target.position;
            int index = 0;
            foreach (var m in All)
                if (m != null && m != this && m.packId == packId && m.target == target && !m.IsDead &&
                    m.GetInstanceID() < GetInstanceID()) index++;
            if (index == 0) return target.position;
            float angle = (index % 2 == 1 ? 1f : -1f) * (50f + 35f * ((index - 1) / 2));
            Vector3 fromTarget = transform.position - target.position;
            fromTarget.y = 0f;
            Vector3 side = Quaternion.Euler(0f, angle, 0f) * (fromTarget.sqrMagnitude > 0.01f ? fromTarget.normalized : Vector3.forward);
            return target.position + side * 2.4f;
        }

        // ================================================================== Le coup (annoncé)

        private void StartWindup()
        {
            CurrentState = State.Windup;
            stateTimer = attackWindup;
            CharacterActions.Trigger(this, ActionType.WindUp, target != null ? target.gameObject : null);
            if (attackWindup <= 0f) Strike(FlatDistance(transform.position, target.position));
        }

        private void Strike(float distToTarget)
        {
            CurrentState = State.Recover;
            stateTimer = attackCooldown;
            LastAttackTime = Time.time;
            CharacterActions.Trigger(this, ActionType.Attack, target != null ? target.gameObject : null);
            StartCoroutine(Punch(1.12f));
            // Esquivé : la proie a reculé pendant la préparation.
            if (target == null || distToTarget > attackRange * 1.35f) return;
            HitTarget(Damage);
        }

        private void HitTarget(float damage)
        {
            if (targetHealth == null) return;
            targetHealth.TakeDamage(damage, gameObject);
            // Morsure venimeuse (loups des rochers, araignées) : le joueur peut être empoisonné.
            if (poisonChance > 0f && targetNpc == null && targetAnimal == null && Random.value < poisonChance)
                PlayerBuffs.Of(targetHealth)?.Poison(poisonHours);
        }

        // ================================================================== Attaques spéciales

        private bool CanUseSpecial(float distToTarget)
        {
            if (special == SpecialAttack.None || Time.time < nextSpecial) return false;
            if (special == SpecialAttack.GroundSlam) return distToTarget <= specialRadius * 0.9f;
            if (special == SpecialAttack.Web && (targetNpc != null || targetAnimal != null)) return false; // la toile, c'est pour les joueurs
            return distToTarget >= specialMinRange && distToTarget <= specialMaxRange;
        }

        private void StartSpecial()
        {
            CurrentState = State.Special;
            specialPhase = 0;
            specialHit = false;
            stateTimer = specialWindup;
            GameObject prey = target != null ? target.gameObject : null;
            // La préparation, bien visible : c'est le moment de s'écarter.
            switch (special)
            {
                case SpecialAttack.Charge: CharacterActions.Trigger(this, ActionType.WindUp, prey); break;  // il gratte le sol
                case SpecialAttack.GroundSlam: CharacterActions.Trigger(this, ActionType.RearUp, prey); break; // il lève les bras
                case SpecialAttack.Pounce: CharacterActions.Trigger(this, ActionType.WindUp, prey); break;  // il se ramasse
                case SpecialAttack.Web: CharacterActions.Trigger(this, ActionType.WindUp, prey); break;
                case SpecialAttack.Drop: CharacterActions.Trigger(this, ActionType.SpinWeb, prey); break;   // elle grimpe au plafond
            }
        }

        private void UpdateSpecial(float dt, bool hasTarget, float distToTarget)
        {
            if (specialPhase == 0)
            {
                if (!hasTarget) { EndSpecial(); return; }
                Move(Vector3.zero, 0f);
                Face(target.position);
                stateTimer -= dt;
                if (stateTimer > 0f) return;
                ExecuteSpecial(distToTarget);
                return;
            }

            stateTimer -= dt;
            switch (special)
            {
                case SpecialAttack.Pounce:
                    Move(specialDir, ChaseSpeed * 2.6f);
                    if (!specialHit && hasTarget && FlatDistance(transform.position, target.position) <= attackRange)
                    {
                        specialHit = true;
                        LastAttackTime = Time.time;
                        HitTarget(Damage * specialDamageMultiplier);
                    }
                    if (stateTimer <= 0f || specialHit) EndSpecial();
                    break;

                case SpecialAttack.Charge:
                    Face(transform.position + specialDir);
                    Move(specialDir, ChaseSpeed * chargeSpeedMultiplier);
                    if (hasTarget && FlatDistance(transform.position, target.position) <= Mathf.Max(1.6f, attackRange))
                    {
                        LastAttackTime = Time.time;
                        HitTarget(Damage * specialDamageMultiplier);
                        Shove(target, specialDir, knockbackForce);
                        EndSpecial();
                        break;
                    }
                    // Percute un obstacle (arbre, rocher) : il reste étourdi.
                    if (Time.time >= chargeCheckAt)
                    {
                        float expected = ChaseSpeed * chargeSpeedMultiplier * 0.2f;
                        bool blocked = FlatDistance(transform.position, chargeCheckPos) < expected * 0.3f;
                        chargeCheckPos = transform.position;
                        chargeCheckAt = Time.time + 0.2f;
                        if (blocked)
                        {
                            nextSpecial = Time.time + specialCooldown;
                            Stun(stunSeconds);
                            if (!string.IsNullOrEmpty(stunMessage)) MessageLog.Add(stunMessage, MessageLog.Good);
                            break;
                        }
                    }
                    if (stateTimer <= 0f) EndSpecial();
                    break;

                case SpecialAttack.Drop:
                    if (stateTimer > 0f) break;
                    // Elle retombe du plafond, sur sa proie.
                    if (hasTarget)
                    {
                        Vector2 o = Random.insideUnitCircle * 0.8f;
                        Teleport(target.position + new Vector3(o.x, 0f, o.y));
                    }
                    SetVisible(true);
                    LastAttackTime = Time.time;
                    CharacterActions.Trigger(this, ActionType.DropDown, target != null ? target.gameObject : null);
                    AreaDamage(specialRadius, Damage * specialDamageMultiplier);
                    EndSpecial();
                    break;

                default:
                    EndSpecial();
                    break;
            }
        }

        private void ExecuteSpecial(float distToTarget)
        {
            specialPhase = 1;
            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            specialDir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            GameObject prey = target.gameObject;

            switch (special)
            {
                case SpecialAttack.Pounce:
                    CharacterActions.Trigger(this, ActionType.Pounce, prey);
                    stateTimer = 0.45f;
                    break;

                case SpecialAttack.Charge:
                    CharacterActions.Trigger(this, ActionType.Charge, prey);
                    stateTimer = chargeDistance / Mathf.Max(0.1f, ChaseSpeed * chargeSpeedMultiplier);
                    chargeCheckPos = transform.position;
                    chargeCheckAt = Time.time + 0.25f;
                    break;

                case SpecialAttack.GroundSlam:
                    LastAttackTime = Time.time;
                    CharacterActions.Trigger(this, ActionType.Attack, prey);
                    StartCoroutine(Punch(1.2f));
                    AreaDamage(specialRadius, Damage * specialDamageMultiplier);
                    EndSpecial();
                    break;

                case SpecialAttack.Web:
                    CharacterActions.Trigger(this, ActionType.SpinWeb, prey);
                    var buffs = PlayerBuffs.Of(targetHealth);
                    if (buffs != null && distToTarget <= specialMaxRange * 1.2f)
                    {
                        buffs.Add("toile", 0.2f); // quelques secondes : on avance à peine
                        if (Time.time >= nextWebMessage)
                        {
                            nextWebMessage = Time.time + 10f;
                            MessageLog.Add($"{displayName} vous englue dans sa toile : vous avancez à peine !", MessageLog.Warning);
                        }
                    }
                    EndSpecial();
                    break;

                case SpecialAttack.Drop:
                    SetVisible(false);   // elle disparaît dans l'ombre du plafond...
                    controller.enabled = false;
                    stateTimer = 1.6f;
                    break;
            }
        }

        private void EndSpecial()
        {
            if (special == SpecialAttack.Drop && !controller.enabled) SetVisible(true);
            nextSpecial = Time.time + specialCooldown;
            specialPhase = 0;
            CurrentState = State.Recover;
            stateTimer = attackCooldown * 0.8f;
        }

        /// <summary>Coup qui touche tout ce qui est autour : le joueur, un PNJ exposé, une bête du village.</summary>
        private void AreaDamage(float radius, float damage)
        {
            Vector3 center = transform.position;
            if (player != null && playerHealth != null && !playerHealth.IsDead && FlatDistance(center, player.position) <= radius)
            {
                playerHealth.TakeDamage(damage, gameObject);
                Shove(player, player.position - center, knockbackForce);
                if (poisonChance > 0f && Random.value < poisonChance) PlayerBuffs.Of(playerHealth)?.Poison(poisonHours);
            }
            foreach (var npc in NPCAgent.All)
                if (npc != null && npc.Exposed && !npc.Hidden && FlatDistance(center, npc.transform.position) <= radius)
                    npc.Health.TakeDamage(damage, gameObject);
            foreach (var animal in FarmAnimal.All)
                if (animal != null && animal.IsPrey && FlatDistance(center, animal.transform.position) <= radius)
                    animal.HealthComponent.TakeDamage(damage, gameObject);
        }

        /// <summary>Bouscule quelqu'un (le joueur recule de quelques pas).</summary>
        private static void Shove(Transform who, Vector3 direction, float force)
        {
            if (who == null || force <= 0f) return;
            var cc = who.GetComponent<CharacterController>();
            if (cc == null || !cc.enabled) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            cc.Move(direction.normalized * force * 0.35f + Vector3.up * 0.05f);
        }

        // ================================================================== Étourdi, poison, bousculade (armes du joueur)

        private void Stun(float seconds)
        {
            if (CurrentState == State.Dead || CurrentState == State.Downed || CurrentState == State.Dormant) return;
            if (special == SpecialAttack.Drop && !controller.enabled) SetVisible(true);
            CurrentState = State.Stunned;
            stateTimer = seconds;
            HealthComponent.damageTakenMultiplier = baseDamageTaken * stunnedDamageMultiplier;
            CharacterActions.Trigger(this, ActionType.Stunned);
        }

        /// <summary>Une arme qui renverse (Défense de Grondefer) : il recule et reste un instant étourdi.</summary>
        public void Knockback(Vector3 from, float force, float stun)
        {
            if (IsDead || CurrentState == State.Downed) return;
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            if (controller.enabled && dir.sqrMagnitude > 0.01f) controller.Move(dir.normalized * force * 0.25f);
            if (stun > 0f) Stun(stun);
        }

        /// <summary>Une arme empoisonnée (Croc-Venin) : il perd de la vie pendant quelques secondes.</summary>
        public void ApplyPoison(float damagePerSecond, float seconds, GameObject source)
        {
            if (IsDead) return;
            poisonDps = Mathf.Max(poisonDps, damagePerSecond);
            poisonUntil = Mathf.Max(poisonUntil, Time.time + seconds);
            poisoner = source;
        }

        private void TickPoison(float dt)
        {
            if (poisonDps <= 0f) return;
            if (Time.time >= poisonUntil) { poisonDps = 0f; return; }
            if (poisoner != null) LastAttacker = poisoner;
            HealthComponent.Drain(poisonDps * dt);
        }

        // ================================================================== La Reine appelle ses petits

        private void TickSummon()
        {
            if (minionTemplate == null || !IsInCombat || Time.time < nextSummon) return;
            minions.RemoveAll(m => m == null || m.CurrentState == State.Dead);
            if (minions.Count >= maxMinions) return;
            nextSummon = Time.time + summonCooldown;
            Vector2 o = Random.insideUnitCircle.normalized * 2.5f;
            var go = Instantiate(minionTemplate, transform.position + new Vector3(o.x, 0.2f, o.y), Quaternion.identity);
            go.SetActive(true);
            var minion = go.GetComponent<MonsterAI>();
            if (minion == null) return;
            minion.respawns = false;
            minion.SetHome(transform.position);
            minions.Add(minion);
            minion.JoinHunt(this);
            CharacterActions.Trigger(this, ActionType.Roar);
        }

        // ================================================================== Déplacement

        /// <summary>Avance vers la cible (pas de côté s'il est bloqué). Retourne true une fois arrivé.</summary>
        private bool MoveTowards(Vector3 destination, float speed)
        {
            Vector3 toTarget = destination - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.6f)
            {
                Move(Vector3.zero, 0f);
                return true;
            }
            Vector3 dir = toTarget.normalized;
            if (Time.time < detourUntil) dir = detourDir;
            else
            {
                // Bloqué (arbre, rocher, mur) ? Un pas de côté, alternativement à droite et à gauche.
                float moved = FlatDistance(transform.position, lastMovePosition);
                stuckTime = moved < speed * Time.deltaTime * 0.25f ? stuckTime + Time.deltaTime : 0f;
                if (stuckTime > 0.5f)
                {
                    stuckTime = 0f;
                    detourSide = -detourSide;
                    detourDir = (Vector3.Cross(Vector3.up, dir) * detourSide - dir * 0.15f).normalized;
                    detourUntil = Time.time + 0.7f;
                    dir = detourDir;
                }
            }
            lastMovePosition = transform.position;
            Face(transform.position + dir);
            Move(dir, speed);
            return false;
        }

        private void Move(Vector3 direction, float speed)
        {
            if (!controller.enabled) return;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void Face(Vector3 point)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        }

        private void Teleport(Vector3 position)
        {
            bool was = controller.enabled;
            controller.enabled = false;
            transform.position = position + Vector3.up * 0.1f;
            verticalVelocity = 0f;
            controller.enabled = was;
            lastMovePosition = transform.position;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ================================================================== Fuir

        private void StartFlee()
        {
            fled = true;
            CurrentState = State.Flee;
            stateTimer = fleeSeconds;
            CharacterActions.Trigger(this, ActionType.Flee);
        }

        // ================================================================== La nuit : sortir du sol, y retourner

        private void GoDormant(bool animate)
        {
            if (animate) CharacterActions.Trigger(this, ActionType.Despawn);
            ClearTarget();
            CurrentState = State.Dormant;
            SetVisible(false);
            Teleport(home);
        }

        private void Wake()
        {
            HealthComponent.ResetHealth();
            HealthComponent.cannotDie = reviveOnce;
            revived = false;
            fled = false;
            Teleport(home);
            SetVisible(true);
            CurrentState = State.Idle;
            stateTimer = Random.Range(1f, 3f);
            CharacterActions.Trigger(this, ActionType.RiseFromGround);
        }

        // ================================================================== Dégâts & mort

        private void OnHurt(float amount, GameObject source)
        {
            if (source != null) LastAttacker = source;

            // À terre : on l'achève.
            if (CurrentState == State.Downed)
            {
                pendingKill = true;
                return;
            }
            // Première « mort » d'un squelette : il s'effondre... et se relèvera si on ne l'achève pas.
            if (reviveOnce && !revived && HealthComponent.Current <= 1.01f)
            {
                CurrentState = State.Downed;
                stateTimer = reviveDelay;
                CharacterActions.Trigger(this, ActionType.Die);
                if (Time.time >= nextDownedMessage)
                {
                    nextDownedMessage = Time.time + 30f;
                    MessageLog.Add($"{displayName} s'effondre... Achevez-le avant qu'il ne se relève !", MessageLog.Warning);
                }
                return;
            }

            // Un monstre frappé riposte contre celui qui l'a frappé, même s'il n'avait rien vu (le sanglier, l'ours aussi).
            // (Un joueur qui frappe un loup en train d'attaquer le marchand détourne son attention : c'est le sauvetage.)
            bool busyWithOther = (targetNpc != null || targetAnimal != null) && source != null && source.CompareTag("Player");
            if (CurrentState == State.Idle || CurrentState == State.Wander || CurrentState == State.Warn ||
                CurrentState == State.Return || busyWithOther)
            {
                Health sourceHealth = source != null ? source.GetComponent<Health>() : null;
                if (sourceHealth != null) SetTarget(source.transform, sourceHealth, source.GetComponent<NPCAgent>());
                else if (player != null) SetTarget(player, playerHealth, null);
                if (CurrentState == State.Return && fled) { CurrentState = State.Flee; stateTimer = fleeSeconds; }
                else SpotTarget();
            }
            StartCoroutine(Punch(0.88f));
        }

        private void Revive()
        {
            revived = true;
            HealthComponent.cannotDie = false;
            HealthComponent.SetCurrent(HealthComponent.Max * 0.5f);
            CharacterActions.Trigger(this, ActionType.RiseFromGround);
            CurrentState = TargetValid() ? State.Chase : State.Idle;
            stateTimer = 1f;
        }

        private void Die()
        {
            CurrentState = State.Dead;
            ClearTarget();
            poisonDps = 0f;
            HealthComponent.damageTakenMultiplier = baseDamageTaken;
            MessageLog.Add($"{displayName} vaincu !", MessageLog.Good);
            DropLoot();
            OnKilled?.Invoke(LastAttacker);
            HuntRecords.ReportKill(displayName, LastAttacker, transform.position); // primes du chasseur
            Bestiary.RecordKill(this, LastAttacker);                                // le bestiaire du Livre
            AnyKilled?.Invoke(this, LastAttacker);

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

            Teleport(home);
            ClearTarget();
            HealthComponent.ResetHealth();
            HealthComponent.cannotDie = reviveOnce;
            revived = false;
            fled = false;
            SetVisible(true);
            CurrentState = State.Idle;
            stateTimer = 2f;
            CharacterActions.Trigger(this, ActionType.Spawn);
            if (nightOnly && !DayNightCycle.IsNight) GoDormant(false);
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
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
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
