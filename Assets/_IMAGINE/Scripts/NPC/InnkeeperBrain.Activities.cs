using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // L'activité propre à l'aubergiste : tenir l'auberge (0,6 à 0,7 pendant les heures d'ouverture).
    // Les autres (dormir, manger, fuir, voyager...) sont communes : voir NPC/Activities/VillagerActivities.cs.
    public partial class InnkeeperBrain
    {
        // Le jour où la mise en place a été faite (ouvrir, balayer, l'eau, le feu, le plat du jour).
        private int preparedDay = -1;

        // ================================================================== Tenir l'auberge
        //
        //   1) La mise en place (une fois par jour) : ouvrir les volets, balayer, remplir les gourdes au puits,
        //      allumer le feu de la cuisine, cuisiner le plat du jour. Puis il ouvre.
        //   2) Toute la journée : servir les tables qui l'appellent, sinon les petites occupations du comptoir
        //      (essuyer, tirer à boire, balayer, remuer la marmite, compter la recette...).
        //      Le soir, il allume les lanternes.
        //   3) La fermeture : éteindre les lanternes et le feu.
        private class TavernActivity : NPCActivity
        {
            private readonly InnkeeperBrain g;

            public TavernActivity(InnkeeperBrain brain) => g = brain;

            public override string Label =>
                g.tavernState == TavernState.Preparing ? "Prépare l'auberge" : "Tient l'auberge";

            public override float Score()
            {
                if (!g.IsWorkTime || g.Injured || g.Traveling || g.inn == null) return 0f;
                return 0.6f + 0.1f * g.personality.diligence;
            }

            public override IEnumerator Run()
            {
                Inn inn = g.inn;
                bool resuming = g.tavernState == TavernState.Pause;

                // 1) La mise en place du jour.
                if (g.preparedDay != Day)
                {
                    g.tavernState = TavernState.Preparing;
                    yield return Prepare();
                    g.preparedDay = Day;
                    g.tavernState = TavernState.Open;
                    g.SayIfPlayerNear(InnLines.Opening(inn.TodaysDish), 20f);
                }
                else
                {
                    if (!inn.FireLit) inn.SetFire(true);
                    g.tavernState = TavernState.Open;
                    if (resuming) g.SayIfPlayerNear(NPCLines.BackFromPause());
                }
                yield return GoToCounter();

                // 2) La journée.
                while (g.IsWorkTime)
                {
                    if (!inn.LampsLit && Hour >= 18f) yield return LightLamps(true);

                    InnSeat seat = inn.NextServiceRequest();
                    if (seat != null)
                    {
                        yield return Serve(seat);
                        continue;
                    }
                    yield return Chores();
                }

                // 3) La fermeture.
                yield return Close();
            }

            // ------------------------------------------------------------------ Mise en place

            private IEnumerator Prepare()
            {
                Inn inn = g.inn;

                g.Note = "ouvre les volets";
                yield return GoToCounter();
                yield return g.Do(ActionType.OpenStall);

                g.Note = "balaie la salle";
                yield return g.WalkTo(g.hallSpot, false, 0.4f);
                yield return g.Do(ActionType.Sweep);
                yield return g.Do(ActionType.Sweep);

                // L'eau du jour : remplir les gourdes au puits.
                if (inn.flasks < inn.maxFlasks)
                {
                    g.Note = "va chercher de l'eau";
                    yield return g.WalkTo(g.wellSpot, false, 0.4f);
                    g.FacingPoint = g.villageCenter;
                    yield return g.Do(ActionType.FetchWater);
                    inn.RefillFlasks();
                }

                // Le feu de la cuisine, puis le plat du jour.
                g.Note = "allume le feu de la cuisine";
                yield return GoToKitchen();
                yield return g.Do(ActionType.LightForge);
                inn.SetFire(true);

                if (inn.TodaysDish == null && inn.food > 0)
                {
                    g.Note = "cuisine le plat du jour";
                    for (int i = 0; i < 3; i++) yield return g.Do(ActionType.Cook);
                    InnDish dish = inn.CookDishOfTheDay();
                    if (dish != null)
                    {
                        g.SayIfPlayerNear(InnLines.DishReady(dish), 20f);
                        MessageLog.Add($"{g.npcName} a préparé le plat du jour : {dish.displayName} ({inn.DishPortions} parts).",
                                       new Color(0.85f, 0.8f, 1f));
                    }
                }
                g.Note = null;
            }

            // ------------------------------------------------------------------ Service

            private IEnumerator GoToCounter()
            {
                yield return g.WalkTo(g.counterSpot, false, 0.3f);
                g.FacingPoint = g.counterLookAt;
            }

            private IEnumerator GoToKitchen()
            {
                yield return g.WalkTo(g.kitchenSpot, false, 0.3f);
                g.FacingPoint = g.kitchenLookAt;
            }

            private IEnumerator Serve(InnSeat seat)
            {
                NPCAgent customer = seat.occupant;
                string name = customer != null ? customer.npcName : "un client";
                g.Note = $"sert {name}";

                // Un repas se prend à la marmite, une boisson au tonneau.
                if (seat.ordersMeal) yield return GoToKitchen();
                else yield return GoToCounter();
                yield return g.Do(seat.ordersMeal ? ActionType.Cook : ActionType.PourDrink);

                if (seat.occupant != customer || !seat.wantsService)
                {
                    g.Note = null;
                    yield break; // le client est parti entre-temps
                }

                yield return g.WalkTo(seat.serveSpot, false, 0.3f);
                g.FacingPoint = seat.spot;
                yield return g.Do(ActionType.Serve, customer != null ? customer.gameObject : null);
                g.inn.Served(seat);
                if (customer != null)
                {
                    g.SayIfPlayerNear(InnLines.ServeVillager(customer.npcName), 12f);
                    if (Random.value < 0.5f) customer.SayIfPlayerNear(InnLines.CustomerThanks(g.npcName), 12f);
                }
                g.Note = null;
                yield return GoToCounter();
            }

            // ------------------------------------------------------------------ Les petites occupations

            private IEnumerator Chores()
            {
                g.Note = null;
                yield return GoToCounter();
                yield return g.WaitSeconds(Random.Range(4f, 9f));
                if (g.inn.NextServiceRequest() != null) yield break;

                float r = Random.value;
                if (g.fatigue > 0.6f && r < 0.3f)
                {
                    g.Note = "s'assoit un instant";
                    yield return g.Do(ActionType.Sit, null, null, 4f);
                    g.fatigue = Mathf.Max(0f, g.fatigue - 0.1f);
                }
                else if (r < 0.3f)
                {
                    g.Note = "essuie le comptoir";
                    yield return g.Do(ActionType.Wipe);
                }
                else if (r < 0.45f)
                {
                    g.Note = "tire une chope";
                    yield return g.Do(ActionType.PourDrink);
                }
                else if (r < 0.6f)
                {
                    g.Note = "remue la marmite";
                    yield return GoToKitchen();
                    yield return g.Do(ActionType.Cook);
                    if (!g.inn.FireLit) g.inn.SetFire(true);
                    yield return GoToCounter();
                }
                else if (r < 0.72f)
                {
                    g.Note = "balaie";
                    yield return g.WalkTo(g.hallSpot, false, 0.4f);
                    yield return g.Do(ActionType.Sweep);
                    yield return GoToCounter();
                }
                else if (r < 0.72f + 0.15f * g.personality.greed)
                {
                    yield return g.Do(ActionType.CountGold);
                }
                else if (g.personality.IsTalkative)
                {
                    // Le bavard raconte les nouvelles à qui veut l'entendre.
                    g.SayIfPlayerNear(Random.value < 0.5f ? InnLines.VillageNews(g) : NPCLines.Rumor(g), 12f);
                }
                g.Note = null;
            }

            private IEnumerator LightLamps(bool on)
            {
                g.Note = on ? "allume les lanternes" : "éteint les lanternes";
                yield return g.WalkTo(g.hallSpot, false, 0.4f);
                yield return g.Do(ActionType.LightLamp);
                g.inn.SetLamps(on);
                g.Note = null;
                if (on) yield return GoToCounter();
            }

            private IEnumerator Close()
            {
                Inn inn = g.inn;
                g.tavernState = TavernState.Closed; // plus de commandes : il range
                inn.ClearSeats();
                g.SayIfPlayerNear(InnLines.Closing(), 15f);
                if (inn.LampsLit) yield return LightLamps(false);
                g.Note = "éteint le feu";
                yield return GoToKitchen();
                yield return g.Do(ActionType.CoverFire);
                inn.SetFire(false);
                g.Note = null;
            }

            public override void OnInterrupted()
            {
                if (g.tavernState == TavernState.Closed || g.tavernState == TavernState.Pause) return;
                if (!g.IsWorkTime)
                {
                    g.tavernState = TavernState.Closed;
                    g.inn.ClearSeats();
                    g.inn.SetLamps(false);
                    g.inn.SetFire(false);
                    g.SayIfPlayerNear(InnLines.Closing(), 10f);
                }
                else
                {
                    // Une mise en place interrompue reprendra au retour (preparedDay n'a pas changé).
                    g.tavernState = TavernState.Pause;
                    g.SayIfPlayerNear(InnLines.Pause(), 10f);
                }
            }
        }
    }
}
