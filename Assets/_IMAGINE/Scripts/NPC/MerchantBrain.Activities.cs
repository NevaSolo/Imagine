using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités du marchand. Chacune donne une note (Score) et se déroule étape par étape (Run).
    // Tableau des notes (la plus haute gagne) :
    //
    //   Fuir ............... 2      (monstre proche)              urgence
    //   Se soigner ......... 1,6    (blessé)                      urgence
    //   Dormir ............. 1      (la nuit)
    //   Voyager ............ 0,95   (voyage prévu, matin)          ne s'interrompt pas (sauf urgence)
    //   Manger / Boire ..... 0,7 à 0,9 (faim / soif)
    //   Tenir l'étal ....... 0,6 à 0,7 (heures d'ouverture)
    //   Soirée ............. 0,4
    //   Flâner ............. 0,05   (rien d'autre à faire)
    public partial class MerchantBrain
    {
        private abstract class MerchantActivity : NPCActivity
        {
            protected readonly MerchantBrain m;
            protected MerchantActivity(MerchantBrain brain) => m = brain;
        }

        // ================================================================== Fuir

        private class FleeActivity : MerchantActivity
        {
            public FleeActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => m.Exposed ? "Fuit un monstre" : "Se met à l'abri";

            public override float Score()
            {
                if (m.Hidden || m.Sleeping) return 0f;
                if (m.fleeing) return 2f;
                return m.NearestThreat(m.FearRadius) != null ? 2f : 0f;
            }

            public override IEnumerator Run()
            {
                m.fleeing = true;
                if (m.Exposed) yield return FleeOnTheRoad();
                else yield return HideAtHome();
                m.fleeing = false;
            }

            public override void OnInterrupted() => m.fleeing = false;

            // Sur la route : il court loin du monstre et appelle à l'aide. Les joueurs peuvent le sauver.
            private IEnumerator FleeOnTheRoad()
            {
                m.Act(ActionType.Flee);
                while (true)
                {
                    MonsterAI threat = m.NearestThreat(m.FearRadius * 1.6f);
                    if (threat == null || !m.Exposed) yield break;

                    m.Note = $"fuit ({threat.displayName})";
                    m.Act(ActionType.CallForHelp);
                    m.Say(NPCLines.CallForHelp(), 2.5f);
                    if (Time.time >= m.nextCallForHelpLog)
                    {
                        m.nextCallForHelpLog = Time.time + 15f;
                        string where = m.tripDestination != null ? $" sur la route de {m.tripDestination.displayName}" : "";
                        // 🌐 En multijoueur : entendu par les joueurs proches.
                        MessageLog.Add($"{m.npcName} appelle à l'aide{where} ! ({threat.displayName})", MessageLog.Warning);
                    }

                    // Loin du monstre, en tirant si possible vers le village.
                    Vector3 away = m.transform.position - threat.transform.position;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : m.transform.forward;
                    Vector3 toVillage = m.villageCenter - m.transform.position;
                    toVillage.y = 0f;
                    Vector3 dir = (away + toVillage.normalized * 0.5f).normalized;
                    if (Vector3.Dot(dir, away) < 0.2f) dir = away;

                    yield return m.WalkTo(m.transform.position + dir * 8f, true, 1f);
                }
            }

            // Au village : il ferme l'étal en urgence et court s'enfermer chez lui.
            private IEnumerator HideAtHome()
            {
                bool wasWorking = m.State == StallState.Open || m.State == StallState.Pause;
                if (wasWorking)
                {
                    m.State = StallState.Danger;
                    m.Act(ActionType.CloseStall);
                }
                m.Act(ActionType.Worry);
                m.Say(NPCLines.Hide(), 2.5f);
                m.Note = "court s'abriter chez lui";
                yield return m.WalkTo(m.homeDoor, true);
                m.Hide(m.homeInside);
                m.Note = "attend que le danger passe";

                // Il ressort quand aucun monstre n'est resté près de chez lui pendant 8 secondes.
                float safeSince = Time.time;
                while (Time.time - safeSince < 8f)
                {
                    if (m.NearestThreat(25f, m.homeDoor) != null) safeSince = Time.time;
                    yield return null;
                }

                m.Show(m.homeDoor);
                if (m.State == StallState.Danger) m.State = StallState.Closed;
                m.pendingDangerComment = true;
                m.SayIfPlayerNear("Ouf... C'est fini ?");
            }
        }

        // ================================================================== Se soigner

        private class RecoverActivity : MerchantActivity
        {
            public RecoverActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Se soigne";
            public override bool CanInterrupt => false;
            public override float Score() => m.Injured ? 1.6f : 0f;

            public override IEnumerator Run()
            {
                m.State = StallState.Injured;
                if (!m.Hidden)
                {
                    m.Note = "rentre chez lui en boitant";
                    yield return m.WalkTo(m.homeDoor);
                    m.Hide(m.homeInside);
                }
                m.Note = $"se repose jusqu'au jour {Mathf.FloorToInt(m.InjuredUntil / 24f) + 1}, {HourText(m.InjuredUntil % 24f)}";
                while (m.Injured) yield return null;

                m.Health.ResetHealth();
                m.Show(m.homeDoor);
                m.State = StallState.Closed;
                m.SayIfPlayerNear(NPCLines.Recovered(m.E));

                // Ce qui restait dans la charrette est rangé sur l'étal.
                if (m.cargo.Count > 0)
                {
                    m.Note = "range ce qui reste de la charrette";
                    yield return m.WalkTo(m.stallSpot, false, 0.3f);
                    m.FacingPoint = m.stallLookAt;
                    yield return m.Do(ActionType.UnloadCart);
                    m.DeliverCargo();
                }
            }
        }

        // ================================================================== Dormir

        private class SleepActivity : MerchantActivity
        {
            public SleepActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => m.Hidden ? "Dort" : "Rentre dormir";
            public override bool CanInterrupt => false;
            public override float Score()
            {
                if (m.tripInProgress) return 0f; // il ne dort pas au milieu de la route
                return m.IsSleepTime ? 1f : m.fatigue > 0.95f ? 0.8f : 0f;
            }

            public override IEnumerator Run()
            {
                if (!m.Hidden)
                {
                    yield return m.WalkTo(m.homeDoor);
                    m.SayIfPlayerNear(NPCLines.GoodNight(), 10f);
                    yield return m.Do(ActionType.Sleep);
                    m.Hide(m.homeInside);
                }
                m.Sleeping = true;
                while (m.IsSleepTime || m.fatigue > 0.15f) yield return null;

                m.Sleeping = false;
                m.fatigue = 0f;
                m.Show(m.homeDoor);
                yield return m.Do(ActionType.WakeUp);
            }

            public override void OnInterrupted() => m.Sleeping = false;
        }

        // ================================================================== Voyager (réapprovisionnement)

        private class TripActivity : MerchantActivity
        {
            public TripActivity(MerchantBrain brain) : base(brain) { }
            public override bool CanInterrupt => false;

            public override string Label =>
                m.tripDestination != null ? $"Voyage : {m.tripDestination.displayName}" : "Prépare un voyage";

            public override float Score() => m.tripInProgress || m.TripDue ? 0.95f : 0f;

            public override IEnumerator Run()
            {
                if (!m.tripInProgress)
                {
                    m.BeginTrip();
                    if (!m.tripInProgress) { m.EndTrip(); yield break; }
                }
                MerchantDestination destination = m.tripDestination;
                var route = m.tripRoute;

                // 1) Préparer la charrette (l'animal et la charrette seront ajoutés avec les animaux).
                if (m.tripPhase == TripPhase.Prepare)
                {
                    if (m.Hidden) m.Show(m.homeDoor);
                    m.Note = "prépare la charrette";
                    yield return m.WalkTo(m.stallSpot, false, 0.3f);
                    m.FacingPoint = m.stallLookAt;
                    m.State = StallState.Traveling;
                    yield return m.Do(ActionType.CloseStall);
                    yield return m.Do(ActionType.LoadCart);
                    yield return m.Do(ActionType.HarnessAnimal);
                    yield return m.Do(ActionType.Announce);
                    m.Say(NPCLines.TripDeparture(destination.displayName));
                    MessageLog.Add($"{m.npcName} part vers {destination.displayName}. Le marché est fermé pendant son voyage.",
                                   new Color(0.85f, 0.8f, 1f));
                    m.tripPhase = TripPhase.Outbound;
                    m.tripWaypoint = 0;
                }

                // 2) L'aller : hors du village, les monstres peuvent l'attaquer.
                if (m.tripPhase == TripPhase.Outbound)
                {
                    m.Exposed = true;
                    for (; m.tripWaypoint < route.Count; m.tripWaypoint++)
                    {
                        m.Note = $"en route ({m.tripWaypoint + 1}/{route.Count})";
                        yield return m.WalkTo(route[m.tripWaypoint], false, 0.8f);
                    }
                    m.tripPhase = TripPhase.AtDestination;
                }

                // 3) Sur place : négocier et charger (ou disparaître au loin si la destination est hors de la carte).
                if (m.tripPhase == TripPhase.AtDestination)
                {
                    if (destination.offMap)
                    {
                        m.Note = "au loin, hors de la carte";
                        m.Hide();
                        yield return m.WaitGameHours(destination.hoursThere);
                        m.Show(route[route.Count - 1]);
                    }
                    else
                    {
                        m.Exposed = true;
                        m.Note = "négocie et charge la marchandise";
                        yield return m.Do(ActionType.Talk);
                        float end = Now + destination.hoursThere;
                        while (Now < end)
                        {
                            yield return m.Do(ActionType.LoadCart);
                            yield return m.WaitSeconds(Random.Range(2f, 5f));
                        }
                    }
                    m.FillCargo(destination);
                    m.tripPhase = TripPhase.Return;
                    m.tripWaypoint = route.Count - 2;
                }

                // 4) Le retour (route à l'envers).
                if (m.tripPhase == TripPhase.Return)
                {
                    m.Exposed = true;
                    for (; m.tripWaypoint >= 0; m.tripWaypoint--)
                    {
                        m.Note = "rentre au village";
                        yield return m.WalkTo(route[m.tripWaypoint], false, 0.8f);
                    }
                    m.Exposed = false;
                    m.tripPhase = TripPhase.Unload;
                }

                // 5) Décharger et annoncer l'arrivage.
                if (m.tripPhase == TripPhase.Unload)
                {
                    m.Note = "décharge la charrette";
                    yield return m.WalkTo(m.stallSpot, false, 0.3f);
                    m.FacingPoint = m.stallLookAt;
                    yield return m.Do(ActionType.UnloadCart);
                    string delivered = m.DeliverCargo();
                    yield return m.Do(ActionType.Announce);
                    m.Say(NPCLines.NewArrival(m.E));
                    MessageLog.Add(string.IsNullOrEmpty(delivered)
                                       ? $"{m.npcName} est rentré{m.E} de {destination.displayName}."
                                       : $"Nouvel arrivage chez {m.npcName} : {delivered} !",
                                   MessageLog.Good);
                    m.EndTrip();
                }
            }
        }

        // ================================================================== Tenir l'étal

        private class WorkActivity : MerchantActivity
        {
            public WorkActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Tient l'étal";

            public override float Score()
            {
                if (!m.IsOpenTime || m.Injured || m.tripInProgress) return 0f;
                return 0.6f + 0.1f * m.personality.diligence;
            }

            public override IEnumerator Run()
            {
                m.Note = "va à l'étal";
                yield return m.WalkTo(m.stallSpot, false, 0.3f);
                m.FacingPoint = m.stallLookAt;

                if (m.State == StallState.Pause)
                {
                    m.State = StallState.Open;
                    m.SayIfPlayerNear(NPCLines.BackFromPause());
                }
                else if (m.State != StallState.Open)
                {
                    m.Note = "ouvre l'étal";
                    yield return m.Do(ActionType.OpenStall);
                    yield return m.Do(ActionType.Stock);
                    m.State = StallState.Open;
                    m.SayIfPlayerNear(NPCLines.Opening());
                }
                m.Note = null;

                // Les petites occupations derrière le comptoir.
                while (m.IsOpenTime)
                {
                    yield return m.WaitSeconds(Random.Range(6f, 14f));
                    if (m.fatigue > 0.6f && Random.value < 0.5f)
                    {
                        m.Note = "se repose sur son tabouret";
                        yield return m.Do(ActionType.Sit, null, null, 6f);
                        m.fatigue = Mathf.Max(0f, m.fatigue - 0.1f);
                        m.Note = null;
                    }
                    else if (m.hunger > 0.4f && Random.value < 0.25f)
                    {
                        m.Note = "croque une pomme";
                        yield return m.Do(ActionType.Eat);
                        m.hunger = Mathf.Max(0f, m.hunger - 0.25f);
                        m.Note = null;
                    }
                    else if (Random.value < Mathf.Lerp(0.15f, 0.5f, m.personality.greed))
                    {
                        yield return m.Do(ActionType.CountGold);
                    }
                    else
                    {
                        yield return m.Do(ActionType.Stock); // range l'étal
                    }
                }
                m.CloseForTheDay();
            }

            public override void OnInterrupted()
            {
                if (m.State != StallState.Open) return;
                if (!m.IsOpenTime) m.CloseForTheDay();
                else
                {
                    m.State = StallState.Pause; // panneau « De retour bientôt »
                    m.SayIfPlayerNear(NPCLines.Pause(), 10f);
                }
            }
        }

        private void CloseForTheDay()
        {
            if (State != StallState.Open && State != StallState.Pause) return;
            State = StallState.Closed;
            Act(ActionType.CloseStall);
            SayIfPlayerNear(NPCLines.Closing());
        }

        // ================================================================== Manger

        private class EatActivity : MerchantActivity
        {
            public EatActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Mange";

            public override float Score()
            {
                if (m.Injured) return 0f;
                float h = m.hunger;
                if (h >= 0.55f) return 0.5f + h * 0.4f;
                bool mealTime = IsBetween(Hour, 11.5f, 13.5f) || IsBetween(Hour, m.CloseHour, m.sleepHour - 0.5f);
                return mealTime && h >= 0.3f ? 0.75f : 0f;
            }

            public override IEnumerator Run()
            {
                // Un bavard mange au feu de camp avec les autres ; un solitaire mange chez lui.
                Vector3 spot = m.personality.IsTalkative ? m.campfireSpot : m.homeDoor;
                m.Note = "va manger";
                yield return m.WalkTo(spot);
                m.FacingPoint = null;
                m.Note = "mange";
                yield return m.Do(ActionType.Sit);
                yield return m.Do(ActionType.Eat);
                yield return m.Do(ActionType.Eat, null, null, 3f);
                m.hunger = 0f;
                m.thirst = Mathf.Max(0f, m.thirst - 0.2f);
            }
        }

        // ================================================================== Boire au puits

        private class DrinkActivity : MerchantActivity
        {
            public DrinkActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Va boire au puits";
            public override float Score() => !m.Injured && m.thirst >= 0.6f ? 0.5f + m.thirst * 0.4f : 0f;

            public override IEnumerator Run()
            {
                yield return m.WalkTo(m.wellSpot);
                m.FacingPoint = null;
                yield return m.Do(ActionType.Drink);
                m.thirst = 0f;
            }
        }

        // ================================================================== Soirée

        private class EveningActivity : MerchantActivity
        {
            public EveningActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => m.personality.IsTalkative ? "Soirée au feu de camp" : "Soirée chez lui";
            public override float Score() => m.IsEvening && !m.Injured ? 0.4f : 0f;

            public override IEnumerator Run()
            {
                if (m.personality.IsTalkative)
                {
                    // Le bavard rejoint le feu du soir et raconte les rumeurs du village.
                    yield return m.WalkTo(m.campfireSpot);
                    m.FacingPoint = m.villageCenter + Vector3.up;
                    yield return m.Do(ActionType.Sit);
                    while (m.IsEvening)
                    {
                        yield return m.WaitSeconds(Random.Range(15f, 30f));
                        m.SayIfPlayerNear(NPCLines.Rumor(m), 10f);
                    }
                }
                else
                {
                    yield return m.WalkTo(m.homeDoor);
                    m.Hide(m.homeInside);
                    while (m.IsEvening) yield return null;
                    m.Show(m.homeDoor);
                }
            }
        }

        // ================================================================== Flâner

        private class IdleActivity : MerchantActivity
        {
            public IdleActivity(MerchantBrain brain) : base(brain) { }
            public override string Label => "Flâne";
            public override float Score() => 0.05f;

            public override IEnumerator Run()
            {
                Vector2 offset = Random.insideUnitCircle * 4f;
                yield return m.WalkTo(m.homeDoor + new Vector3(offset.x, 0f, offset.y));
                m.FacingPoint = null;
                yield return m.WaitSeconds(Random.Range(5f, 10f));
            }
        }
    }
}
