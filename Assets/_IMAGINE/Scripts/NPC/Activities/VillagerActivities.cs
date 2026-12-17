using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités COMMUNES à tous les villageois qui ont un métier (marchand, forgeron...).
    // Chacune donne une note (Score) et se déroule étape par étape (Run). La plus haute note gagne :
    //
    //   Défendre le village  2,2    (courageux + « défend le village » + monstre au village)   urgence
    //   Fuir ............... 2      (monstre proche)                                           urgence
    //   Se soigner ......... 1,6    (blessé)                                                   urgence
    //   Dormir ............. 1      (la nuit)
    //   Voyager ............ 0,95   (voyage prévu, matin)          ne s'interrompt pas (sauf urgence)
    //   Manger / Boire ..... 0,7 à 0,9 (faim / soif)
    //   [Travail du métier]  0,6 à 0,7 (heures de travail)  → dans la classe du métier (MerchantBrain, BlacksmithBrain...)
    //   Soirée ............. 0,4
    //   Flâner ............. 0,05   (rien d'autre à faire)
    public abstract partial class VillagerBrain
    {
        protected abstract class VillagerActivity : NPCActivity
        {
            protected readonly VillagerBrain v;
            protected VillagerActivity(VillagerBrain brain) => v = brain;
        }

        // ================================================================== Défendre le village

        protected class DefendActivity : VillagerActivity
        {
            private MonsterAI target;

            public DefendActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => target != null ? $"Défend le village ({target.displayName})" : "Défend le village";

            public override float Score()
            {
                if (!v.defendsVillage || !v.personality.IsBrave) return 0f;
                if (v.Hidden || v.Sleeping || v.Injured || v.tripInProgress || v.InDuel) return 0f;
                if (v.Health.Normalized < v.knockdownHealth + 0.15f) return 0f; // trop blessé : il fuit
                MonsterAI threat = VillageThreat();
                return threat != null ? 2.2f : 0f;
            }

            private MonsterAI VillageThreat()
            {
                // La cloche d'alarme sonne : les braves qui l'entendent accourent, même de plus loin (Rurik depuis son camp).
                AlarmBell bell = AlarmBell.Instance;
                bool called = v.HearsAlarm;
                float radius = called ? Mathf.Max(v.FearRadius * 2f, bell.callRadius + bell.villageRadius) : v.FearRadius * 2f;
                MonsterAI threat = v.NearestThreat(radius);
                if (threat == null || !v.WillFight(threat)) return null; // un monstre unique : même un brave ne l'affronte pas seul
                if (FlatDistance(threat.transform.position, v.villageCenter) < v.villageRadius) return threat;
                return called && bell.InVillage(threat.transform.position) ? threat : null;
            }

            public override IEnumerator Run()
            {
                v.Defending = true;
                v.Exposed = true; // il s'expose : le monstre peut riposter
                v.Act(ActionType.Worry);
                v.Say(NPCLines.DefendVillage(), 2.5f);
                MessageLog.Add($"{v.npcName} affronte un monstre au village !", MessageLog.Warning);

                while (true)
                {
                    target = VillageThreat();
                    if (target == null) break;
                    v.Note = $"affronte {target.displayName}";

                    float distance = FlatDistance(v.transform.position, target.transform.position);
                    if (distance > 1.9f)
                    {
                        // Petits bonds vers le monstre (il bouge : on recalcule souvent).
                        Vector3 to = target.transform.position - v.transform.position;
                        to.y = 0f;
                        Vector3 step = v.transform.position + to.normalized * Mathf.Min(distance - 1.4f, 3f);
                        yield return v.WalkTo(step, true, 0.3f);
                        continue;
                    }

                    v.StopMoving();
                    v.FacingPoint = target.transform.position;
                    v.Act(ActionType.Attack, target.gameObject);
                    yield return v.WaitSeconds(0.35f);
                    if (target != null && !target.IsDead && target.HealthComponent != null &&
                        FlatDistance(v.transform.position, target.transform.position) < 2.4f)
                        target.HealthComponent.TakeDamage(v.defendDamage, v.gameObject);
                    yield return v.WaitSeconds(v.defendCooldown);
                }

                v.FacingPoint = null;
                v.Defending = false;
                v.Exposed = false;
                v.pendingDangerComment = true;
                v.Say(NPCLines.DefendVictory());
            }

            public override void OnInterrupted()
            {
                v.Defending = false;
                if (!v.tripInProgress) v.Exposed = false;
                v.FacingPoint = null;
            }
        }

        // ================================================================== Duel d'entraînement (voir DuelArena)

        protected class DuelActivity : VillagerActivity
        {
            public DuelActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => v.Duel != null ? "Duel d'entraînement" : "Duel";
            public override bool CanInterrupt => false;

            public override float Score() => v.Duel != null && v.Duel.IsFighter(v) && !v.Hidden && !v.Injured ? 2.3f : 0f;

            public override IEnumerator Run()
            {
                DuelArena arena = v.Duel;
                v.Note = "va au cercle de duel";
                yield return v.WalkTo(arena.OpponentSpot);
                v.FacingPoint = arena.Center;
                arena.OpponentReady = true;
                v.Note = "attend son adversaire";
                while (v.Duel == arena && !arena.Fighting) yield return null;

                // Le combat : comme contre un monstre, mais contre le joueur, et moins fort.
                v.Note = "combat (entraînement)";
                while (v.Duel == arena && arena.Fighting && arena.Challenger != null)
                {
                    Transform target = arena.Challenger.transform;
                    float distance = FlatDistance(v.transform.position, target.position);
                    if (distance > 1.9f)
                    {
                        Vector3 to = target.position - v.transform.position;
                        to.y = 0f;
                        Vector3 step = v.transform.position + to.normalized * Mathf.Min(distance - 1.4f, 2.5f);
                        yield return v.WalkTo(step, true, 0.3f);
                        continue;
                    }
                    v.StopMoving();
                    v.FacingPoint = target.position;
                    v.Act(ActionType.Attack, arena.Challenger);
                    yield return v.WaitSeconds(0.35f);
                    if (v.Duel == arena && arena.Fighting && arena.Challenger != null &&
                        FlatDistance(v.transform.position, arena.Challenger.transform.position) < 2.4f)
                    {
                        var health = arena.Challenger.GetComponent<Health>();
                        if (health != null) health.TakeDamage(v.defendDamage * arena.damageFactor, v.gameObject);
                    }
                    yield return v.WaitSeconds(v.defendCooldown + 0.3f);
                }
                v.FacingPoint = null;
            }

            public override void OnInterrupted()
            {
                v.FacingPoint = null;
                if (v.Duel != null) v.Duel.End(null, $"{v.npcName} a dû partir");
            }
        }

        // ================================================================== Fuir

        protected class FleeActivity : VillagerActivity
        {
            public FleeActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => v.Exposed ? "Fuit un monstre" : "Se met à l'abri";

            public override float Score()
            {
                if (v.Hidden || v.Sleeping) return 0f;
                if (v.fleeing) return 2f;
                if (v.HearsAlarm) return 2f; // la cloche : tous aux abris !
                return v.NearestThreat(v.FearRadius) != null ? 2f : 0f;
            }

            public override IEnumerator Run()
            {
                v.fleeing = true;
                if (v.Exposed) yield return FleeOnTheRoad();
                else yield return HideAtHome();
                v.fleeing = false;
            }

            public override void OnInterrupted()
            {
                v.fleeing = false;
                v.Sheltering = false;
            }

            // Sur la route : il court loin du monstre et appelle à l'aide. Les joueurs peuvent le sauver.
            private IEnumerator FleeOnTheRoad()
            {
                v.Act(ActionType.Flee);
                while (true)
                {
                    MonsterAI threat = v.NearestThreat(v.FearRadius * 1.6f);
                    if (threat == null || !v.Exposed) yield break;

                    v.Note = $"fuit ({threat.displayName})";
                    v.Act(ActionType.CallForHelp);
                    v.Say(NPCLines.CallForHelp(), 2.5f);
                    if (Time.time >= v.nextCallForHelpLog)
                    {
                        v.nextCallForHelpLog = Time.time + 15f;
                        string where = v.tripDestination != null ? $" sur la route de {v.tripDestination.displayName}" : "";
                        // 🌐 En multijoueur : entendu par les joueurs proches.
                        MessageLog.Add($"{v.npcName} appelle à l'aide{where} ! ({threat.displayName})", MessageLog.Warning);
                    }

                    // Loin du monstre, en tirant si possible vers le village.
                    Vector3 away = v.transform.position - threat.transform.position;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : v.transform.forward;
                    Vector3 toVillage = v.villageCenter - v.transform.position;
                    toVillage.y = 0f;
                    Vector3 dir = (away + toVillage.normalized * 0.5f).normalized;
                    if (Vector3.Dot(dir, away) < 0.2f) dir = away;

                    yield return v.WalkTo(v.transform.position + dir * 8f, true, 1f);
                }
            }

            // Au village : il laisse son travail et court s'enfermer chez lui... ou à l'auberge, si elle est plus proche.
            private IEnumerator HideAtHome()
            {
                v.Sheltering = true;
                v.OnTakeCover();
                v.Act(ActionType.Worry);
                v.Say(v.TakeCoverLine(), 2.5f);

                Vector3 door = v.homeDoor, inside = v.homeInside;
                Inn inn = Inn.Instance;
                if (inn != null && FlatDistance(v.transform.position, inn.DoorOutside) < FlatDistance(v.transform.position, v.homeDoor))
                {
                    door = inn.ShelterSpot; // l'auberge est l'abri du village
                    inside = inn.ShelterSpot;
                    v.Note = "court s'abriter à l'auberge";
                }
                else v.Note = "court s'abriter chez " + (v.feminine ? "elle" : "lui");

                yield return v.WalkTo(door, true);
                v.Hide(inside);
                v.Note = "attend que le danger passe";

                // Il ressort quand aucun monstre n'est resté près de l'abri pendant 8 secondes (et que la cloche s'est tue).
                float safeSince = Time.time;
                while (Time.time - safeSince < 8f)
                {
                    if (v.NearestThreat(25f, door) != null || AlarmBell.Alarm) safeSince = Time.time;
                    yield return null;
                }

                v.Show(door);
                v.Sheltering = false;
                v.pendingDangerComment = true;
                v.SayIfPlayerNear("Ouf... C'est fini ?");
            }
        }

        // ================================================================== Se soigner

        protected class RecoverActivity : VillagerActivity
        {
            public RecoverActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => "Se soigne";
            public override bool CanInterrupt => false;
            public override float Score() => v.Injured ? 1.6f : 0f;

            public override IEnumerator Run()
            {
                if (!v.Hidden)
                {
                    v.Note = "rentre chez " + (v.feminine ? "elle" : "lui") + " en boitant";
                    yield return v.WalkTo(v.homeDoor);
                    v.Hide(v.homeInside);
                }
                v.Note = $"se repose jusqu'au jour {Mathf.FloorToInt(v.InjuredUntil / 24f) + 1}, {HourText(v.InjuredUntil % 24f)}";
                while (v.Injured) yield return null;

                v.Health.ResetHealth();
                v.Show(v.homeDoor);
                v.SayIfPlayerNear(v.RecoveredLine());

                // Ce qui restait dans la charrette est rangé.
                if (v.cargo.Count > 0)
                {
                    v.Note = "range ce qui reste de la charrette";
                    yield return v.GoUnload();
                    yield return v.Do(ActionType.UnloadCart);
                    v.StoreCargo();
                }
            }
        }

        // ================================================================== Dormir

        protected class SleepActivity : VillagerActivity
        {
            public SleepActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => v.Hidden ? "Dort" : "Rentre dormir";
            public override bool CanInterrupt => false;
            public override float Score()
            {
                if (v.tripInProgress) return 0f; // il ne dort pas au milieu de la route
                return v.IsSleepTime ? 1f : v.fatigue > 0.95f ? 0.8f : 0f;
            }

            public override IEnumerator Run()
            {
                if (!v.Hidden)
                {
                    yield return v.WalkTo(v.homeDoor);
                    v.SayIfPlayerNear(NPCLines.GoodNight(), 10f);
                    yield return v.Do(ActionType.Sleep);
                    v.Hide(v.homeInside);
                }
                v.Sleeping = true;
                while (v.IsSleepTime || v.fatigue > 0.15f) yield return null;

                v.Sleeping = false;
                v.fatigue = 0f;
                v.Show(v.homeDoor);
                yield return v.Do(ActionType.WakeUp);
            }

            public override void OnInterrupted() => v.Sleeping = false;
        }

        // ================================================================== Voyager (réapprovisionnement)

        protected class TripActivity : VillagerActivity
        {
            public TripActivity(VillagerBrain brain) : base(brain) { }
            public override bool CanInterrupt => false;

            public override string Label =>
                v.tripDestination != null ? $"Voyage : {v.tripDestination.displayName}" : "Prépare un voyage";

            public override float Score() => v.tripInProgress || v.TripDue ? 0.95f : 0f;

            public override IEnumerator Run()
            {
                if (!v.tripInProgress)
                {
                    v.BeginTrip();
                    if (!v.tripInProgress) { v.EndTrip(); yield break; }
                }
                TravelDestination destination = v.tripDestination;
                var route = v.tripRoute;

                // 1) Préparer le départ (le métier décide : fermer l'étal, couvrir la forge, charger la charrette...).
                if (v.tripPhase == TripPhase.Prepare)
                {
                    if (v.Hidden) v.Show(v.homeDoor);
                    v.Note = "prépare son départ";
                    yield return v.PrepareTrip(destination);
                    v.Say(v.TripDepartureLine(destination));
                    MessageLog.Add(v.TripLogLine(destination), new Color(0.85f, 0.8f, 1f));
                    v.tripPhase = TripPhase.Outbound;
                    v.tripWaypoint = 0;
                }

                // 2) L'aller : hors du village, les monstres peuvent l'attaquer.
                if (v.tripPhase == TripPhase.Outbound)
                {
                    v.Exposed = true;
                    for (; v.tripWaypoint < route.Count; v.tripWaypoint++)
                    {
                        v.Note = $"en route ({v.tripWaypoint + 1}/{route.Count})";
                        yield return v.WalkTo(route[v.tripWaypoint], false, 0.8f);
                    }
                    v.tripPhase = TripPhase.AtDestination;
                }

                // 3) Sur place : négocier et charger (ou disparaître au loin si la destination est hors de la carte).
                if (v.tripPhase == TripPhase.AtDestination)
                {
                    if (destination.offMap)
                    {
                        v.Note = "au loin, hors de la carte";
                        v.Hide();
                        yield return v.WaitGameHours(destination.hoursThere);
                        v.Show(route[route.Count - 1]);
                    }
                    else
                    {
                        v.Exposed = true;
                        v.Note = "charge la charrette";
                        yield return v.Do(ActionType.Talk);
                        float end = Now + destination.hoursThere;
                        while (Now < end)
                        {
                            yield return v.Do(ActionType.LoadCart);
                            yield return v.WaitSeconds(Random.Range(2f, 5f));
                        }
                    }
                    v.FillCargo(destination);
                    v.tripPhase = TripPhase.Return;
                    v.tripWaypoint = route.Count - 2;
                }

                // 4) Le retour (route à l'envers).
                if (v.tripPhase == TripPhase.Return)
                {
                    v.Exposed = true;
                    for (; v.tripWaypoint >= 0; v.tripWaypoint--)
                    {
                        v.Note = "rentre au village";
                        yield return v.WalkTo(route[v.tripWaypoint], false, 0.8f);
                    }
                    v.Exposed = false;
                    v.tripPhase = TripPhase.Unload;
                }

                // 5) Décharger et annoncer le retour.
                if (v.tripPhase == TripPhase.Unload)
                {
                    v.Note = "décharge la charrette";
                    yield return v.GoUnload();
                    yield return v.Do(ActionType.UnloadCart);
                    string delivered = v.StoreCargo();
                    yield return v.AnnounceArrival(destination, delivered);
                    v.EndTrip();
                }
            }
        }

        // ================================================================== Manger

        protected class EatActivity : VillagerActivity
        {
            public EatActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => "Mange";

            public override float Score()
            {
                if (v.Injured) return 0f;
                float h = v.hunger;
                if (h >= 0.55f) return 0.5f + h * 0.4f;
                bool mealTime = IsBetween(Hour, 11.5f, 13.5f) || IsBetween(Hour, v.WorkEnd, v.sleepHour - 0.5f);
                return mealTime && h >= 0.3f ? 0.75f : 0f;
            }

            public override IEnumerator Run()
            {
                // Un bavard mange à l'auberge (ou au feu de camp) avec les autres ; un solitaire y passe de temps en temps.
                Inn inn = Inn.Instance;
                bool atInn = v.UsesInn && inn != null && inn.WelcomesVillagers &&
                             (v.personality.IsTalkative || Random.value < 0.3f) &&
                             inn.TryTakeSeat(v, out _, out _);
                if (atInn)
                {
                    yield return inn.SitAndOrder(v, "mange à l'auberge");
                    v.Note = "mange";
                    yield return v.Do(ActionType.Eat);
                    yield return v.Do(ActionType.Eat, null, null, 3f);
                    inn.LeaveSeat(v);
                }
                else
                {
                    v.Note = "va manger";
                    yield return v.WalkTo(v.MealSpot);
                    v.FacingPoint = null;
                    v.Note = "mange";
                    yield return v.Do(ActionType.Sit);
                    yield return v.Do(ActionType.Eat);
                    yield return v.Do(ActionType.Eat, null, null, 3f);
                }
                v.hunger = 0f;
                v.thirst = Mathf.Max(0f, v.thirst - 0.2f);
            }

            public override void OnInterrupted() => Inn.Instance?.LeaveSeat(v);
        }

        // ================================================================== Boire au puits

        protected class DrinkActivity : VillagerActivity
        {
            public DrinkActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => "Va boire au puits";
            public override float Score() => !v.Injured && v.thirst >= 0.6f ? 0.5f + v.thirst * 0.4f : 0f;

            public override IEnumerator Run()
            {
                yield return v.WalkTo(v.DrinkSpot);
                v.FacingPoint = null;
                yield return v.Do(ActionType.Drink);
                v.thirst = 0f;
            }
        }

        // ================================================================== Soirée

        protected class EveningActivity : VillagerActivity
        {
            public EveningActivity(VillagerBrain brain) : base(brain) { }
            private bool atInn;

            public override string Label =>
                atInn ? "Soirée à l'auberge" : v.personality.IsTalkative ? "Soirée au feu de camp" : "Soirée chez " + (v.feminine ? "elle" : "lui");
            public override float Score() => v.IsEvening && !v.Injured ? 0.4f : 0f;

            public override void OnInterrupted()
            {
                atInn = false;
                Inn.Instance?.LeaveSeat(v);
            }

            public override IEnumerator Run()
            {
                // Soir de fête : tout le village se retrouve autour du feu de camp.
                if (VillageFestival.Evening && !v.HostsEvening && FlatDistance(v.transform.position, v.villageCenter) < 60f)
                {
                    yield return v.WalkTo(v.campfireSpot);
                    v.FacingPoint = v.villageCenter + Vector3.up;
                    yield return v.Do(ActionType.Sit);
                    v.Note = "fête au feu de camp";
                    while (v.IsEvening && VillageFestival.Today)
                    {
                        yield return v.WaitSeconds(Random.Range(15f, 30f));
                        if (Random.value < 0.4f) v.Act(ActionType.Cheer);
                        v.SayIfPlayerNear(NPCLines.FestivalTalk(), 12f);
                    }
                    yield break;
                }

                // Le métier a sa propre soirée (l'aubergiste range sa salle).
                IEnumerator custom = v.CustomEvening();
                if (custom != null)
                {
                    yield return custom;
                    yield break;
                }

                // Le bavard passe la soirée à l'auberge : il boit un verre et discute avec les autres villageois.
                Inn inn = Inn.Instance;
                if (v.personality.IsTalkative && v.UsesInn && inn != null && inn.WelcomesVillagers && inn.TryTakeSeat(v, out _, out _))
                {
                    atInn = true;
                    yield return inn.SitAndOrder(v, "boit un verre", false);
                    while (v.IsEvening && inn.WelcomesVillagers)
                    {
                        yield return v.WaitSeconds(Random.Range(15f, 30f));
                        NPCAgent neighbour = inn.SeatNeighbour(v);
                        if (neighbour != null) v.SayIfPlayerNear(NPCLines.TavernTalk(v, neighbour), 12f);
                        else v.SayIfPlayerNear(NPCLines.Rumor(v), 12f);
                        if (Random.value < 0.3f) inn.CallForService(v); // « Gaspard ! Un autre ! »
                    }
                    inn.LeaveSeat(v);
                    atInn = false;
                    yield break;
                }

                if (v.personality.IsTalkative)
                {
                    // Le bavard rejoint le feu du soir et raconte les rumeurs du village.
                    yield return v.WalkTo(v.campfireSpot);
                    v.FacingPoint = v.villageCenter + Vector3.up;
                    yield return v.Do(ActionType.Sit);
                    while (v.IsEvening)
                    {
                        yield return v.WaitSeconds(Random.Range(15f, 30f));
                        v.SayIfPlayerNear(NPCLines.Rumor(v), 10f);
                    }
                }
                else
                {
                    yield return v.WalkTo(v.homeDoor);
                    v.Hide(v.homeInside);
                    while (v.IsEvening) yield return null;
                    v.Show(v.homeDoor);
                }
            }
        }

        // ================================================================== Flâner

        protected class IdleActivity : VillagerActivity
        {
            public IdleActivity(VillagerBrain brain) : base(brain) { }
            public override string Label => "Flâne";
            public override float Score() => 0.05f;

            public override IEnumerator Run()
            {
                Vector2 offset = Random.insideUnitCircle * 4f;
                yield return v.WalkTo(v.homeDoor + new Vector3(offset.x, 0f, offset.y));
                v.FacingPoint = null;
                yield return v.WaitSeconds(Random.Range(5f, 10f));
            }
        }
    }
}
