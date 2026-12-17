using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Socle commun à TOUS les PNJ (marchand, puis villageois, enfants, animaux...).
    ///
    ///   - identité (nom, rôle, genre, race) et personnalité ;
    ///   - besoins qui évoluent avec l'heure du jeu (faim, soif, fatigue) ;
    ///   - « cerveau » : choisit la meilleure activité (voir NPCActivity) et la déroule en coroutine ;
    ///   - « corps » : marche / court avec un CharacterController (contourne les obstacles simples) ;
    ///   - perception (joueur proche, monstres), confiance envers chaque joueur, bulles de dialogue ;
    ///   - peut rentrer chez lui (il disparaît dans sa maison) et ressortir.
    ///
    /// Performances : pas d'IA en ligne ni de NavMesh. Un PNJ loin du joueur réfléchit moins souvent.
    /// Une classe dérivée (ex : MerchantBrain) ajoute SES activités et SES réactions.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class NPCAgent : MonoBehaviour, IInteractable
    {
        public static readonly List<NPCAgent> All = new List<NPCAgent>();

        /// <summary>Affiche ce que pensent les PNJ au-dessus de leur tête (touche [F3]).</summary>
        public static bool DebugThoughts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            DebugThoughts = false;
        }

        [Header("Identité")]
        [Tooltip("Identifiant stable, utilisé par la sauvegarde.")]
        public string npcId = "pnj";
        public string npcName = "Villageois";
        public string role = "Villageois";
        public bool feminine;
        public string raceId = "humain";
        public NPCPersonality personality = new NPCPersonality();

        [Header("Maison")]
        [Tooltip("Point devant la porte (où il entre et sort).")]
        public Vector3 homeDoor;
        [Tooltip("Point à l'intérieur (il y est caché).")]
        public Vector3 homeInside;

        [Header("Déplacement")]
        public float walkSpeed = 1.7f;
        public float runSpeed = 4.2f;
        [Range(0.2f, 1f)] public float injuredSpeedFactor = 0.55f;

        [Header("Besoins (0 = satisfait, 1 = urgent)")]
        [Range(0f, 1f)] public float hunger = 0.25f;
        [Range(0f, 1f)] public float thirst = 0.2f;
        [Range(0f, 1f)] public float fatigue = 0.1f;
        [Tooltip("Augmentation par HEURE de jeu.")]
        public float hungerPerHour = 0.09f;
        public float thirstPerHour = 0.12f;
        public float fatiguePerHour = 0.05f;

        [Header("Réflexion (performances)")]
        public float thinkInterval = 1f;
        [Tooltip("Loin du joueur, le PNJ réfléchit moins souvent.")]
        public float farThinkInterval = 4f;
        public float farDistance = 60f;
        public float perceptionInterval = 0.5f;

        // ------------------------------------------------------------------ État

        public Health Health { get; private set; }
        public CharacterController Controller { get; private set; }
        public NPCSpeech Speech { get; private set; }

        /// <summary>Caché dans sa maison (ou loin hors de la carte) : invisible et intouchable.</summary>
        public bool Hidden { get; private set; }
        /// <summary>Hors de la protection du village : les monstres peuvent l'attaquer.</summary>
        public bool Exposed { get; set; }
        public bool Sleeping { get; set; }
        public bool IsMoving => moving;

        /// <summary>Blessé jusqu'à cette heure de jeu (heures depuis le jour 1).</summary>
        public float InjuredUntil { get; set; } = -1f;
        public bool Injured => InjuredUntil > Now;

        /// <summary>Point que le PNJ regarde quand il ne marche pas (ex : la place, depuis son étal).</summary>
        public Vector3? FacingPoint { get; set; }

        /// <summary>Détail affiché dans le debug [F3] (« ouvre l'étal », « en route »...).</summary>
        public string Note { get; set; }

        public NPCActivity CurrentActivity => current;
        public string Thought => (current != null ? current.Label : "Réfléchit") + (string.IsNullOrEmpty(Note) ? "" : " — " + Note);

        /// <summary>« e » au féminin (pour accorder les phrases : « blessé(e) »).</summary>
        public string E => feminine ? "e" : "";

        // ------------------------------------------------------------------ Temps du jeu

        public static float Hour => DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : (8f + Time.time / 30f) % 24f;
        public static int Day => DayNightCycle.Instance != null
            ? DayNightCycle.Instance.Day
            : 1 + Mathf.FloorToInt((8f + Time.time / 30f) / 24f);
        /// <summary>Heures de jeu écoulées depuis le début du jour 1.</summary>
        public static float Now => (Day - 1) * 24f + Hour;

        /// <summary>Heure comprise entre from et to (gère le passage de minuit : 21h → 6h).</summary>
        public static bool IsBetween(float hour, float from, float to) =>
            from <= to ? hour >= from && hour < to : hour >= from || hour < to;

        public static string HourText(float hour) => $"{Mathf.FloorToInt(hour)}h{Mathf.RoundToInt(hour % 1f * 60f):00}";

        // ------------------------------------------------------------------ Interne

        protected readonly List<NPCActivity> activities = new List<NPCActivity>();
        protected Transform Player { get; private set; }

        private NPCActivity current;
        private Coroutine routine;
        private float nextThink, nextPerceive, lastNow;
        private bool moving;
        private Vector3 moveTarget;
        private float moveSpeedNow;
        private Vector3 detourDir;
        private float detourUntil;
        private float verticalVelocity;
        private Transform attention;
        private float attentionUntil;
        private float nextHitComplaint;
        private Renderer[] renderers;
        private readonly Dictionary<string, float> trust = new Dictionary<string, float>();

        // ================================================================== Cycle de vie

        protected virtual void Awake()
        {
            Health = GetComponent<Health>();
            Controller = GetComponent<CharacterController>();
            Speech = GetComponent<NPCSpeech>();
            if (Speech == null) Speech = gameObject.AddComponent<NPCSpeech>();

            Health.OnDamaged += OnHurt;
            Health.OnProtectedHit += OnHitByPlayer;
        }

        protected virtual void OnDestroy()
        {
            if (Health != null)
            {
                Health.OnDamaged -= OnHurt;
                Health.OnProtectedHit -= OnHitByPlayer;
            }
        }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        protected virtual void Start()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            lastNow = Now;
            FindPlayer();
            SetupActivities();
            nextThink = Time.time + Random.Range(0f, 0.5f); // tous les PNJ ne réfléchissent pas à la même image
        }

        /// <summary>La classe dérivée remplit ici la liste "activities".</summary>
        protected virtual void SetupActivities() { }

        /// <summary>Appelé toutes les perceptionInterval secondes (si le PNJ n'est pas caché).</summary>
        protected virtual void Perceive() { }

        /// <summary>Appelé à chaque réflexion, avant le choix de l'activité (prévoir un voyage...).</summary>
        protected virtual void Plan() { }

        private void FindPlayer()
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            Player = p != null ? p.transform : null;
        }

        protected virtual void Update()
        {
            // Besoins : ils évoluent avec l'heure du JEU (pas les secondes réelles).
            float now = Now;
            float hours = Mathf.Clamp(now - lastNow, 0f, 1f); // chargement / changement d'heure : pas de saut énorme
            lastNow = now;
            TickNeeds(hours);

            if (Player == null && Time.frameCount % 60 == 0) FindPlayer();

            if (Time.time >= nextPerceive)
            {
                nextPerceive = Time.time + perceptionInterval;
                if (!Hidden) Perceive();
            }
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + (IsFar ? farThinkInterval : thinkInterval);
                Plan();
                Think();
            }

            UpdateMovement();
        }

        private void TickNeeds(float hours)
        {
            if (hours <= 0f) return;
            float rate = Sleeping ? 0.3f : 1f; // on a moins faim et soif en dormant
            hunger = Mathf.Clamp01(hunger + hungerPerHour * hours * rate);
            thirst = Mathf.Clamp01(thirst + thirstPerHour * hours * rate);
            fatigue = Sleeping ? Mathf.Clamp01(fatigue - 0.2f * hours) : Mathf.Clamp01(fatigue + fatiguePerHour * hours);
        }

        public bool IsFar => Player == null || FlatDistance(transform.position, Player.position) > farDistance;

        public float DistanceToPlayer => Player != null ? FlatDistance(transform.position, Player.position) : float.MaxValue;

        // ================================================================== Cerveau

        /// <summary>Compare toutes les activités et change si une autre est plus importante.</summary>
        public void Think()
        {
            NPCActivity best = null;
            float bestScore = 0f;
            foreach (var activity in activities)
            {
                float score = activity.Score();
                if (score > bestScore)
                {
                    bestScore = score;
                    best = activity;
                }
            }
            if (best == null || best == current) return;

            if (current != null)
            {
                float currentScore = current.Score();
                bool urgent = bestScore >= NPCActivity.Urgent && bestScore > currentScore;
                bool better = current.CanInterrupt && bestScore > currentScore + 0.05f;
                if (!urgent && !better) return;
            }
            Switch(best);
        }

        /// <summary>Réfléchit tout de suite (après un événement important : attaque, blessure...).</summary>
        public void ThinkNow() => nextThink = 0f;

        private void Switch(NPCActivity next)
        {
            if (routine != null) StopCoroutine(routine);
            NPCActivity old = current;
            current = null;
            routine = null;
            StopMoving();
            Note = null;
            old?.OnInterrupted();

            // Il était chez lui et la nouvelle activité se passe dehors : il ressort.
            if (Hidden && !KeepsHidden(next)) Show(homeDoor);

            current = next;
            routine = StartCoroutine(Flatten(RunActivity(next)));
        }

        /// <summary>Les activités qui gèrent elles-mêmes le fait d'être caché (dormir, se soigner, voyager loin).</summary>
        protected virtual bool KeepsHidden(NPCActivity activity) => false;

        /// <summary>Arrête l'activité en cours sans en choisir une autre (chargement d'une sauvegarde).</summary>
        protected void StopActivity()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            current = null;
            StopMoving();
            Note = null;
            ThinkNow();
        }

        private IEnumerator RunActivity(NPCActivity activity)
        {
            yield return activity.Run();
            if (current == activity)
            {
                current = null;
                routine = null;
                Note = null;
                ThinkNow();
            }
        }

        /// <summary>
        /// Déroule des coroutines imbriquées (yield return WalkTo(...)) dans UNE seule coroutine Unity :
        /// ainsi, StopCoroutine arrête vraiment tout quand le PNJ change d'activité.
        /// </summary>
        private static IEnumerator Flatten(IEnumerator root)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                if (!top.MoveNext())
                {
                    stack.Pop();
                    continue;
                }
                if (top.Current is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }
                yield return top.Current;
            }
        }

        // ================================================================== Corps : déplacement

        /// <summary>
        /// Marche (ou court) jusqu'au point, en passant par les points de passage connus (Waypoints).
        /// Contourne un obstacle imprévu s'il bloque ; se téléporte en dernier recours.
        /// </summary>
        public IEnumerator WalkTo(Vector3 destination, bool run = false, float stopDistance = 0.45f)
        {
            if (Hidden) yield break;
            foreach (Vector3 point in Waypoints(transform.position, destination))
                yield return MoveStraight(point, run, 0.5f);
            yield return MoveStraight(destination, run, stopDistance);
        }

        /// <summary>Points de passage obligés entre deux endroits (ex : contourner le comptoir). Aucun par défaut.</summary>
        protected virtual IEnumerable<Vector3> Waypoints(Vector3 from, Vector3 to)
        {
            yield break;
        }

        private IEnumerator MoveStraight(Vector3 destination, bool run, float stopDistance)
        {
            if (Hidden) yield break;

            moveTarget = destination;
            moveSpeedNow = run ? runSpeed : walkSpeed;
            moving = true;

            float best = FlatDistance(transform.position, destination);
            float stuck = 0f;
            int detours = 0;

            while (FlatDistance(transform.position, destination) > stopDistance)
            {
                float distance = FlatDistance(transform.position, destination);
                if (distance < best - 0.15f)
                {
                    best = distance;
                    stuck = 0f;
                }
                else if (Time.time >= detourUntil)
                {
                    stuck += Time.deltaTime;
                }

                if (stuck > 1f)
                {
                    stuck = 0f;
                    detours++;
                    if (detours > 8)
                    {
                        Teleport(destination); // anti-blocage (mur, arbre, relief)
                        break;
                    }
                    // Pas de côté : alternativement à droite puis à gauche, de plus en plus longtemps.
                    Vector3 to = destination - transform.position;
                    to.y = 0f;
                    Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * (detours % 2 == 1 ? 1f : -1f);
                    detourDir = (side - to.normalized * 0.2f).normalized;
                    detourUntil = Time.time + 0.6f + detours * 0.2f;
                }
                yield return null;
            }
            moving = false;
        }

        /// <summary>Suit une suite de points (une route).</summary>
        public IEnumerator FollowRoute(IList<Vector3> points, bool run = false)
        {
            foreach (var point in points) yield return WalkTo(point, run, 0.8f);
        }

        public void StopMoving()
        {
            moving = false;
            detourUntil = 0f;
        }

        private void UpdateMovement()
        {
            if (Hidden || Controller == null || !Controller.enabled) return;

            Vector3 horizontal = Vector3.zero;
            if (moving)
            {
                Vector3 dir = Time.time < detourUntil ? detourDir : moveTarget - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    dir.Normalize();
                    horizontal = dir * moveSpeedNow * (Injured ? injuredSpeedFactor : 1f);
                    FaceDirection(dir, 8f);
                }
            }
            else
            {
                Vector3? look = attention != null && Time.time < attentionUntil ? attention.position : FacingPoint;
                if (look.HasValue) FaceDirection(look.Value - transform.position, 4f);
            }

            if (Controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.deltaTime;
            Controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void FaceDirection(Vector3 dir, float speed)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), speed * Time.deltaTime);
        }

        /// <summary>Tourne la tête (le corps) vers quelqu'un pendant quelques secondes.</summary>
        public void AttendTo(Transform who, float seconds)
        {
            attention = who;
            attentionUntil = Time.time + seconds;
        }

        public void Teleport(Vector3 position)
        {
            bool wasEnabled = Controller.enabled;
            Controller.enabled = false;
            transform.position = GroundAt(position);
            verticalVelocity = 0f;
            Controller.enabled = wasEnabled;
        }

        /// <summary>Hauteur du sol sous ce point (terrain avec relief), sinon le point lui-même.</summary>
        private static Vector3 GroundAt(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.05f;
            return position;
        }

        // ================================================================== Se cacher / ressortir

        /// <summary>Entre chez lui (ou disparaît au loin) : invisible, intouchable, plus une proie.</summary>
        public void Hide(Vector3? at = null)
        {
            StopMoving();
            Hidden = true;
            Exposed = false;
            if (Speech != null) Speech.Stop();
            SetVisible(false);
            if (at.HasValue) transform.position = at.Value;
        }

        /// <summary>Ressort à cet endroit.</summary>
        public void Show(Vector3 at)
        {
            Hidden = false;
            SetVisible(true);
            Teleport(at);
        }

        private void SetVisible(bool visible)
        {
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
            Controller.enabled = visible;
        }

        // ================================================================== Actions animées & attente

        /// <summary>Annonce une action animée (voir ActionType) sans attendre.</summary>
        public void Act(ActionType type, GameObject target = null, ItemData item = null) =>
            CharacterActions.Trigger(this, type, target, item);

        /// <summary>Joue une action animée et attend sa durée (+ extra secondes).</summary>
        public IEnumerator Do(ActionType type, GameObject target = null, ItemData item = null, float extra = 0f)
        {
            Act(type, target, item);
            yield return WaitSeconds(CharacterActions.DefaultDuration(type) + extra);
        }

        public IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        /// <summary>Attend un certain nombre d'heures de JEU.</summary>
        public IEnumerator WaitGameHours(float hours)
        {
            float end = Now + hours;
            while (Now < end) yield return null;
        }

        // ================================================================== Parole

        public void Say(string text, float seconds = -1f)
        {
            if (Speech != null && !Hidden) Speech.Say(text, seconds);
        }

        /// <summary>Ne parle que si un joueur est assez près pour l'entendre (évite de parler dans le vide).</summary>
        public void SayIfPlayerNear(string text, float range = 18f)
        {
            if (DistanceToPlayer <= range) Say(text);
        }

        // ================================================================== Confiance envers les joueurs

        public static string PlayerIdOf(Component who)
        {
            if (who == null) return null;
            var identity = who.GetComponentInParent<PlayerIdentity>();
            return identity != null ? identity.PlayerId : null;
        }

        public float TrustOf(string playerId) =>
            !string.IsNullOrEmpty(playerId) && trust.TryGetValue(playerId, out float value) ? value : 0f;

        public float TrustOf(Component who) => TrustOf(PlayerIdOf(who));

        public void AddTrust(string playerId, float delta)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            trust[playerId] = Mathf.Clamp(TrustOf(playerId) + delta, -1f, 1f);
        }

        public void AddTrust(Component who, float delta) => AddTrust(PlayerIdOf(who), delta);

        // ================================================================== Danger

        /// <summary>Le monstre vivant le plus proche dans ce rayon (ou null).</summary>
        public MonsterAI NearestThreat(float radius, Vector3? from = null)
        {
            Vector3 origin = from ?? transform.position;
            MonsterAI nearest = null;
            float best = radius;
            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead) continue;
                // Un sanglier qui fouille la terre ne fait peur à personne (tant qu'il ne charge pas).
                if (monster.temper == MonsterAI.Temper.Passive && !monster.IsInCombat) continue;
                float d = FlatDistance(origin, monster.transform.position);
                if (d < best)
                {
                    best = d;
                    nearest = monster;
                }
            }
            return nearest;
        }

        protected virtual void OnHurt(float amount, GameObject source) { }

        /// <summary>Un joueur a frappé ce PNJ protégé : aucun dégât, mais il n'apprécie pas.</summary>
        protected virtual void OnHitByPlayer(GameObject player)
        {
            if (Time.time < nextHitComplaint) return;
            nextHitComplaint = Time.time + 2f;
            AddTrust(player != null ? player.transform : null, -0.1f);
            AttendTo(player != null ? player.transform : null, 3f);
            Act(ActionType.Point, player);
            Say(NPCLines.HitByPlayer());
        }

        // ================================================================== Interaction [E]

        public virtual string Prompt => $"Parler à {npcName}";
        public virtual bool CanInteract => !Hidden;

        public void Interact(PlayerInteractor player)
        {
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);
            AttendTo(player.transform, 5f);
            OnTalk(player);
        }

        protected virtual void OnTalk(PlayerInteractor player) => Say("Bonjour !");

        // ================================================================== Sauvegarde

        public virtual void CaptureState(NPCSave save)
        {
            save.npcId = npcId;
            save.hunger = hunger;
            save.thirst = thirst;
            save.fatigue = fatigue;
            save.injuredUntil = InjuredUntil;
            save.trust.Clear();
            foreach (var pair in trust) save.trust.Add(new TrustSave { playerId = pair.Key, trust = pair.Value });
        }

        public virtual void RestoreState(NPCSave save)
        {
            hunger = save.hunger;
            thirst = save.thirst;
            fatigue = save.fatigue;
            InjuredUntil = save.injuredUntil;
            trust.Clear();
            foreach (var t in save.trust)
                if (!string.IsNullOrEmpty(t.playerId)) trust[t.playerId] = t.trust;

            // On ne reprend pas une activité au milieu : le PNJ ressort de chez lui et réfléchit.
            StopActivity();
            Sleeping = false;
            Exposed = false;
            if (Hidden) Show(homeDoor);
            else Teleport(homeDoor);
            lastNow = Now;
        }

        // ================================================================== Outils

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
