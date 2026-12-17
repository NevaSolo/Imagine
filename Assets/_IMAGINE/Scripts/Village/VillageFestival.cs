using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// LA FÊTE DU VILLAGE, une fois par semaine (tous les 7 jours de jeu). L'Ancien l'annonce la veille.
    ///
    ///   Le jour même  : tables et guirlandes sur la place (FestivalDecor), -10 % chez tous les villageois.
    ///   10h - 18h     : concours de tir à l'arc sur la cible de la place (ArcheryTarget).
    ///                   Il faut battre le score que Rurik le chasseur a fait le matin.
    ///   Le soir       : tout le village se retrouve autour du feu de camp ; l'Ancien raconte des légendes.
    ///
    /// Le jour de la fête se calcule : rien à sauvegarder (sauf qui a déjà tenté le concours, voir l'Ancien).
    /// 🌐 En multijoueur : le concours est ouvert à tous les joueurs, le meilleur score l'emporte aussi.
    /// </summary>
    public static class VillageFestival
    {
        public const int Every = 7;
        public const float Discount = 0.1f;
        public const float ContestFrom = 10f, ContestTo = 18f;
        public const int ContestShots = 5;
        public const float ContestSeconds = 120f;
        public const int ContestPrize = 40;

        /// <summary>La monnaie du prix (donnée par la cible du concours).</summary>
        public static ItemData PrizeCurrency;

        public static bool IsFestivalDay(int day) => day >= Every && day % Every == 0;
        public static bool Today => IsFestivalDay(NPCAgent.Day);
        public static bool Tomorrow => IsFestivalDay(NPCAgent.Day + 1);
        public static bool Evening => Today && NPCAgent.Hour >= 18f;
        public static bool ContestOpen => Today && NPCAgent.IsBetween(NPCAgent.Hour, ContestFrom, ContestTo);

        /// <summary>Le score de Rurik ce jour-là (toujours le même pour un jour donné).</summary>
        public static int RurikScore(int day) => new System.Random(day * 7919 + 17).Next(9, 17);

        // ------------------------------------------------------------------ Le concours de tir

        public class Attempt
        {
            public string playerId;
            public string playerName;
            public GameObject player;
            public float startedAt;
            public int shots;
            public int points;
        }

        private static readonly Dictionary<string, Attempt> running = new Dictionary<string, Attempt>();
        /// <summary>« jour|idJoueur » : qui a déjà tenté sa chance (une tentative par fête).</summary>
        private static readonly HashSet<string> tried = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            running.Clear();
            tried.Clear();
            Finished = null;
        }

        public static IEnumerable<string> TriedKeys => tried;
        public static void RestoreTried(IEnumerable<string> keys)
        {
            tried.Clear();
            foreach (var k in keys) tried.Add(k);
        }

        public static Attempt AttemptOf(Component who)
        {
            string id = NPCAgent.PlayerIdOf(who);
            return id != null && running.TryGetValue(id, out Attempt a) ? a : null;
        }

        /// <summary>Quelqu'un tire en ce moment (les villageois viennent regarder).</summary>
        public static bool ContestRunning => running.Count > 0;

        public static bool HasTried(Component who) => tried.Contains($"{NPCAgent.Day}|{NPCAgent.PlayerIdOf(who)}");

        /// <summary>Pourquoi ce joueur ne peut pas s'inscrire (null = il peut).</summary>
        public static string ContestProblem(Component who)
        {
            if (!Today) return $"pas de fête aujourd'hui (prochaine : jour {NextFestivalDay()})";
            if (!ContestOpen) return $"le concours a lieu de {NPCAgent.HourText(ContestFrom)} à {NPCAgent.HourText(ContestTo)}";
            if (AttemptOf(who) != null) return "vous tirez déjà !";
            if (HasTried(who)) return "une seule tentative par fête";
            var inventory = who.GetComponentInParent<Inventory>();
            if (!HasBow(inventory)) return "il vous faut un arc (et des flèches)";
            return null;
        }

        public static int NextFestivalDay()
        {
            int day = NPCAgent.Day;
            while (!IsFestivalDay(day)) day++;
            return day;
        }

        private static bool HasBow(Inventory inventory)
        {
            if (inventory == null) return false;
            foreach (var slot in inventory.Slots)
                if (!slot.IsEmpty && slot.item.isRanged) return true;
            return false;
        }

        public static Attempt Register(Component who)
        {
            if (ContestProblem(who) != null) return null;
            string id = NPCAgent.PlayerIdOf(who);
            var attempt = new Attempt
            {
                playerId = id,
                playerName = PlayerIdentity.NameOf(who.gameObject),
                player = who.gameObject,
                startedAt = Time.time,
            };
            running[id] = attempt;
            tried.Add($"{NPCAgent.Day}|{id}");
            MessageLog.Add($"Concours de tir : touchez la cible de la place {ContestShots} fois en {Mathf.RoundToInt(ContestSeconds)} secondes. " +
                           $"Plus vous tirez de loin, plus ça rapporte. Score de Rurik : {RurikScore(NPCAgent.Day)}.", new Color(1f, 0.85f, 0.4f));
            return attempt;
        }

        /// <summary>La cible a été touchée par ce joueur (appelé par ArcheryTarget). Retourne les points gagnés.</summary>
        public static int Hit(GameObject shooter, Vector3 targetPosition)
        {
            Attempt a = AttemptOf(shooter != null ? shooter.transform : null);
            if (a == null) return 0;
            float distance = NPCAgent.FlatDistance(shooter.transform.position, targetPosition);
            int points = Mathf.Clamp(1 + Mathf.FloorToInt(distance / 10f), 1, 4);
            a.shots++;
            a.points += points;
            MessageLog.Add($"Touché ! +{points} ({Mathf.RoundToInt(distance)} m) — total {a.points}, {a.shots}/{ContestShots}.", MessageLog.Good);
            if (a.shots >= ContestShots) Finish(a);
            return points;
        }

        /// <summary>Vérifie le temps des tentatives en cours (appelé par la cible).</summary>
        public static void Tick()
        {
            if (running.Count == 0) return;
            var over = new List<Attempt>();
            foreach (var a in running.Values)
                if (Time.time - a.startedAt > ContestSeconds || a.player == null || !Today) over.Add(a);
            foreach (var a in over) Finish(a);
        }

        /// <summary>Le concours est fini pour ce joueur : a-t-il battu Rurik ?</summary>
        public static event System.Action<Attempt, bool> Finished;

        private static void Finish(Attempt a)
        {
            running.Remove(a.playerId);
            int rurik = RurikScore(NPCAgent.Day);
            bool won = a.points >= rurik;
            if (won && a.player != null)
            {
                var inventory = a.player.GetComponent<Inventory>();
                ItemData gold = PrizeCurrency;
                if (inventory != null && gold != null)
                {
                    int left = inventory.Add(gold, ContestPrize);
                    if (left > 0) WorldItem.Spawn(gold, left, a.player.transform.position + Vector3.up * 0.5f);
                }
                VillageReputation.AddToAll(a.player.transform, 0.03f);
                VillageChronicle.Record(ChronicleKind.Festival,
                    $"{a.playerName} a gagné le concours de tir de la fête ({a.points} points contre {rurik} pour Rurik).", a.player);
                MessageLog.Add($"Vous gagnez le concours de tir ! {a.points} points contre {rurik}. +{ContestPrize} or.", MessageLog.Good);
            }
            else
            {
                MessageLog.Add($"Concours terminé : {a.points} points. Rurik garde son titre avec {rurik}. Réessayez à la prochaine fête !",
                               MessageLog.Warning);
            }
            Finished?.Invoke(a, won);
        }
    }
}
