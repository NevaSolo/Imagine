using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le registre de la chasse : chaque bête tuée (monstre OU gibier) y est annoncée.
    /// Le camp des chasseurs s'en sert pour les primes (« 3 loups », « un cerf »...).
    /// </summary>
    public static class HuntRecords
    {
        /// <summary>Une bête est morte : (son nom affiché, le vainqueur — peut être null —, l'endroit).</summary>
        public static event Action<string, GameObject, Vector3> Killed;

        /// <summary>Un joueur a tué du gibier et a laissé la viande ou la peau pourrir sur place.</summary>
        public static event Action<string, GameObject, Vector3> Wasted;

        public static void ReportKill(string kind, GameObject killer, Vector3 where) => Killed?.Invoke(kind, killer, where);
        public static void ReportWaste(string kind, GameObject killer, Vector3 where) => Wasted?.Invoke(kind, killer, where);
    }

    /// <summary>
    /// Gibier : un animal sauvage qui n'attaque jamais (cerf, lièvre...).
    ///
    ///   Il broute, se promène autour de son coin de forêt.
    ///   Il FUIT le joueur et les monstres qui s'approchent (un Elfe ou un Renard l'approche de plus près),
    ///   et s'enfuit à toutes pattes dès qu'il est blessé. Il faut donc un ARC... ou beaucoup de patience.
    ///   Mort : il laisse sa viande, sa peau (et ses bois, pour un cerf), puis un autre revient plus tard.
    ///
    /// Le chasseur (Rurik) chasse le même gibier : sa chasse est « simulée » (voir HunterBrain) ;
    /// la bête qu'il abat ne laisse rien au sol, il la dépèce et rapporte tout au camp.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(CharacterController))]
    public class GameAnimal : MonoBehaviour
    {
        public enum State { Graze, Wander, Flee, Dead }

        [Header("Identité")]
        [Tooltip("Nom affiché (sert aussi aux primes du chasseur : « Cerf », « Lièvre »).")]
        public string displayName = "Cerf";

        [Header("Déplacement")]
        public float walkSpeed = 1.3f;
        public float fleeSpeed = 8f;
        public float wanderRadius = 10f;
        [Tooltip("Il ne s'éloigne pas plus de son coin de forêt (en fuyant, il y revient en arc de cercle).")]
        public float homeRadius = 28f;

        [Header("Méfiance")]
        [Tooltip("Distance à laquelle il repère le joueur et s'enfuit (de jour).")]
        public float fearRadius = 14f;
        [Tooltip("La nuit, il voit moins bien : on l'approche de plus près.")]
        public float nightFearMultiplier = 0.65f;
        public float fleeSeconds = 4f;

        [Header("Mort")]
        public float respawnTime = 150f;
        public List<MonsterAI.LootEntry> loot = new List<MonsterAI.LootEntry>();
        [Tooltip("Secondes avant que le chasseur ne remarque une carcasse abandonnée par un joueur.")]
        public float wasteDelay = 90f;

        public static readonly List<GameAnimal> All = new List<GameAnimal>();

        public State CurrentState { get; private set; } = State.Graze;
        public bool IsDead => CurrentState == State.Dead;
        public Health HealthComponent { get; private set; }
        public Vector3 Home => home;
        public GameObject LastAttacker { get; private set; }

        /// <summary>Appelé à la mort, avec le vainqueur (peut être null).</summary>
        public event Action<GameObject> OnKilled;

        private CharacterController controller;
        private Transform player;
        private Vector3 home;
        private Vector3 target;
        private Vector3 fleeFrom;
        private float stateTimer;
        private float verticalVelocity;
        private bool killedByNpc;
        private Renderer[] renderers;
        private Quaternion uprightRotation;
        private float hideCorpseAt;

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

        private void Start()
        {
            home = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            stateTimer = Random.Range(1f, 6f);
        }

        // ================================================================== Comportement

        private void Update()
        {
            if (CurrentState == State.Dead) return;

            Vector3? threat = Threat();
            if (threat.HasValue)
            {
                fleeFrom = threat.Value;
                if (CurrentState != State.Flee) CharacterActions.Trigger(this, ActionType.Flee);
                CurrentState = State.Flee;
                stateTimer = fleeSeconds;
            }

            switch (CurrentState)
            {
                case State.Graze:
                    Move(Vector3.zero, 0f);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        Vector2 offset = Random.insideUnitCircle * wanderRadius;
                        target = home + new Vector3(offset.x, 0f, offset.y);
                        CurrentState = State.Wander;
                    }
                    break;

                case State.Wander:
                    if (MoveTowards(target, walkSpeed))
                    {
                        CurrentState = State.Graze;
                        stateTimer = Random.Range(4f, 10f);
                    }
                    break;

                case State.Flee:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        CurrentState = State.Graze;
                        stateTimer = Random.Range(2f, 4f);
                        break;
                    }
                    Vector3 away = transform.position - fleeFrom;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                    // Trop loin de son coin ? Il y revient en tournant (il ne traverse pas toute la carte).
                    Vector3 toHome = home - transform.position;
                    toHome.y = 0f;
                    float far = Mathf.Clamp01((toHome.magnitude - homeRadius * 0.6f) / (homeRadius * 0.4f));
                    Vector3 direction = Vector3.Slerp(away, toHome.normalized, far * 0.8f).normalized;
                    Face(transform.position + direction);
                    Move(direction, fleeSpeed);
                    break;
            }
        }

        /// <summary>D'où vient le danger (joueur ou monstre trop proche), sinon null.</summary>
        private Vector3? Threat()
        {
            float night = Mathf.Lerp(1f, nightFearMultiplier, DayNightCycle.NightFactor);
            if (player != null)
            {
                var health = player.GetComponent<Health>();
                if (health == null || !health.IsDead)
                {
                    // L'instinct du joueur compte : un Elfe ou un Renard s'approche plus près (comme pour les monstres).
                    float radius = fearRadius * night * PlayerRace.Of(player).monsterDetection;
                    var buffs = PlayerBuffs.Of(player);
                    if (buffs != null) radius *= buffs.DetectionMultiplier;
                    if (FlatDistance(transform.position, player.position) < radius) return player.position;
                }
            }
            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead) continue;
                if (FlatDistance(transform.position, monster.transform.position) < fearRadius * 0.8f) return monster.transform.position;
            }
            return null;
        }

        /// <summary>Fait détaler l'animal (une flèche ratée siffle à ses oreilles...).</summary>
        public void Startle(Vector3 from)
        {
            if (IsDead) return;
            fleeFrom = from;
            CurrentState = State.Flee;
            stateTimer = fleeSeconds * 1.5f;
        }

        private bool MoveTowards(Vector3 point, float speed)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.6f)
            {
                Move(Vector3.zero, 0f);
                return true;
            }
            Face(point);
            Move(to.normalized, speed);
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

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ================================================================== Blessure et mort

        private void OnHurt(float amount, GameObject source)
        {
            if (source != null)
            {
                LastAttacker = source;
                Startle(source.transform.position);
            }
            else Startle(transform.position - transform.forward);
        }

        /// <summary>Abattu par un PNJ chasseur : il ne laisse rien au sol (le chasseur le dépèce lui-même).</summary>
        public void KillBy(NPCAgent hunter)
        {
            if (IsDead) return;
            killedByNpc = true;
            HealthComponent.TakeDamage(HealthComponent.Max * 10f, hunter != null ? hunter.gameObject : null);
        }

        private void Die()
        {
            CurrentState = State.Dead;
            uprightRotation = transform.rotation;
            transform.rotation = uprightRotation * Quaternion.Euler(0f, 0f, 80f); // couché sur le flanc
            if (controller != null) controller.enabled = false;

            if (!killedByNpc)
            {
                List<WorldItem> dropped = DropLoot();
                if (LastAttacker != null && LastAttacker.CompareTag("Player") && dropped.Count > 0)
                    StartCoroutine(WatchCarcass(dropped, LastAttacker));
            }

            HuntRecords.ReportKill(displayName, LastAttacker, transform.position);
            OnKilled?.Invoke(LastAttacker);
            // Abattu par le chasseur : le corps reste le temps qu'il vienne le dépecer (voir Butchered).
            StartCoroutine(RespawnRoutine(killedByNpc ? 40f : 3f));
        }

        private List<WorldItem> DropLoot()
        {
            var dropped = new List<WorldItem>();
            float luck = PlayerRace.Of(LastAttacker).lootChance; // Renard : plus de butin
            foreach (var entry in loot)
            {
                if (entry.item == null || Random.value > Mathf.Clamp01(entry.chance * luck)) continue;
                int amount = Random.Range(entry.min, entry.max + 1);
                if (amount <= 0) continue;
                Vector2 offset = Random.insideUnitCircle * 0.9f;
                WorldItem item = WorldItem.Spawn(entry.item, amount, transform.position + new Vector3(offset.x, 0.4f, offset.y));
                if (item != null) dropped.Add(item);
            }
            return dropped;
        }

        // Le joueur a-t-il ramassé sa chasse ? Sinon, le chasseur l'apprendra (et il n'aime pas ça).
        private IEnumerator WatchCarcass(List<WorldItem> dropped, GameObject killer)
        {
            Vector3 where = transform.position;
            yield return new WaitForSeconds(wasteDelay);
            int left = 0;
            foreach (var item in dropped)
                if (item != null && item.gameObject.activeInHierarchy) left++;
            if (left >= Mathf.Max(1, dropped.Count / 2 + dropped.Count % 2))
                HuntRecords.ReportWaste(displayName, killer, where);
        }

        /// <summary>Le chasseur a dépecé la bête : le corps disparaît.</summary>
        public void Butchered() => hideCorpseAt = Time.time;

        private IEnumerator RespawnRoutine(float corpseSeconds)
        {
            hideCorpseAt = Time.time + corpseSeconds;
            while (Time.time < hideCorpseAt) yield return null;
            SetVisible(false);
            yield return new WaitForSeconds(respawnTime);

            // Un autre animal revient dans le coin, à l'écart du joueur si possible.
            Vector3 spot = home;
            for (int i = 0; i < 6; i++)
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                Vector3 candidate = home + new Vector3(offset.x, 0f, offset.y);
                if (player == null || FlatDistance(candidate, player.position) > fearRadius * 1.5f)
                {
                    spot = candidate;
                    break;
                }
            }
            transform.position = new Vector3(spot.x, transform.position.y + 0.2f, spot.z);
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            killedByNpc = false;
            LastAttacker = null;
            HealthComponent.ResetHealth();
            SetVisible(true);
            CurrentState = State.Graze;
            stateTimer = Random.Range(2f, 5f);
        }

        private void SetVisible(bool visible)
        {
            if (controller != null) controller.enabled = visible;
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
        }
    }
}
