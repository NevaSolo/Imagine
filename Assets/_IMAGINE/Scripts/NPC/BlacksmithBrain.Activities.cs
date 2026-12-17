using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // L'activité propre au forgeron : travailler à la forge (0,6 à 0,7 pendant les heures de travail).
    // Les autres (dormir, manger, fuir, défendre le village, voyager...) sont communes :
    // voir NPC/Activities/VillagerActivities.cs.
    public partial class BlacksmithBrain
    {
        // ================================================================== Travailler à la forge
        //
        //   1) Allumer la forge : le foyer doit chauffer (≈ 1 h de jeu) ; il actionne le soufflet.
        //   2) Toute la journée, dans l'ordre :
        //        - une commande de joueur (réparer, forger, fondre) ;
        //        - sinon, forger ce qui manque à l'armurerie, ou fondre sa propre réserve de minerai ;
        //        - sinon, livrer la caisse à l'armurerie ;
        //        - sinon, petites occupations (entretenir le feu, examiner ses outils, souffler un peu).
        //      Une commande avance par « passes » : chauffer la pièce, marteler à l'enclume, parfois tremper.
        //   3) Le soir : couvrir les braises.
        private class ForgeActivity : NPCActivity
        {
            private readonly BlacksmithBrain b;
            private float nextNoFuelLine;

            public ForgeActivity(BlacksmithBrain brain) => b = brain;

            public override string Label
            {
                get
                {
                    switch (b.forgeState)
                    {
                        case ForgeState.Heating: return "Allume la forge";
                        case ForgeState.Delivering: return "Livre l'armurerie";
                        default: return "Travaille à la forge";
                    }
                }
            }

            public override float Score()
            {
                if (!b.IsWorkTime || b.Injured || b.Traveling || b.smithy == null) return 0f;
                return 0.6f + 0.1f * b.personality.diligence;
            }

            public override IEnumerator Run()
            {
                Smithy s = b.smithy;
                bool resuming = b.forgeState == ForgeState.Pause || b.forgeState == ForgeState.Delivering;

                b.Note = "va à la forge";
                yield return b.WalkTo(b.forgeSpot, false, 0.3f);
                b.FacingPoint = b.forgeLookAt;

                // 1) Allumer (ou raviver) le feu.
                if (!s.IsHot)
                {
                    b.forgeState = ForgeState.Heating;
                    b.Note = "allume la forge";
                    if (s.heat < 0.2f)
                    {
                        yield return b.Do(ActionType.LightForge);
                        if (!resuming) b.SayIfPlayerNear(SmithLines.LightingForge());
                    }
                    while (!s.IsHot && b.IsWorkTime)
                    {
                        if (s.fuel <= 0)
                        {
                            yield return NoFuel();
                            continue;
                        }
                        b.Note = $"attise le feu ({Mathf.RoundToInt(s.heat * 100f)} %)";
                        yield return b.Do(ActionType.Bellows);
                    }
                }
                b.forgeState = ForgeState.Working;
                b.SayIfPlayerNear(resuming ? NPCLines.BackFromPause() : SmithLines.ForgeReady());
                b.Note = null;

                // 2) La journée de travail.
                while (b.IsWorkTime)
                {
                    if (s.fuel <= 0 && !s.IsHot)
                    {
                        yield return NoFuel();
                        continue;
                    }

                    SmithOrder order = s.NextOrder();
                    if (order == null && s.PlanOwnWork()) order = s.NextOrder();
                    if (order != null)
                    {
                        yield return WorkOn(order);
                        continue;
                    }
                    if (s.HasDelivery && s.supplyShop.IsOpen)
                    {
                        yield return Deliver();
                        continue;
                    }
                    yield return Chores();
                }

                // 3) Fin de journée : couvrir les braises.
                yield return CloseForge();
            }

            // Une « passe » sur une commande : chauffer la pièce, la marteler, parfois la tremper.
            private IEnumerator WorkOn(SmithOrder order)
            {
                Smithy s = b.smithy;
                float start = Now;
                b.Note = $"{order.Title} ({Mathf.RoundToInt(order.Progress * 100f)} %)";

                yield return b.WalkTo(b.forgeSpot, false, 0.3f);
                b.FacingPoint = b.forgeLookAt;
                yield return b.Do(ActionType.Bellows);

                yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                b.FacingPoint = b.anvilLookAt;
                int strikes = Random.Range(3, 6);
                for (int i = 0; i < strikes; i++) yield return b.Do(ActionType.Hammer, null, order.item);

                float worked = Mathf.Max(0f, Now - start) * b.WorkSpeed;
                if (!s.IsHot) worked *= 0.5f; // le feu faiblit : le métal se travaille mal
                bool finishing = worked >= order.workLeft;

                // On trempe la pièce à la fin (et de temps en temps pour la durcir).
                if (finishing || Random.value < 0.35f)
                {
                    yield return b.WalkTo(b.quenchSpot, false, 0.3f);
                    b.FacingPoint = b.quenchLookAt;
                    yield return b.Do(ActionType.Quench, null, order.item);
                    worked = Mathf.Max(0f, Now - start) * b.WorkSpeed * (s.IsHot ? 1f : 0.5f);
                }

                s.Work(order, worked);

                // Une commande de joueur terminée : il l'examine avant de la poser sur le présentoir.
                if (order.Ready && order.ForPlayer)
                {
                    yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                    b.FacingPoint = b.anvilLookAt;
                    yield return b.Do(ActionType.Inspect, null, order.item);
                }
            }

            // Plus de bois : il attend (et réclame du bois aux passants). Un voyage sera prévu pour le lendemain.
            private IEnumerator NoFuel()
            {
                b.Note = "plus de bois pour la forge";
                yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                b.FacingPoint = b.anvilLookAt;
                if (Time.time >= nextNoFuelLine)
                {
                    nextNoFuelLine = Time.time + 40f;
                    b.Act(ActionType.CallOut);
                    b.SayIfPlayerNear(SmithLines.NoFuel());
                }
                yield return b.WaitSeconds(6f);
            }

            // Porter la caisse à l'armurerie (Borin) et revenir.
            private IEnumerator Deliver()
            {
                Smithy s = b.smithy;
                Merchant shop = s.supplyShop;
                b.forgeState = ForgeState.Delivering;
                b.Note = $"livre {shop.merchantName}";

                Vector3 front = shop.transform.position + shop.transform.forward * 1.7f;
                yield return b.WalkTo(front, false, 0.4f);
                b.FacingPoint = shop.transform.position;
                yield return b.Do(ActionType.UnloadCart);

                string delivered = s.Deliver();
                if (!string.IsNullOrEmpty(delivered))
                {
                    string shopkeeper = shop.brain != null ? shop.brain.npcName : null;
                    b.Say(SmithLines.Delivery(shopkeeper));
                    if (shop.brain != null)
                    {
                        shop.brain.AttendTo(b.transform, 3f);
                        shop.brain.Say(SmithLines.DeliveryThanks(b.npcName));
                    }
                    MessageLog.Add($"{b.npcName} a livré {delivered} à l'étal « {shop.merchantName} ».", new Color(0.85f, 0.8f, 1f));
                }

                b.forgeState = ForgeState.Working;
                b.Note = null;
                yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                b.FacingPoint = b.anvilLookAt;
            }

            // Rien à faire : il reste près de l'enclume (les clients savent où le trouver).
            private IEnumerator Chores()
            {
                b.Note = null;
                yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                b.FacingPoint = b.anvilLookAt;
                yield return b.WaitSeconds(Random.Range(5f, 10f));

                float r = Random.value;
                if (b.fatigue > 0.6f && r < 0.4f)
                {
                    b.Note = "souffle un peu";
                    yield return b.Do(ActionType.Sit, null, null, 5f);
                    b.fatigue = Mathf.Max(0f, b.fatigue - 0.1f);
                }
                else if (r < 0.35f)
                {
                    b.Note = "entretient le feu";
                    yield return b.WalkTo(b.forgeSpot, false, 0.3f);
                    b.FacingPoint = b.forgeLookAt;
                    yield return b.Do(ActionType.Bellows);
                    yield return b.WalkTo(b.anvilSpot, false, 0.3f);
                    b.FacingPoint = b.anvilLookAt;
                }
                else if (r < 0.6f)
                {
                    b.Note = "examine ses outils";
                    yield return b.Do(ActionType.Inspect);
                }
                else if (r < 0.6f + 0.3f * b.personality.greed)
                {
                    yield return b.Do(ActionType.CountGold);
                }
                else
                {
                    b.Note = "range l'atelier";
                    yield return b.Do(ActionType.Stock);
                }
                b.Note = null;
            }

            private IEnumerator CloseForge()
            {
                b.forgeState = ForgeState.Closed; // plus de commandes : il range
                b.Note = "couvre les braises";
                yield return b.WalkTo(b.forgeSpot, false, 0.3f);
                b.FacingPoint = b.forgeLookAt;
                yield return b.Do(ActionType.CoverFire);
                b.SayIfPlayerNear(SmithLines.Closing());
                b.Note = null;
            }

            public override void OnInterrupted()
            {
                if (b.forgeState == ForgeState.Closed || b.forgeState == ForgeState.Pause) return;
                if (!b.IsWorkTime)
                {
                    b.forgeState = ForgeState.Closed;
                    b.SayIfPlayerNear(SmithLines.Closing(), 10f);
                }
                else
                {
                    b.forgeState = ForgeState.Pause; // le feu retombe doucement pendant la pause
                    b.SayIfPlayerNear(SmithLines.Pause(), 10f);
                }
            }
        }
    }
}
