using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// LES NUITS DE LUNE ROUGE : certaines nuits (environ une sur dix, à partir du jour 4), une meute de loups
    /// attaque le village.
    ///
    ///   Le soir    : « La lune se lève, rouge comme le sang... » — on a le temps de se préparer.
    ///   22 h       : la meute sort de la forêt et fonce vers la place. Croc aboie, Aldric sonne la cloche,
    ///                les braves (Tora, Rurik, Brann) se battent, les autres s'abritent, les bêtes rentrent.
    ///   La fin     : meute abattue (victoire), ou l'aube (les survivants repartent).
    ///                Les joueurs qui ont défendu le village sont écrits dans le Livre et remerciés par tous.
    ///
    /// La meute est créée à partir d'un loup « modèle » (désactivé), comme les monstres uniques.
    /// </summary>
    public class VillageRaid : MonoBehaviour
    {
        public static VillageRaid Instance { get; private set; }

        [Tooltip("Le loup modèle (désactivé) copié pour former la meute.")]
        public GameObject wolfTemplate;
        public Vector3 villageCenter;
        [Tooltip("D'où sort la meute (lisière de la forêt).")]
        public List<Vector3> entryPoints = new List<Vector3>();
        public int wolves = 5;
        public int firstDay = 4;
        [Range(0f, 1f)] public float chancePerNight = 0.1f;
        public float announceHour = 19f;
        public float attackHour = 22f;

        /// <summary>La lune est rouge cette nuit (annoncée le soir).</summary>
        public static bool RedMoon => Instance != null && Instance.redMoon;
        /// <summary>La meute est au village en ce moment.</summary>
        public static bool Raiding => Instance != null && Instance.pack.Count > 0;

        private int rolledNight = -1, raidedNight = -1, currentNight = -1;
        private bool redMoon, announced;
        private readonly List<MonsterAI> pack = new List<MonsterAI>();
        private readonly Dictionary<string, int> kills = new Dictionary<string, int>();
        private readonly Dictionary<string, GameObject> defenders = new Dictionary<string, GameObject>();
        private int killed;

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Tirage déterministe par nuit (même résultat après un chargement).</summary>
        private float Roll(int night) => (float)new System.Random(night * 7841 + 5).NextDouble();

        private void Update()
        {
            float hour = NPCAgent.Hour;
            int night = hour >= 12f ? NPCAgent.Day : NPCAgent.Day - 1; // une nuit va du soir du jour N au matin du jour N+1

            if (night != rolledNight)
            {
                rolledNight = night;
                redMoon = night >= firstDay && Roll(night) < chancePerNight;
                announced = false;
            }

            if (redMoon && !announced && hour >= announceHour)
            {
                announced = true;
                // 🌐 En multijoueur : annoncé à tous les joueurs du serveur.
                MessageLog.Add("La lune se lève, rouge comme le sang... Les loups hurlent au loin. Cette nuit, ils viendront au village.",
                               new Color(1f, 0.45f, 0.4f));
                CommonerBrain.Spread($"lune_rouge:{night}", "La lune est rouge ce soir. Les anciens disent que les loups viennent jusqu'aux maisons...", "");
            }

            if (redMoon && raidedNight != night && NPCAgent.IsBetween(hour, attackHour, 5f) && wolfTemplate != null)
            {
                raidedNight = night;
                StartRaid(night);
            }

            if (pack.Count == 0) return;
            pack.RemoveAll(m => m == null);
            if (pack.TrueForAll(m => m.IsDead)) { EndRaid(true); return; }
            if (!DayNightCycle.IsNight && NPCAgent.Hour > 5f && NPCAgent.Hour < 12f)
            {
                // L'aube : les survivants retournent à la forêt.
                foreach (var m in pack)
                    if (m != null && !m.IsDead) Destroy(m.gameObject, 0.5f);
                EndRaid(false);
            }
        }

        private void StartRaid(int night)
        {
            currentNight = night;
            kills.Clear();
            defenders.Clear();
            killed = 0;
            for (int i = 0; i < wolves; i++)
            {
                Vector3 entry = entryPoints.Count > 0 ? entryPoints[i % entryPoints.Count] : villageCenter + Vector3.right * 40f;
                Vector2 o = Random.insideUnitCircle * 3f;
                var go = Instantiate(wolfTemplate, entry + new Vector3(o.x, 0.2f, o.y), Quaternion.identity);
                go.name = "Loup de la lune rouge";
                go.SetActive(true);
                var ai = go.GetComponent<MonsterAI>();
                if (ai == null) continue;
                Vector2 h = Random.insideUnitCircle * 6f;
                ai.SetHome(villageCenter + new Vector3(h.x, 0f, h.y)); // ils « habitent » la place : ils y foncent
                ai.respawns = false;
                ai.packId = "lune_rouge";
                ai.wanderRadius = 10f;
                ai.leashRadius = 90f;
                ai.detectionRadius = 14f;
                ai.OnKilled += OnWolfKilled;
                pack.Add(ai);
            }
            // 🌐 En multijoueur : annoncé à tous les joueurs du serveur.
            MessageLog.Add("Une meute attaque le village ! Sonnez la cloche, défendez les vôtres !", MessageLog.Bad);
        }

        private void OnWolfKilled(GameObject killer)
        {
            killed++;
            if (killer == null || !killer.CompareTag("Player")) return;
            string id = NPCAgent.PlayerIdOf(killer.transform);
            if (string.IsNullOrEmpty(id)) return;
            kills[id] = (kills.TryGetValue(id, out int n) ? n : 0) + 1;
            defenders[id] = killer;
        }

        private void EndRaid(bool victory)
        {
            pack.Clear();
            if (victory) MessageLog.Add("La meute est vaincue ! Le village respire.", MessageLog.Good);
            else MessageLog.Add("L'aube chasse les loups de la lune rouge vers la forêt.", new Color(0.85f, 0.8f, 1f));

            if (kills.Count == 0) return;
            // Les défenseurs : remerciés par tout le village, écrits dans le Livre.
            var names = new List<string>();
            int playerKills = 0;
            foreach (var pair in kills)
            {
                GameObject who = defenders[pair.Key];
                string name = PlayerIdentity.NameOf(who);
                names.Add($"{name} ({pair.Value})");
                playerKills += pair.Value;
                if (who != null) VillageReputation.AddToAll(who.transform, Mathf.Min(0.1f, 0.02f * pair.Value));
                MessageLog.Add($"Le village remercie {name} : {pair.Value} loup{(pair.Value > 1 ? "s" : "")} abattu{(pair.Value > 1 ? "s" : "")} cette nuit.", MessageLog.Good);
            }
            string first = null, firstId = null;
            foreach (var pair in kills) { firstId = pair.Key; first = PlayerIdentity.NameOf(defenders[pair.Key]); break; }
            VillageChronicle.Add(ChronicleKind.Raid,
                                 $"Nuit de la lune rouge : la meute a attaqué le village. {string.Join(", ", names)} l'ont repoussée ({killed} loups abattus).",
                                 first, firstId, $"lune_rouge:{currentNight}", true);
        }
    }
}
