using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Les animaux du village (voir docs/07_PNJ_ET_MARCHAND.md, partie « Les animaux du village »).
    ///
    ///   Poules, coq : picorent autour du poulailler, pondent un œuf chaque matin (le coq chante à l'aube),
    ///                 accourent au grain, rentrent à la nuit. Hors du poulailler, un loup peut en emporter une
    ///                 (une autre arrive trois jours plus tard).
    ///   Chien (Croc) : suit son maître, dort devant sa porte, ABOIE quand un monstre approche du village.
    ///                 Caresse-le, donne-lui de la viande : attaché à toi, il t'accompagne en expédition (jusqu'à la nuit).
    ///   Vache (Brune) : broute dans son enclos, rentre à l'étable le soir ; le fermier la trait le matin.
    ///   Âne (Pâquerette) : attend près de l'étal de son maître, tire la charrette pendant ses voyages.
    ///   Chat (Mistigri) : dort près de l'âtre de l'auberge le jour, rôde dans le village la nuit.
    ///
    /// Tous : rentrent à l'abri à la cloche ou quand le chien aboie. Ils ne meurent pas ; blessé, un animal rentre chez
    /// son maître (une poule, elle, est emportée). Un joueur qui les frappe fâche leur maître ; un joueur qui tue le loup
    /// qui les attaque est remercié.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class FarmAnimal : MonoBehaviour, IInteractable
    {
        public enum Kind { Chicken, Rooster, Dog, Cow, Donkey, Cat }

        public static readonly List<FarmAnimal> All = new List<FarmAnimal>();

        [Header("Identité")]
        public Kind kind = Kind.Chicken;
        [Tooltip("Identifiant stable (sauvegarde).")]
        public string animalId = "animal";
        public string displayName = "Poule";
        [Tooltip("Coché : un nom propre (« Croc »). Sinon : « une poule ».")]
        public bool properName;
        [Tooltip("Son maître (il réagit quand on le frappe, l'attaque ou le sauve).")]
        public VillagerBrain owner;

        [Header("Lieux")]
        [Tooltip("Là où il vit le jour (poulailler, enclos, poteau près de l'étal, niche).")]
        public Vector3 home;
        [Tooltip("Son abri pour la nuit (poulailler, étable, écurie). Vide = « home ».")]
        public Vector3 shelter;
        public float wanderRadius = 3f;
        public float walkSpeed = 0.8f;
        public float runSpeed = 2.6f;
        public Vector3 villageCenter;

        [Header("Poules")]
        [Tooltip("Le champ du fermier : la poule y pond ses œufs (le nid du poulailler).")]
        public VillageField nest;

        [Header("Chien")]
        [Tooltip("Il aboie quand un monstre est à cette distance de lui (de nuit : plus loin, il veille).")]
        public float barkRadius = 28f;
        public float barkCooldown = 3.5f;
        [Tooltip("Au village, il n'aboie que contre ce qui s'approche du village (pas contre les loups au fond de la forêt).")]
        public float villageWatchRadius = 45f;
        [Tooltip("Attachement (0 à 1) à partir duquel il accepte de suivre un joueur en expédition.")]
        [Range(0f, 1f)] public float bondToFollow = 0.6f;

        [Header("Âne")]
        [Tooltip("La charrette (visible seulement pendant les voyages de son maître).")]
        public GameObject cart;

        [Header("Chat")]
        [Tooltip("Près de l'âtre de l'auberge (le jour).")]
        public Vector3 insideSpot;
        [Tooltip("Devant la porte de l'auberge (il entre et sort par là).")]
        public Vector3 doorSpot;

        // ------------------------------------------------------------------ Événements partagés (le chien)

        /// <summary>Le chien aboie contre un monstre.</summary>
        public static event Action<FarmAnimal, MonsterAI> Barked;
        /// <summary>Jusqu'à quand (Time.time) le village est sur ses gardes après les aboiements.</summary>
        public static float AlertUntil;
        public static bool Alert => Time.time < AlertUntil;
        /// <summary>Où était le chien quand il a aboyé (on l'entend à une cinquantaine de mètres).</summary>
        public static Vector3 AlertFrom;
        public static bool HeardFrom(Vector3 where) => Alert && NPCAgent.FlatDistance(where, AlertFrom) < 50f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            Barked = null;
            AlertUntil = 0f;
        }

        // ------------------------------------------------------------------ État public

        public Health HealthComponent { get; private set; }
        /// <summary>Rentré dans son abri (invisible, intouchable).</summary>
        public bool Inside { get; private set; }
        /// <summary>Une poule emportée par un loup (une autre reviendra).</summary>
        public bool Lost => lostUntilDay >= 0;
        public bool Injured => NPCAgent.Now < injuredUntil;
        /// <summary>Le joueur qu'il accompagne en expédition (le chien).</summary>
        public Transform Following { get; private set; }

        /// <summary>« Croc » ou « une poule » (dans les phrases).</summary>
        public string TheName => properName ? displayName : (kind == Kind.Rooster ? "le coq" : "une " + displayName.ToLower());

        /// <summary>Une proie pour les loups : sans la protection de son abri ni du village.</summary>
        public bool IsPrey
        {
            get
            {
                if (Inside || Lost || HealthComponent == null || HealthComponent.Normalized <= 0.3f) return false;
                switch (kind)
                {
                    case Kind.Chicken:
                    case Kind.Rooster: return true;                                     // le poulailler est au bord des champs
                    case Kind.Donkey: return owner != null && owner.Traveling && owner.Exposed; // sur la route avec la charrette
                    case Kind.Dog: return Following != null && NPCAgent.FlatDistance(transform.position, villageCenter) > 30f;
                }
                return false;
            }
        }

        // ------------------------------------------------------------------ Interne

        private CharacterController controller;
        private Renderer[] renderers;
        private Transform player;
        private Vector3 target;
        private bool hasTarget, running, indoors;
        private float waitUntil, comeUntil, holdUntil, nextBark, nextBarkLog, nextThink, verticalVelocity;
        private float injuredUntil = -1f, followUntil;
        private int lostUntilDay = -1, laidDay = -1, crowDay = -1;
        private readonly Dictionary<string, float> bonds = new Dictionary<string, float>();
        private readonly Dictionary<string, int> pettedDay = new Dictionary<string, int>();
        private readonly Dictionary<string, int> fedDay = new Dictionary<string, int>();
        private readonly HashSet<MonsterAI> attackers = new HashSet<MonsterAI>();

        private static bool Night => NPCAgent.IsBetween(NPCAgent.Hour, 20.5f, 6.5f);
        private Vector3 Shelter => shelter == Vector3.zero ? home : shelter;
        private bool Danger => AlarmBell.Alarm || HeardFrom(transform.position);

        // ================================================================== Mise en place

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            HealthComponent = GetComponent<Health>();
            HealthComponent.cannotDie = true;
            HealthComponent.protectedFromPlayers = true;
            HealthComponent.OnProtectedHit += OnHitByPlayer;
            HealthComponent.OnDamaged += OnHurt;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void OnDestroy()
        {
            if (HealthComponent != null)
            {
                HealthComponent.OnProtectedHit -= OnHitByPlayer;
                HealthComponent.OnDamaged -= OnHurt;
            }
            ForgetAttackers();
        }

        private void Start()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            if (home == Vector3.zero) home = transform.position;
            waitUntil = Time.time + Random.Range(0.5f, 3f);
            if (cart != null) cart.SetActive(false);
        }

        // ================================================================== Comportement

        private void Update()
        {
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.4f;
                if (player == null)
                {
                    var p = GameObject.FindGameObjectWithTag("Player");
                    if (p != null) player = p.transform;
                }
                TrackAttackers();
                switch (kind)
                {
                    case Kind.Chicken:
                    case Kind.Rooster: ThinkChicken(); break;
                    case Kind.Dog: ThinkDog(); break;
                    case Kind.Cow: ThinkCow(); break;
                    case Kind.Donkey: ThinkDonkey(); break;
                    case Kind.Cat: ThinkCat(); break;
                }
            }
            Move();
        }

        /// <summary>Va à son abri et y entre (invisible) en arrivant. Retourne true une fois dedans.</summary>
        private bool GoInside(bool run)
        {
            if (Inside) return true;
            if (NPCAgent.FlatDistance(transform.position, Shelter) > 0.6f)
            {
                GoTo(Shelter, run);
                return false;
            }
            SetInside(true);
            return true;
        }

        /// <summary>Se promène autour d'un point, et fait de temps en temps son geste (picorer, brouter).</summary>
        private void Wander(Vector3 center, float radius, ActionType idleAction, float minWait, float maxWait)
        {
            if (hasTarget || Time.time < waitUntil) return;
            if (idleAction != ActionType.None && Random.value < 0.5f) CharacterActions.Trigger(this, idleAction);
            Vector2 offset = Random.insideUnitCircle * radius;
            GoTo(center + new Vector3(offset.x, 0f, offset.y), false);
            waitUntil = Time.time + Random.Range(minWait, maxWait);
        }

        /// <summary>Guéri : sa vie revient (une seule fois, à la fin de la blessure).</summary>
        private void HealIfRecovered()
        {
            if (injuredUntil <= 0f || Injured) return;
            injuredUntil = -1f;
            HealthComponent.ResetHealth();
        }

        // ---------------------------------------------------------------- Poules et coq

        private void ThinkChicken()
        {
            // Emportée par un loup : une autre poule arrive au poulailler quelques jours plus tard.
            if (Lost)
            {
                if (NPCAgent.Day < lostUntilDay) return;
                lostUntilDay = -1;
                HealthComponent.ResetHealth();
                Teleport(Shelter);
                SetInside(false);
                if (owner != null) MessageLog.Add($"{Capitalized(TheName)} est arrivée au poulailler de {owner.npcName}.", MessageLog.Good);
                return;
            }

            if ((Night || Danger) && Time.time >= comeUntil)
            {
                GoInside(Danger);
                return;
            }
            if (Inside)
            {
                SetInside(false);
                // Le matin, en sortant : la poule a pondu.
                if (kind == Kind.Chicken && laidDay != NPCAgent.Day && nest != null)
                {
                    laidDay = NPCAgent.Day;
                    nest.AddNestEgg();
                }
            }
            if (kind == Kind.Rooster && crowDay != NPCAgent.Day && NPCAgent.IsBetween(NPCAgent.Hour, 6f, 8f))
            {
                crowDay = NPCAgent.Day;
                CharacterActions.Trigger(this, ActionType.Crow);
                if (player != null && NPCAgent.FlatDistance(player.position, transform.position) < 60f)
                    MessageLog.Add("Cocorico ! Le coq salue l'aube.", new Color(0.95f, 0.9f, 0.7f));
            }
            if (Time.time < comeUntil) return; // elle court vers le grain

            Wander(home, wanderRadius, ActionType.Peck, 2f, 6f);
        }

        // ---------------------------------------------------------------- Le chien

        private void ThinkDog()
        {
            if (Injured)
            {
                StopFollowing(null);
                if (NPCAgent.FlatDistance(transform.position, home) > 1f) GoTo(home, false);
                return;
            }
            HealIfRecovered();

            // Monstre en vue : il aboie, tourné vers lui (au village : seulement ce qui s'approche du village).
            MonsterAI threat = NearestMonster(Night ? barkRadius * 1.3f : barkRadius, Following == null);
            if (threat != null)
            {
                Bark(threat);
                if (Following == null) return;
            }

            // En expédition avec un joueur.
            if (Following != null)
            {
                Health playerHealth = Following.GetComponent<Health>();
                if (Night || NPCAgent.Now > followUntil || playerHealth == null || playerHealth.IsDead)
                {
                    StopFollowing(Night ? $"La nuit tombe : {displayName} rentre chez {OwnerName}." : $"{displayName} rentre chez {OwnerName}.");
                    return;
                }
                float d = NPCAgent.FlatDistance(transform.position, Following.position);
                if (d > 90f) Teleport(Following.position - Following.forward * 3f); // il retrouve votre piste
                else if (d > 3.5f) GoTo(Following.position - Following.forward * 2.2f + Following.right * 1.2f, d > 7f);
                return;
            }

            // La nuit, ou son maître est rentré : il se couche devant la niche.
            bool ownerAround = owner != null && !owner.Hidden && !owner.Sleeping && !owner.Exposed;
            if (Night || !ownerAround)
            {
                if (NPCAgent.FlatDistance(transform.position, home) > 1f) GoTo(home, false);
                return;
            }

            // Le jour : il suit son maître de loin.
            float distance = NPCAgent.FlatDistance(transform.position, owner.transform.position);
            if (distance > 6f)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * 2.2f;
                GoTo(owner.transform.position + new Vector3(offset.x, 0f, offset.y), distance > 10f);
            }
            else if (distance < 4f) Wander(owner.transform.position, 3f, ActionType.None, 3f, 7f);
        }

        private void Bark(MonsterAI threat)
        {
            hasTarget = false;
            Vector3 to = threat.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 0.5f);
            if (Time.time < nextBark) return;
            nextBark = Time.time + barkCooldown;
            CharacterActions.Trigger(this, ActionType.Bark, threat.gameObject);
            AlertUntil = Time.time + 20f;
            AlertFrom = transform.position;
            Barked?.Invoke(this, threat);
            if (Time.time < nextBarkLog) return;
            nextBarkLog = Time.time + 45f;
            // 🌐 En multijoueur : entendu par les joueurs proches.
            MessageLog.Add(Following != null
                               ? $"{displayName} grogne et aboie vers {Direction(threat.transform.position, transform.position)} : {threat.displayName} approche !"
                               : $"{displayName} aboie vers {Direction(threat.transform.position, villageCenter)} : quelque chose approche du village !",
                           MessageLog.Warning);
        }

        private MonsterAI NearestMonster(float radius, bool onlyNearVillage)
        {
            MonsterAI nearest = null;
            float best = radius;
            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead) continue;
                // Un sanglier qui fouille la terre ne menace personne : il n'aboie que s'il charge.
                if (monster.temper == MonsterAI.Temper.Passive && !monster.IsInCombat) continue;
                if (onlyNearVillage && NPCAgent.FlatDistance(villageCenter, monster.transform.position) > villageWatchRadius) continue;
                float d = NPCAgent.FlatDistance(transform.position, monster.transform.position);
                if (d < best)
                {
                    best = d;
                    nearest = monster;
                }
            }
            return nearest;
        }

        private static string Direction(Vector3 where, Vector3 from)
        {
            Vector3 d = where - from;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.z)) return d.x > 0f ? "l'est" : "l'ouest";
            return d.z > 0f ? "le nord" : "le sud";
        }

        private void StopFollowing(string message)
        {
            if (Following == null) return;
            Following = null;
            if (!string.IsNullOrEmpty(message)) MessageLog.Add(message, new Color(0.85f, 0.8f, 1f));
        }

        // ---------------------------------------------------------------- La vache

        private void ThinkCow()
        {
            if (Night || Danger || Injured)
            {
                GoInside(Danger);
                return;
            }
            if (Inside)
            {
                HealIfRecovered();
                SetInside(false);
            }
            if (Time.time < holdUntil) { hasTarget = false; return; } // on la trait : elle ne bouge pas
            Wander(home, wanderRadius, ActionType.Graze, 6f, 14f);
        }

        // ---------------------------------------------------------------- L'âne

        private void ThinkDonkey()
        {
            bool trip = owner != null && owner.Traveling && !owner.Injured && !Injured;
            if (cart != null && cart.activeSelf != (trip && !Inside)) cart.SetActive(trip && !Inside);

            if (Injured)
            {
                GoInside(true);
                return;
            }
            if (Inside) HealIfRecovered();

            // En voyage : il tire la charrette derrière son maître (et disparaît avec lui au loin, hors de la carte).
            if (trip)
            {
                if (owner.Hidden)
                {
                    if (!Inside) SetInside(true);
                    return;
                }
                Vector3 behind = owner.transform.position - owner.transform.forward * 2.2f;
                if (Inside)
                {
                    Teleport(behind);
                    SetInside(false);
                }
                float d = NPCAgent.FlatDistance(transform.position, owner.transform.position);
                if (d > 40f) Teleport(behind);
                else if (d > 3f) GoTo(behind, d > 6f);
                return;
            }

            if (Night || Danger)
            {
                GoInside(Danger);
                return;
            }
            if (Inside)
            {
                Teleport(Shelter);
                SetInside(false);
            }
            Wander(home, wanderRadius, ActionType.Graze, 8f, 16f);
        }

        // ---------------------------------------------------------------- Le chat

        private void ThinkCat()
        {
            // Le jour (et au moindre danger) : près de l'âtre de l'auberge. La nuit : il rôde dans le village.
            bool wantsIn = !Night || Danger || Injured;
            if (wantsIn)
            {
                if (!indoors)
                {
                    if (NPCAgent.FlatDistance(transform.position, doorSpot) > 0.7f) { GoTo(doorSpot, Danger); return; }
                    Teleport(insideSpot); // il passe la porte
                    indoors = true;
                }
                HealIfRecovered();
                Wander(insideSpot, 0.8f, ActionType.Purr, 15f, 40f);
                return;
            }
            if (indoors)
            {
                Teleport(doorSpot);
                indoors = false;
            }
            Wander(home, wanderRadius, ActionType.Peck, 4f, 10f); // il bondit sur les souris
        }

        // ================================================================== Ordres (le fermier)

        /// <summary>Accourt vers ce point (le grain jeté par le fermier) et y reste un moment.</summary>
        public void ComeTo(Vector3 where, float seconds)
        {
            if (Lost || Night) return;
            if (Inside) SetInside(false);
            Vector2 offset = Random.insideUnitCircle * 1.2f;
            GoTo(where + new Vector3(offset.x, 0f, offset.y), true);
            comeUntil = Time.time + seconds;
        }

        /// <summary>Reste immobile un moment (la traite).</summary>
        public void HoldStill(float seconds)
        {
            hasTarget = false;
            holdUntil = Time.time + seconds;
        }

        private void GoTo(Vector3 point, bool run)
        {
            target = point;
            hasTarget = true;
            running = run;
        }

        private void SetInside(bool value)
        {
            Inside = value;
            hasTarget = false;
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                if (r != null) r.enabled = !value;
            if (controller != null) controller.enabled = !value;
            if (value && cart != null) cart.SetActive(false);
        }

        private void Teleport(Vector3 position)
        {
            bool was = controller.enabled;
            controller.enabled = false;
            transform.position = position + Vector3.up * 0.05f;
            verticalVelocity = 0f;
            controller.enabled = was;
            hasTarget = false;
        }

        // ================================================================== Corps

        private void Move()
        {
            if (Inside || controller == null || !controller.enabled) return;

            Vector3 horizontal = Vector3.zero;
            if (hasTarget)
            {
                Vector3 to = target - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.3f) hasTarget = false;
                else
                {
                    Vector3 dir = to.normalized;
                    horizontal = dir * (running ? runSpeed : walkSpeed) * (Injured ? 0.6f : 1f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
                }
            }

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.deltaTime;
            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        // ================================================================== Les loups

        private void OnHurt(float amount, GameObject source)
        {
            MonsterAI monster = source != null ? source.GetComponent<MonsterAI>() : null;
            if (monster != null && attackers.Add(monster))
            {
                monster.OnKilled += OnAttackerKilled;
                if (owner != null) owner.OnAnimalAttacked(this, monster);
            }

            // Il fuit, loin de l'attaquant.
            Vector3 away = transform.position - (source != null ? source.transform.position : transform.position);
            away.y = 0f;
            GoTo(transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 6f, true);
            comeUntil = 0f;

            if (HealthComponent.Normalized > 0.3f) return;
            if (kind == Kind.Chicken || kind == Kind.Rooster)
            {
                // Emportée par le loup (une autre arrivera dans trois jours).
                lostUntilDay = NPCAgent.Day + 3;
                SetInside(true);
                ForgetAttackers();
                if (owner != null) owner.OnAnimalLost(this);
                return;
            }
            // Les autres ne meurent pas : blessés, ils rentrent chez leur maître.
            if (!Injured)
            {
                injuredUntil = NPCAgent.Now + 24f;
                StopFollowing(null);
                bool female = kind == Kind.Cow || kind == Kind.Donkey;
                MessageLog.Add($"{Capitalized(TheName)} est blessé{(female ? "e" : "")} et rentre chez {OwnerName}.", MessageLog.Bad);
            }
        }

        // Un joueur tue le loup qui l'attaquait : son maître le remercie.
        private void OnAttackerKilled(GameObject killer)
        {
            ForgetAttackers();
            if (killer == null || !killer.CompareTag("Player") || Lost) return;
            if (NPCAgent.FlatDistance(killer.transform.position, transform.position) > 35f) return;
            if (owner != null) owner.OnAnimalRescued(killer, this);
            else MessageLog.Add($"Vous avez sauvé {TheName} !", MessageLog.Good);
        }

        private void TrackAttackers()
        {
            if (attackers.Count == 0) return;
            attackers.RemoveWhere(m =>
            {
                if (m != null && !m.IsDead && m.IsInCombat && NPCAgent.FlatDistance(m.transform.position, transform.position) < 40f) return false;
                if (m != null) m.OnKilled -= OnAttackerKilled;
                return true;
            });
        }

        private void ForgetAttackers()
        {
            foreach (var m in attackers)
                if (m != null) m.OnKilled -= OnAttackerKilled;
            attackers.Clear();
        }

        private string OwnerName => owner != null ? owner.npcName : "son maître";

        private static string Capitalized(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ================================================================== Un joueur le frappe

        private void OnHitByPlayer(GameObject who)
        {
            // Il s'enfuit en piaillant (ou en jappant)... et le maître n'apprécie pas.
            Vector3 away = transform.position - (who != null ? who.transform.position : transform.position);
            away.y = 0f;
            GoTo(transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 4f, true);
            comeUntil = Time.time + 2f;
            if (kind == Kind.Dog && who != null) AddBond(NPCAgent.PlayerIdOf(who.transform), -0.3f);
            if (owner != null) owner.OnAnimalHit(who, this);
        }

        // ================================================================== Caresser, nourrir, emmener [E]

        private bool Petable => kind == Kind.Dog || kind == Kind.Cat || kind == Kind.Cow || kind == Kind.Donkey;

        public float BondOf(string playerId) => !string.IsNullOrEmpty(playerId) && bonds.TryGetValue(playerId, out float b) ? b : 0f;

        private void AddBond(string playerId, float delta)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            bonds[playerId] = Mathf.Clamp01(BondOf(playerId) + delta);
        }

        private static ItemData MeatIn(Inventory inventory)
        {
            if (inventory == null) return null;
            foreach (var id in new[] { "viande_cuite", "viande_crue", "viande_sechee" })
            {
                ItemData item = ContentRegistry.GetItem(id);
                if (item != null && inventory.Has(item)) return item;
            }
            return null;
        }

        private static bool Today(Dictionary<string, int> days, string id) =>
            !string.IsNullOrEmpty(id) && days.TryGetValue(id, out int d) && d == NPCAgent.Day;

        public bool CanInteract => Petable && !Inside && !Lost;

        public string Prompt
        {
            get
            {
                if (kind != Kind.Dog || player == null) return $"Caresser {displayName}";
                string id = NPCAgent.PlayerIdOf(player);
                if (Following == player) return $"Dire à {displayName} de rentrer chez {OwnerName}";
                if (Injured) return $"Caresser {displayName} (blessé)";
                if (BondOf(id) >= bondToFollow && !Night) return $"Emmener {displayName} en expédition (attachement {Mathf.RoundToInt(BondOf(id) * 100f)} %)";
                if (MeatIn(player.GetComponent<Inventory>()) != null && !Today(fedDay, id)) return $"Donner de la viande à {displayName}";
                return $"Caresser {displayName}";
            }
        }

        public void Interact(PlayerInteractor who)
        {
            if (who == null || !CanInteract) return;
            string id = NPCAgent.PlayerIdOf(who);
            hasTarget = false;
            Vector3 to = who.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);

            if (kind == Kind.Dog)
            {
                // Rentrer à la maison.
                if (Following == who.transform)
                {
                    StopFollowing($"{displayName} rentre chez {OwnerName}.");
                    return;
                }
                // L'emmener (attaché, de jour, pas blessé).
                if (BondOf(id) >= bondToFollow && !Night && !Injured)
                {
                    Following = who.transform;
                    followUntil = NPCAgent.Now + 16f;
                    CharacterActions.Trigger(who, ActionType.Pet, gameObject);
                    CharacterActions.Trigger(this, ActionType.Purr, who.gameObject);
                    MessageLog.Add($"{displayName} vous suit ! Il aboiera contre les monstres et rentrera chez {OwnerName} à la nuit tombée.", MessageLog.Good);
                    if (owner != null && !owner.Hidden && NPCAgent.FlatDistance(owner.transform.position, transform.position) < 20f)
                        owner.Say(AnimalLines.TakeCareOfDog(displayName));
                    return;
                }
                // Le nourrir (une fois par jour).
                var inventory = who.GetComponent<Inventory>();
                ItemData meat = MeatIn(inventory);
                if (meat != null && !Today(fedDay, id))
                {
                    inventory.Remove(meat, 1);
                    fedDay[id] = NPCAgent.Day;
                    AddBond(id, 0.15f);
                    CharacterActions.Trigger(who, ActionType.Pet, gameObject, meat);
                    CharacterActions.Trigger(this, ActionType.Purr, who.gameObject);
                    MessageLog.Add($"{displayName} dévore la viande et vous regarde avec adoration (attachement : {Mathf.RoundToInt(BondOf(id) * 100f)} %).", MessageLog.Good);
                    return;
                }
            }

            // Caresser (le maître apprécie, une fois par jour).
            CharacterActions.Trigger(who, ActionType.Pet, gameObject);
            CharacterActions.Trigger(this, ActionType.Purr, who.gameObject);
            bool first = !Today(pettedDay, id);
            if (first && !string.IsNullOrEmpty(id))
            {
                pettedDay[id] = NPCAgent.Day;
                if (kind == Kind.Dog) AddBond(id, 0.05f);
                if (owner != null) owner.AddTrust(id, 0.01f);
            }
            MessageLog.Add(AnimalLines.Petted(this, kind == Kind.Dog ? BondOf(id) : -1f), new Color(0.85f, 0.95f, 0.85f));
            if (first && owner != null && !owner.Hidden && !owner.Sleeping && NPCAgent.FlatDistance(owner.transform.position, transform.position) < 12f)
                owner.Say(AnimalLines.OwnerSeesPet(this));
        }

        // ================================================================== Sauvegarde (par le maître)

        public void Capture(List<string> notes)
        {
            notes.Add(FormattableString.Invariant($"bete:{animalId}:{lostUntilDay}:{laidDay}:{injuredUntil:0.##}"));
            foreach (var pair in bonds) notes.Add(FormattableString.Invariant($"lien:{animalId}:{pair.Key}:{pair.Value:0.###}"));
        }

        public void Restore(List<string> notes)
        {
            bonds.Clear();
            Following = null;
            foreach (var note in notes)
            {
                string[] parts = note.Split(':');
                if (parts.Length < 3 || parts[1] != animalId) continue;
                if (parts[0] == "bete" && parts.Length > 4)
                {
                    int.TryParse(parts[2], out lostUntilDay);
                    int.TryParse(parts[3], out laidDay);
                    float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out injuredUntil);
                }
                else if (parts[0] == "lien" && parts.Length > 3 &&
                         float.TryParse(parts[parts.Length - 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float bond))
                    bonds[string.Join(":", parts, 2, parts.Length - 3)] = Mathf.Clamp01(bond); // l'identifiant du joueur peut contenir « : »
            }
            if (Lost) SetInside(true);
            else if (Inside) SetInside(false);
        }
    }
}
