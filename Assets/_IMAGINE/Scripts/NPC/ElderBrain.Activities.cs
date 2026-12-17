using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités PROPRES à l'Ancien. Elles s'ajoutent aux activités communes (VillagerActivities.cs) :
    //
    //   Arbitrer un duel ........ 2,25  (un duel d'entraînement au cercle)           ne s'interrompt pas
    //   Sonner la cloche ........ 2,1   (un monstre au village, pas encore d'alarme) ne s'interrompt pas
    //   Écrire dans le Livre .... 0,72  (un grand événement à annoncer) / 0,65 (chaque matin)
    //   Tour du village ......... 0,6   (une fois par jour, fin de matinée)
    //   Le banc et les oiseaux .. 0,5   (l'après-midi)
    //   Soirée .................. les légendes au feu de camp (CustomEvening)
    public partial class ElderBrain
    {
        private abstract class ElderActivity : VillagerActivity
        {
            protected readonly ElderBrain e;
            protected ElderActivity(ElderBrain brain) : base(brain) => e = brain;
        }

        private bool Available => !Hidden && !Sleeping && !Injured && !Sheltering;

        // ================================================================== Sonner la cloche

        private class RingBellActivity : ElderActivity
        {
            public RingBellActivity(ElderBrain brain) : base(brain) { }
            public override string Label => "Sonne la cloche d'alarme";
            public override bool CanInterrupt => false;

            public override float Score()
            {
                AlarmBell bell = e.bell;
                if (bell == null || !e.Available || e.Exposed) return 0f;
                // Un monstre juste à côté de lui : il fuit d'abord (activité commune « Fuir »).
                if (e.NearestThreat(4f) != null) return 0f;
                if (e.ringing) return 2.1f;
                if (bell.Ringing || bell.ThreatInVillage() == null) return 0f;
                return 2.1f;
            }

            public override IEnumerator Run()
            {
                e.ringing = true;
                e.Act(ActionType.Worry);
                e.Say(ElderLines.RingBell(), 2.5f);
                e.Note = "court à la cloche (aussi vite que sa canne le permet)";
                yield return e.WalkTo(e.bell.ropeSpot, true, 0.4f);

                e.FacingPoint = e.bell.transform.position;
                if (!e.bell.Ringing)
                {
                    e.Act(ActionType.RingBell, e.bell.gameObject);
                    e.bell.Ring(e.gameObject);
                }
                e.Note = "sonne la cloche";
                yield return e.WaitSeconds(CharacterActions.DefaultDuration(ActionType.RingBell));

                // La cloche sonne : l'activité commune « Fuir » prend le relais (il s'abrite chez lui, juste derrière).
                e.FacingPoint = null;
                e.ringing = false;
            }

            public override void OnInterrupted()
            {
                e.ringing = false;
                e.FacingPoint = null;
            }
        }

        // ================================================================== Arbitrer un duel

        private class ArbitrateActivity : ElderActivity
        {
            public ArbitrateActivity(ElderBrain brain) : base(brain) { }
            public override string Label => "Arbitre un duel";
            public override bool CanInterrupt => false;

            public override float Score() =>
                e.arena != null && e.arena.Active && e.arena.elder == e && !e.Hidden && !e.Injured ? 2.25f : 0f;

            public override IEnumerator Run()
            {
                DuelArena arena = e.arena;
                e.Note = "va arbitrer le duel";
                yield return e.WalkTo(arena.ArbiterSpot);
                e.FacingPoint = arena.Center;
                yield return e.Do(ActionType.LeanOnCane);
                while (arena.Active)
                {
                    e.Note = arena.Fighting ? "arbitre le duel" : "attend les duellistes";
                    yield return e.WaitSeconds(0.5f);
                }
                e.FacingPoint = null;
            }

            public override void OnInterrupted() => e.FacingPoint = null;
        }

        // ================================================================== Écrire dans le Livre

        private class WriteActivity : ElderActivity
        {
            public WriteActivity(ElderBrain brain) : base(brain) { }
            public override string Label => e.HasNewsToWrite ? "Écrit un grand événement dans le Livre" : "Écrit dans le Livre du village";

            public override float Score()
            {
                if (!e.Available || e.IsSleepTime || e.lectern == null) return 0f;
                if (e.HasNewsToWrite && !e.IsEvening) return 0.72f;
                bool morning = IsBetween(Hour, e.WakeHour, e.WakeHour + 2.5f);
                return morning && e.wroteDay != Day ? 0.65f : 0f;
            }

            public override IEnumerator Run()
            {
                e.Note = "va à son pupitre";
                yield return e.WalkTo(e.lecternSpot);
                e.FacingPoint = e.lecternLookAt;
                yield return e.Do(ActionType.Read, e.lectern.gameObject);

                // Les grands événements : il les écrit, puis les annonce à voix haute.
                while (e.toAnnounce.Count > 0)
                {
                    ChronicleEntry entry = e.toAnnounce.Dequeue();
                    e.Note = "écrit : " + entry.text;
                    yield return e.Do(ActionType.Write, e.lectern.gameObject);
                    e.Act(ActionType.Announce);
                    e.SayIfPlayerNear(ElderLines.Announce(entry), 25f);
                    // 🌐 En multijoueur : la nouvelle se répand chez tous les joueurs du village.
                    MessageLog.Add($"{e.npcName} écrit dans le Livre du village : « {entry.text} »", new Color(0.8f, 0.75f, 1f));
                    yield return e.WaitSeconds(3f);
                }

                // La page du jour.
                if (e.wroteDay != Day)
                {
                    e.wroteDay = Day;
                    e.Note = "écrit la page du jour";
                    e.SayIfPlayerNear(ElderLines.Writing(), 10f);
                    yield return e.Do(ActionType.Write, e.lectern.gameObject);
                    yield return e.Do(ActionType.Write, e.lectern.gameObject, null, Random.Range(2f, 5f));
                    yield return e.Do(ActionType.Read, e.lectern.gameObject);
                }
                e.FacingPoint = null;
            }

            public override void OnInterrupted() => e.FacingPoint = null;
        }

        // ================================================================== Le tour du village

        private class TourActivity : ElderActivity
        {
            private VillagerBrain visiting;

            public TourActivity(ElderBrain brain) : base(brain) { }
            public override string Label => visiting != null ? $"Tour du village (chez {visiting.npcName})" : "Tour du village";

            public override float Score()
            {
                if (!e.Available || e.tourDay == Day) return 0f;
                return IsBetween(Hour, e.WakeHour + 1f, 16f) ? 0.6f : 0f;
            }

            public override IEnumerator Run()
            {
                e.tourDay = Day;
                if (e.newsDay != Day)
                {
                    e.news.Clear();
                    e.newsDay = Day;
                }

                // Qui visiter : les villageois au village. Ceux qui sont partis, il le note.
                var toVisit = new List<VillagerBrain>();
                foreach (var npc in All)
                {
                    if (!(npc is VillagerBrain v) || v == e) continue;
                    if (v.Traveling)
                    {
                        e.news.Add($"{v.npcName} est en route vers {v.TripDestinationName}.");
                        continue;
                    }
                    if (FlatDistance(v.transform.position, e.villageCenter) < e.tourRadius) toVisit.Add(v);
                }

                // Le plus proche d'abord, puis le plus proche du précédent (il ne fait pas de détours, à son âge).
                Vector3 from = e.transform.position;
                while (toVisit.Count > 0)
                {
                    VillagerBrain next = toVisit[0];
                    foreach (var v in toVisit)
                        if (FlatDistance(v.transform.position, from) < FlatDistance(next.transform.position, from)) next = v;
                    toVisit.Remove(next);
                    if (next == null || next.Hidden || next.Traveling) continue;

                    visiting = next;
                    e.Note = $"rend visite à {next.npcName}";
                    Vector3 target = next.transform.position;
                    Vector3 side = e.transform.position - target;
                    side.y = 0f;
                    side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.back;
                    yield return e.WalkTo(target + side * 1.8f, false, 0.5f);
                    if (Random.value < 0.4f) yield return e.Do(ActionType.LeanOnCane);
                    from = e.transform.position;
                    if (next.Hidden) continue;

                    e.FacingPoint = next.transform.position;
                    e.Act(ActionType.Talk, next.gameObject);
                    next.AttendTo(e.transform, 5f);
                    e.SayIfPlayerNear(ElderLines.TourHello(next), 14f);
                    yield return e.WaitSeconds(2.5f);
                    next.SayIfPlayerNear(ElderLines.TourAnswer(next), 14f);
                    e.news.Add(ElderLines.NewsAbout(next));
                    yield return e.WaitSeconds(2.5f);
                    e.FacingPoint = null;
                }
                visiting = null;
            }

            public override void OnInterrupted()
            {
                visiting = null;
                e.FacingPoint = null;
            }
        }

        // ================================================================== Le banc, les oiseaux

        private class BenchActivity : ElderActivity
        {
            public BenchActivity(ElderBrain brain) : base(brain) { }
            public override string Label => "Nourrit les oiseaux sur son banc";

            public override float Score() =>
                e.Available && IsBetween(Hour, 13.5f, e.WorkEnd) ? 0.5f : 0f;

            public override IEnumerator Run()
            {
                e.Note = "va à son banc";
                yield return e.WalkTo(e.benchSpot);
                e.FacingPoint = e.benchLookAt;
                yield return e.Do(ActionType.Sit);
                e.ShowBirds(true);
                e.Note = "nourrit les oiseaux, reçoit les visiteurs";

                while (IsBetween(Hour, 13.5f, e.WorkEnd))
                {
                    e.Act(ActionType.FeedBirds);
                    e.ScatterBirds();
                    if (Random.value < 0.3f) e.SayIfPlayerNear(ElderLines.Birds(), 10f);
                    yield return e.WaitSeconds(Random.Range(15f, 25f));
                }
                e.ShowBirds(false);
                e.FacingPoint = null;
            }

            public override void OnInterrupted()
            {
                e.ShowBirds(false);
                e.FacingPoint = null;
            }
        }

        /// <summary>Les oiseaux se posent ailleurs autour du banc (petits sauts).</summary>
        private void ScatterBirds()
        {
            foreach (var bird in birds)
            {
                if (bird == null) continue;
                Vector2 o = Random.insideUnitCircle * 1.4f;
                Vector3 p = benchSpot + (benchLookAt - benchSpot).normalized * 1.2f + new Vector3(o.x, 0f, o.y);
                bird.position = new Vector3(p.x, bird.position.y, p.z);
                bird.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
        }

        // ================================================================== Soirée : les légendes au feu de camp

        protected override IEnumerator CustomEvening() => Storytelling();

        private IEnumerator Storytelling()
        {
            Note = "va au feu de camp";
            yield return WalkTo(campfireSpot);
            FacingPoint = campfireCenter;
            yield return Do(ActionType.Sit);
            Note = VillageFestival.Today ? "raconte des légendes (soir de fête)" : "raconte des légendes";

            while (IsEvening)
            {
                yield return WaitSeconds(Random.Range(VillageFestival.Today ? 12f : 20f, VillageFestival.Today ? 20f : 35f));
                if (!IsEvening) break;

                // Personne pour écouter ? Il somnole, il marmonne une rumeur.
                if (Player == null || DistanceToPlayer > 14f)
                {
                    if (Random.value < 0.3f) Act(ActionType.LeanOnCane);
                    continue;
                }

                ElderLegend legend = ChooseLegend(Player);
                if (legend == null)
                {
                    Say(NPCLines.Rumor(this), 4f);
                    continue;
                }

                Act(ActionType.TellStory);
                Say(ElderLines.StoryStart(legend), 3.5f);
                yield return WaitSeconds(3.5f);
                foreach (var line in legend.lines)
                {
                    if (Random.value < 0.5f) Act(ActionType.TellStory);
                    Say(line, 4.5f);
                    yield return WaitSeconds(4.5f);
                }
                Say(ElderLines.StoryEnd(), 3f);
                if (Player != null && DistanceToPlayer <= 16f) Learn(Player, legend);
            }
            FacingPoint = null;
        }

        /// <summary>Une légende que ce joueur n'a pas encore entendue (et qu'il mérite), sinon une au hasard.</summary>
        private ElderLegend ChooseLegend(Component listener)
        {
            var fresh = new List<ElderLegend>();
            var known = new List<ElderLegend>();
            foreach (var legend in ElderLines.Legends)
            {
                if (!CanHear(listener, legend)) continue;
                (HasHeard(listener, legend) ? known : fresh).Add(legend);
            }
            if (fresh.Count > 0) return fresh[Random.Range(0, fresh.Count)];
            return known.Count > 0 && Random.value < 0.5f ? known[Random.Range(0, known.Count)] : null;
        }
    }
}
