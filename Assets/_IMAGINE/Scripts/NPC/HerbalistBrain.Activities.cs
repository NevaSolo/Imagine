using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités propres à l'herboriste :
    //   - tenir l'officine (0,6 à 0,7 pendant les heures de travail) ;
    //   - soigner un villageois blessé (0,85 : passe avant le travail) ;
    //   - cueillir la fleur de lune, les nuits de pleine lune (1,1 : passe avant le sommeil).
    // Les autres (dormir, manger, fuir, voyager...) sont communes : voir NPC/Activities/VillagerActivities.cs.
    public partial class HerbalistBrain
    {
        private int gatheredDay = -1;
        private float nextGardenTime = -1f;
        private int moonNight = -1;

        /// <summary>Sortir du village (cueillette) : les monstres peuvent s'en prendre à elle.</summary>
        private IEnumerator Excursion(List<Vector3> route, bool outward)
        {
            Exposed = true;
            if (outward) yield return FollowRoute(route);
            else
            {
                var back = new List<Vector3>(route);
                back.Reverse();
                yield return FollowRoute(back);
                Exposed = false;
            }
        }

        // Cueille les plantes sauvages autour d'elle. Retourne (par la liste) ce qu'elle a rangé dans ses paniers.
        private IEnumerator PickAround(ItemData herb, int maxPlants, float radius, Dictionary<ItemData, int> basket)
        {
            for (int i = 0; i < maxPlants; i++)
            {
                HerbPlant plant = HerbPlant.Nearest(transform.position, radius, herb);
                if (plant == null) yield break;
                yield return WalkTo(plant.transform.position, false, 0.7f);
                FacingPoint = plant.transform.position;
                yield return Do(ActionType.Gather, plant.gameObject, herb);
                int amount = plant.PickBy(this);
                if (amount <= 0) continue;
                basket.TryGetValue(herb, out int already);
                basket[herb] = already + amount;
            }
        }

        private string StoreBasket(Dictionary<ItemData, int> basket)
        {
            var names = new List<string>();
            foreach (var pair in basket)
            {
                int stored = apothecary.AddSupplies(pair.Key, pair.Value);
                if (stored > 0) names.Add($"{pair.Key.displayName} x{stored}");
            }
            basket.Clear();
            return string.Join(", ", names);
        }

        // ================================================================== Tenir l'officine
        //
        //   1) Le matin (une fois par jour) : la cueillette à l'orée de la forêt (feuilles d'argent).
        //   2) Ouvrir l'officine.
        //   3) Toute la journée, dans l'ordre :
        //        - de temps en temps, le jardin (arroser, récolter ce qui a poussé) ;
        //        - une préparation de joueur, sinon pour la marchande ou pour ses étagères (broyer, chaudron, fiole) ;
        //        - sinon, livrer les potions à la marchande ;
        //        - sinon, petites occupations (broyer, ranger le séchoir, compter la recette).
        //   4) Le soir : fermer.
        private class HerbalWorkActivity : NPCActivity
        {
            private readonly HerbalistBrain h;
            private readonly Dictionary<ItemData, int> basket = new Dictionary<ItemData, int>();

            public HerbalWorkActivity(HerbalistBrain brain) => h = brain;

            public override string Label => h.herbState == HerbState.Gathering ? "Cueille à l'orée de la forêt" : "Tient l'herboristerie";

            public override float Score()
            {
                if (!h.IsWorkTime || h.Injured || h.Traveling || h.apothecary == null) return 0f;
                return 0.6f + 0.1f * h.personality.diligence;
            }

            public override IEnumerator Run()
            {
                Apothecary a = h.apothecary;
                bool resuming = h.herbState == HerbState.Pause || h.herbState == HerbState.Away;

                // 1) La cueillette du matin.
                if (h.gatheredDay != Day && h.gatherRoute.Count > 0 && Hour < h.WorkStart + 3f && a.FillOf(a.leafItem) < 1f)
                {
                    h.gatheredDay = Day; // une seule tentative par jour (même si un loup l'interrompt)
                    yield return Gather();
                }
                else if (h.gatheredDay != Day) h.gatheredDay = Day;

                // 2) Ouvrir.
                yield return GoToCounter();
                if (h.herbState == HerbState.Closed || h.herbState == HerbState.Gathering)
                {
                    yield return h.Do(ActionType.OpenStall);
                    h.SayIfPlayerNear(HerbLines.Opening(), 18f);
                }
                else if (resuming) h.SayIfPlayerNear(NPCLines.BackFromPause());
                h.herbState = HerbState.Working;

                // 3) La journée.
                while (h.IsWorkTime)
                {
                    if (Now >= h.nextGardenTime && h.garden.Exists(p => p != null && p.CanPick))
                    {
                        h.nextGardenTime = Now + 3f;
                        yield return TendGarden();
                        continue;
                    }

                    HerbOrder order = a.NextOrder();
                    if (order == null && a.PlanOwnWork()) order = a.NextOrder();
                    if (order != null)
                    {
                        yield return Brew(order);
                        continue;
                    }
                    if (a.HasDelivery && a.supplyShop.IsOpen)
                    {
                        yield return Deliver();
                        continue;
                    }
                    yield return Chores();
                }

                // 4) Fermer.
                h.herbState = HerbState.Closed;
                yield return GoToCounter();
                yield return h.Do(ActionType.CloseStall);
                h.SayIfPlayerNear(HerbLines.Closing(), 15f);
                h.Note = null;
            }

            private IEnumerator GoToCounter()
            {
                yield return h.WalkTo(h.counterSpot, false, 0.3f);
                h.FacingPoint = h.counterLookAt;
            }

            // La cueillette à l'orée de la forêt : un petit voyage quotidien.
            private IEnumerator Gather()
            {
                h.herbState = HerbState.Gathering;
                h.Note = "part cueillir à l'orée de la forêt";
                h.SayIfPlayerNear(HerbLines.LeavingToGather(), 15f);
                yield return h.Excursion(h.gatherRoute, true);

                h.Note = "cueille des feuilles d'argent";
                yield return h.PickAround(h.apothecary.leafItem, 4, h.gatherRadius, basket);
                h.Note = "rentre de la cueillette";
                yield return h.Excursion(h.gatherRoute, false);

                yield return h.WalkTo(h.rackSpot, false, 0.3f);
                h.FacingPoint = h.rackLookAt;
                yield return h.Do(ActionType.Stock); // suspend les plantes au séchoir
                string stored = h.StoreBasket(basket);
                if (!string.IsNullOrEmpty(stored)) MessageLog.Add($"{h.npcName} est rentré{h.E} de la cueillette : {stored}.", new Color(0.85f, 0.8f, 1f));
                h.Note = null;
            }

            // Le jardin : arroser, récolter ce qui a repoussé.
            private IEnumerator TendGarden()
            {
                h.Note = "s'occupe de son jardin";
                yield return h.WalkTo(h.gardenSpot, false, 0.5f);
                yield return h.Do(ActionType.Water);
                foreach (var plant in h.garden)
                {
                    if (plant == null || !plant.CanPick) continue;
                    yield return h.WalkTo(plant.transform.position, false, 0.7f);
                    h.FacingPoint = plant.transform.position;
                    yield return h.Do(ActionType.Gather, plant.gameObject, plant.herb);
                    int amount = plant.PickBy(h);
                    if (amount > 0)
                    {
                        basket.TryGetValue(plant.herb, out int already);
                        basket[plant.herb] = already + amount;
                    }
                }
                h.StoreBasket(basket);
                h.Note = null;
                yield return GoToCounter();
            }

            // Une « passe » sur une préparation : broyer au mortier, remuer le chaudron, parfois mettre en fiole.
            private IEnumerator Brew(HerbOrder order)
            {
                Apothecary a = h.apothecary;
                float start = Now;
                h.Note = $"{order.Title} ({Mathf.RoundToInt(order.Progress * 100f)} %)";

                yield return GoToCounter();
                yield return h.Do(ActionType.Grind, null, order.Item);

                yield return h.WalkTo(h.cauldronSpot, false, 0.3f);
                h.FacingPoint = h.cauldronLookAt;
                h.Brewing = true;
                int stirs = Random.Range(3, 6);
                for (int i = 0; i < stirs; i++) yield return h.Do(ActionType.Stir, null, order.Item);

                float worked = Mathf.Max(0f, Now - start) * h.WorkSpeed;
                if (worked >= order.workLeft)
                {
                    yield return h.Do(ActionType.Bottle, null, order.Item);
                    worked = Mathf.Max(0f, Now - start) * h.WorkSpeed;
                }
                h.Brewing = false;
                a.Work(order, worked);
                yield return GoToCounter();
            }

            // Porter les potions de soin à l'étal de la marchande.
            private IEnumerator Deliver()
            {
                Apothecary a = h.apothecary;
                Merchant shop = a.supplyShop;
                h.herbState = HerbState.Away;
                h.awayReason = $"livrer {shop.merchantName}";
                h.Note = h.awayReason;

                Vector3 front = shop.transform.position + shop.transform.forward * 1.7f;
                yield return h.WalkTo(front, false, 0.4f);
                h.FacingPoint = shop.transform.position;
                yield return h.Do(ActionType.UnloadCart);

                string delivered = a.Deliver();
                if (!string.IsNullOrEmpty(delivered))
                {
                    string keeper = shop.brain != null ? shop.brain.npcName : null;
                    h.Say(HerbLines.Delivery(keeper));
                    if (shop.brain != null)
                    {
                        shop.brain.AttendTo(h.transform, 3f);
                        shop.brain.Say(HerbLines.DeliveryThanks(h.npcName));
                    }
                    MessageLog.Add($"{h.npcName} a livré {delivered} à l'étal « {shop.merchantName} ».", new Color(0.85f, 0.8f, 1f));
                }
                h.herbState = HerbState.Working;
                h.Note = null;
                yield return GoToCounter();
            }

            private IEnumerator Chores()
            {
                h.Note = null;
                yield return GoToCounter();
                yield return h.WaitSeconds(Random.Range(5f, 10f));

                float r = Random.value;
                if (h.fatigue > 0.6f && r < 0.3f)
                {
                    h.Note = "se repose un instant";
                    yield return h.Do(ActionType.Sit, null, null, 4f);
                    h.fatigue = Mathf.Max(0f, h.fatigue - 0.1f);
                }
                else if (r < 0.35f)
                {
                    h.Note = "broie des herbes";
                    yield return h.Do(ActionType.Grind);
                }
                else if (r < 0.6f)
                {
                    h.Note = "range le séchoir";
                    yield return h.WalkTo(h.rackSpot, false, 0.3f);
                    h.FacingPoint = h.rackLookAt;
                    yield return h.Do(ActionType.Stock);
                    yield return GoToCounter();
                }
                else if (r < 0.75f)
                {
                    h.Note = "examine une fiole";
                    yield return h.Do(ActionType.Inspect);
                }
                else if (r < 0.75f + 0.2f * h.personality.greed)
                {
                    yield return h.Do(ActionType.CountGold);
                }
                h.Note = null;
            }

            public override void OnInterrupted()
            {
                h.Brewing = false;
                if (h.herbState == HerbState.Closed || h.herbState == HerbState.Pause) return;
                if (!h.IsWorkTime)
                {
                    h.herbState = HerbState.Closed;
                    h.SayIfPlayerNear(HerbLines.Closing(), 10f);
                }
                else
                {
                    h.herbState = HerbState.Pause;
                    if (!h.Exposed) h.SayIfPlayerNear(HerbLines.Pause(), 10f);
                }
            }
        }

        // ================================================================== Soigner un villageois blessé

        private class CareActivity : NPCActivity
        {
            private readonly HerbalistBrain h;
            private VillagerBrain patient;

            public CareActivity(HerbalistBrain brain) => h = brain;

            public override string Label => patient != null ? $"Soigne {patient.npcName}" : "Soigne un blessé";

            public override float Score()
            {
                if (h.Injured || h.Traveling || h.IsSleepTime || h.Sheltering) return 0f;
                if (h.NearestThreat(h.FearRadius) != null) return 0f; // d'abord, que le danger soit passé
                return FindPatient() != null ? 0.85f : 0f;
            }

            private VillagerBrain FindPatient()
            {
                foreach (var npc in All)
                {
                    if (!(npc is VillagerBrain v) || v == h || !v.NeedsCare || v.Traveling) continue;
                    // Rentré chez lui, ou au village : elle ne court pas les routes.
                    if (v.Hidden || FlatDistance(v.transform.position, h.villageCenter) < h.villageRadius) return v;
                }
                return null;
            }

            public override IEnumerator Run()
            {
                patient = FindPatient();
                if (patient == null) yield break;
                if (h.herbState == HerbState.Working) h.herbState = HerbState.Away;
                h.awayReason = $"soigner {patient.npcName}";
                h.Note = $"court soigner {patient.npcName}";
                h.SayIfPlayerNear(HerbLines.GoingToHeal(patient.npcName), 15f);

                // Il est chez lui : elle va à sa porte. Sinon, elle le rejoint.
                Vector3 where = patient.Hidden ? patient.homeDoor : patient.transform.position;
                yield return h.WalkTo(where, true, 1.1f);
                if (patient == null || !patient.NeedsCare) yield break;
                h.FacingPoint = patient.Hidden ? patient.homeInside : patient.transform.position;

                h.Note = $"soigne {patient.npcName}";
                yield return h.Do(ActionType.Grind);
                yield return h.Do(ActionType.Treat, patient.gameObject);
                patient.ReceiveCare(h);
                h.SayIfPlayerNear(HerbLines.CareGiven(patient.npcName), 15f);
                MessageLog.Add($"{h.npcName} a soigné {patient.npcName} : sa convalescence sera deux fois plus courte.", new Color(0.85f, 0.8f, 1f));

                if (h.herbState == HerbState.Away) h.herbState = HerbState.Pause; // le travail reprendra
                h.Note = null;
                patient = null;
            }

            public override void OnInterrupted()
            {
                patient = null;
                if (h.herbState == HerbState.Away) h.herbState = HerbState.Pause;
            }
        }

        // ================================================================== La fleur de lune

        private class MoonflowerActivity : NPCActivity
        {
            private readonly HerbalistBrain h;
            private readonly Dictionary<ItemData, int> basket = new Dictionary<ItemData, int>();

            public MoonflowerActivity(HerbalistBrain brain) => h = brain;

            public override string Label => "Cueille la fleur de lune";

            private static int TonightKey => Hour >= 12f ? Day : Day - 1;

            public override float Score()
            {
                Apothecary a = h.apothecary;
                if (a == null || h.moonRoute.Count == 0 || h.Injured || h.Traveling || h.Sheltering) return 0f;
                if (!HerbPlant.FullMoonTonight || h.moonNight == TonightKey || !IsBetween(Hour, 21.5f, 1.5f)) return 0f;
                if (a.flowers >= a.maxFlowers || h.NearestThreat(h.FearRadius) != null) return 0f;
                return 1.1f; // passe avant le sommeil (mais pas une fois endormie)
            }

            public override IEnumerator Run()
            {
                h.moonNight = TonightKey; // une seule tentative par nuit de pleine lune
                if (h.Hidden) h.Show(h.homeDoor);
                h.herbState = HerbState.Closed;
                h.SayIfPlayerNear(HerbLines.MoonflowerNight(), 18f);
                MessageLog.Add($"Pleine lune : {h.npcName} part cueillir la fleur de lune près des ruines du nord. Le golem n'est pas loin...",
                               new Color(0.75f, 0.8f, 1f));

                h.Note = "marche vers les ruines sous la lune";
                yield return h.Excursion(h.moonRoute, true);
                h.Note = "cueille la fleur de lune";
                yield return h.PickAround(h.apothecary.flowerItem, 2, 12f, basket);
                h.Note = "rentre au village";
                yield return h.Excursion(h.moonRoute, false);

                string stored = h.StoreBasket(basket);
                MessageLog.Add(string.IsNullOrEmpty(stored)
                                   ? $"{h.npcName} est rentré{h.E} des ruines les mains vides."
                                   : $"{h.npcName} est rentré{h.E} des ruines avec : {stored}.",
                               new Color(0.75f, 0.8f, 1f));
                h.Note = null;
            }

            public override void OnInterrupted() => basket.Clear(); // elle a lâché son panier en fuyant
        }
    }
}
