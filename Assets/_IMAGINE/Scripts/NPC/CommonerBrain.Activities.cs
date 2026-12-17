using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités des villageois sans boutique (en plus de celles de VillagerBrain) :
    //
    //   Rentrer en courant .. 1,7   (enfant : le chien aboie)                        ne s'interrompt pas
    //   Regarder le duel .... 0,8   (un duel commence au cercle)
    //   Regarder le concours  0,75  (quelqu'un tire à la cible, jour de fête)
    //   Suivre un héros ..... 0,7   (enfant : un joueur de rang Héros passe au village)
    //   Travail du métier ... 0,62  (heures de travail : champ, bois, linge... ou jeux des enfants)
    public partial class CommonerBrain
    {
        protected abstract class CommonerActivity : VillagerActivity
        {
            protected readonly CommonerBrain c;
            protected CommonerActivity(CommonerBrain brain) : base(brain) => c = brain;

            protected bool Free => !c.Injured && !c.IsSleepTime && !c.Traveling && !c.InDuel;
        }

        // ================================================================== Spectateurs : le duel

        protected class WatchDuelActivity : CommonerActivity
        {
            public WatchDuelActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Regarde le duel";

            private static bool Watching(DuelArena a) =>
                a != null && (a.State == DuelArena.Phase.Countdown || a.State == DuelArena.Phase.Fight);

            public override float Score()
            {
                DuelArena arena = DuelArena.Instance;
                if (!Free || !Watching(arena) || arena.Opponent == c) return 0f;
                return FlatDistance(c.transform.position, arena.Center) < 60f ? 0.8f : 0f;
            }

            public override IEnumerator Run()
            {
                DuelArena arena = DuelArena.Instance;
                // Sa place autour du cercle : du côté opposé à l'arbitre, chacun la sienne.
                float angle = (100f + Mathf.Abs(c.npcId.GetHashCode()) % 160) * Mathf.Deg2Rad;
                Vector3 dir = arena.transform.right * Mathf.Cos(angle) + arena.transform.forward * Mathf.Sin(angle);
                Vector3 spot = arena.Center + dir * (arena.radius + 1.8f);

                c.Note = "court voir le duel";
                yield return c.WalkTo(spot, c.IsChild);
                c.FacingPoint = arena.Center + Vector3.up;
                c.Note = "encourage les combattants";
                while (Watching(arena))
                {
                    yield return c.WaitSeconds(Random.Range(2.5f, 6f));
                    if (Random.value < 0.5f) c.Act(ActionType.Cheer);
                    else c.SayIfPlayerNear(CommonerLines.CheerDuel(), 15f);
                }
                c.FacingPoint = null;
            }

            public override void OnInterrupted() => c.FacingPoint = null;
        }

        // ================================================================== Spectateurs : le concours de tir

        protected class WatchContestActivity : CommonerActivity
        {
            public WatchContestActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Regarde le concours de tir";

            public override float Score()
            {
                if (!Free || c.archeryTarget == null || !VillageFestival.ContestRunning) return 0f;
                return FlatDistance(c.transform.position, c.archeryTarget.position) < 60f ? 0.75f : 0f;
            }

            public override IEnumerator Run()
            {
                Transform target = c.archeryTarget;
                // Sur le côté de la ligne de tir (jamais devant la cible !).
                float side = (Mathf.Abs(c.npcId.GetHashCode()) % 2 == 0 ? 1f : -1f) * Random.Range(4f, 6.5f);
                Vector3 spot = target.position + target.forward * Random.Range(7f, 11f) + target.right * side;

                c.Note = "va voir le concours de tir";
                yield return c.WalkTo(spot);
                c.FacingPoint = target.position + Vector3.up;
                while (VillageFestival.ContestRunning)
                {
                    yield return c.WaitSeconds(Random.Range(3f, 7f));
                    if (Random.value < 0.5f) c.Act(ActionType.Cheer);
                    else c.SayIfPlayerNear(CommonerLines.CheerContest(), 15f);
                }
                c.FacingPoint = null;
            }

            public override void OnInterrupted() => c.FacingPoint = null;
        }

        // ================================================================== Hugo : le champ

        protected class FarmActivity : CommonerActivity
        {
            public FarmActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Travaille au champ";
            public override float Score() => c.field != null && c.IsWorkTime && !c.Injured ? 0.62f : 0f;

            public override IEnumerator Run()
            {
                VillageField field = c.field;

                // 1) Le matin : le grain des poules.
                if (c.chickensFedDay != Day)
                {
                    c.Note = "nourrit les poules";
                    yield return c.WalkTo(field.coopSpot);
                    field.CallChickens(c.transform.position + c.transform.forward * 1.2f);
                    c.SayIfPlayerNear(CommonerLines.FeedChickens(), 14f);
                    yield return c.Do(ActionType.FeedAnimals);
                    yield return c.Do(ActionType.FeedAnimals);
                    // Les œufs du nid.
                    yield return c.Do(ActionType.CollectEggs, null, field.eggItem);
                    int eggs = field.TakeNestEggs();
                    field.Eggs += eggs;
                    c.SayIfPlayerNear(AnimalLines.CollectEggs(eggs), 14f);
                    c.chickensFedDay = Day;
                }

                // 1 bis) La traite de la vache (une fois par jour, si elle est dehors).
                FarmAnimal cow = field.cow;
                if (cow != null && field.MilkedDay != Day && !cow.Inside && !cow.Injured)
                {
                    c.Note = $"trait {cow.displayName}";
                    cow.HoldStill(40f);
                    yield return c.WalkTo(cow.transform.position + cow.transform.right * 1.1f, false, 0.4f);
                    c.FacingPoint = cow.transform.position + Vector3.up * 0.6f;
                    c.SayIfPlayerNear(AnimalLines.Milking(cow.displayName), 12f);
                    yield return c.Do(ActionType.Milk);
                    yield return c.Do(ActionType.Milk);
                    field.Milk = Mathf.Min(field.maxMilk, field.Milk + field.milkPerMilking);
                    field.MilkedDay = Day;
                    cow.HoldStill(0f);
                    c.FacingPoint = null;
                }

                while (true)
                {
                    // 2) Le panier est plein (ou la journée s'achève) : livraison à l'auberge.
                    bool late = Hour >= c.WorkEnd - 1.5f;
                    Inn inn = Inn.Instance;
                    if (inn != null && inn.WelcomesVillagers && Now - c.lastDeliveryAt > 4f &&
                        (field.Basket >= 9 || (late && field.Basket + field.Eggs + field.Milk > 0)))
                    {
                        yield return Deliver(inn);
                        continue;
                    }

                    // 3) La prochaine parcelle : récolter, labourer, semer, arroser.
                    FieldPlot plot = field.NextTask(out VillageField.Task task, c.transform.position);
                    if (plot == null)
                    {
                        c.Note = "surveille son champ";
                        Vector2 offset = Random.insideUnitCircle * 3f;
                        yield return c.WalkTo(field.Center + new Vector3(offset.x, 0f, offset.y));
                        c.FacingPoint = field.Center + Vector3.up * 0.3f;
                        yield return c.Do(ActionType.Inspect);
                        yield return c.WaitSeconds(Random.Range(8f, 15f));
                        continue;
                    }

                    // Arroser : d'abord remplir les seaux au puits.
                    if (task == VillageField.Task.Water && c.waterUses <= 0)
                    {
                        c.Note = "va chercher de l'eau";
                        yield return c.WalkTo(c.wellSpot);
                        yield return c.Do(ActionType.FetchWater);
                        c.waterUses = 3;
                        c.SetCarry(true);
                    }

                    yield return c.WalkTo(plot.WorkSpot);
                    c.FacingPoint = plot.LookAt;
                    switch (task)
                    {
                        case VillageField.Task.Harvest:
                            c.Note = "récolte";
                            yield return c.Do(ActionType.Harvest);
                            yield return c.Do(ActionType.Harvest, null, field.produce);
                            int amount = plot.Harvest(); // 0 si un joueur l'a récoltée entre-temps
                            if (amount > 0)
                            {
                                field.AddToBasket(amount);
                                c.SayIfPlayerNear(CommonerLines.Harvesting(), 12f);
                            }
                            break;
                        case VillageField.Task.Plow:
                            c.Note = "laboure";
                            c.SayIfPlayerNear(CommonerLines.Plowing(), 10f);
                            for (int i = 0; i < 3; i++) yield return c.Do(ActionType.Hoe);
                            plot.Plow();
                            break;
                        case VillageField.Task.Sow:
                            c.Note = "sème";
                            c.SayIfPlayerNear(CommonerLines.Sowing(), 10f);
                            yield return c.Do(ActionType.Sow);
                            yield return c.Do(ActionType.Sow);
                            plot.Sow();
                            break;
                        case VillageField.Task.Water:
                            c.Note = "arrose";
                            yield return c.Do(ActionType.Water);
                            plot.WaterIt();
                            c.waterUses--;
                            if (c.waterUses <= 0) c.SetCarry(false);
                            if (Random.value < 0.3f) c.SayIfPlayerNear(CommonerLines.Watering(), 10f);
                            break;
                    }
                    c.FacingPoint = null;
                    yield return c.WaitSeconds(Random.Range(1f, 3f));
                }
            }

            private IEnumerator Deliver(Inn inn)
            {
                VillageField field = c.field;
                c.Note = "livre ses légumes à l'auberge";
                yield return c.WalkTo(field.basketVisual != null ? field.basketVisual.transform.position : field.Center);
                yield return c.Do(ActionType.CarryLoad);
                int amount = field.TakeBasket();
                c.SetCarry(true);

                yield return c.WalkTo(inn.DoorInside);
                yield return c.Do(ActionType.CarryLoad);
                int stored = inn.AddSupplies(field.produce, amount);
                field.AddToBasket(amount - stored); // le garde-manger était plein : il remporte le reste
                // Les œufs du matin et le lait de la vache partent avec les légumes.
                int eggs = inn.AddSupplies(field.eggItem, field.Eggs);
                field.Eggs -= eggs;
                int milk = inn.AddSupplies(field.milkItem, field.Milk);
                field.Milk -= milk;
                c.SetCarry(false);
                c.lastDeliveryAt = Now;
                if (stored + eggs + milk > 0) c.SayIfPlayerNear(CommonerLines.DeliverInn(inn.KeeperName, stored + eggs + milk), 14f);
            }

            public override void OnInterrupted()
            {
                c.FacingPoint = null;
                c.SetCarry(false);
                // Le panier qu'il portait n'est pas perdu : il retourne au bord du champ.
            }
        }

        // ================================================================== Brann : le bois

        protected class WoodcutActivity : CommonerActivity
        {
            public WoodcutActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Coupe du bois";
            public override float Score() => c.woodpile != null && c.IsWorkTime && !c.Injured ? 0.62f : 0f;

            public override IEnumerator Run()
            {
                Woodpile pile = c.woodpile;
                while (true)
                {
                    // 1) La forge de Tora manque de combustible.
                    if (c.smithy != null && c.smithy.LowFuel && pile.logs >= 4 && c.forgeDeliveredDay != Day)
                    {
                        yield return DeliverForge(pile);
                        continue;
                    }
                    // 2) Fin de journée : les bûches du feu de camp.
                    if (!pile.CampfireFedToday && Hour >= c.WorkEnd - 1f && pile.logs >= pile.campfireLogs)
                    {
                        yield return FeedCampfire(pile);
                        continue;
                    }
                    // 3) Le tas n'est pas plein : à l'orée de la forêt.
                    if (!pile.Full && c.chopSpots.Count > 0)
                    {
                        yield return ChopInForest(pile);
                        continue;
                    }
                    // 4) Tas plein : il fend des bûches devant chez lui.
                    c.Note = "fend des bûches";
                    yield return c.WalkTo(c.woodpileSpot);
                    c.FacingPoint = pile.transform.position;
                    for (int i = 0; i < 3; i++) yield return c.Do(ActionType.ChopTree, pile.gameObject, null, 0.6f);
                    yield return c.WaitSeconds(Random.Range(6f, 12f));
                }
            }

            private IEnumerator ChopInForest(Woodpile pile)
            {
                int i = Random.Range(0, c.chopSpots.Count);
                Vector3 spot = c.chopSpots[i];
                Vector3 tree = i < c.chopTrees.Count ? c.chopTrees[i] : spot + c.transform.forward;

                c.Note = "part couper du bois à l'orée";
                yield return c.WalkTo(spot);
                c.Exposed = true; // hors du village : les loups peuvent l'attaquer
                c.FacingPoint = tree + Vector3.up;
                c.Note = "abat un arbre";
                for (int k = 0; k < 6; k++)
                {
                    yield return c.Do(ActionType.ChopTree, null, null, 0.4f);
                    if (k == 2 && Random.value < 0.4f) c.SayIfPlayerNear(CommonerLines.Chopping(), 12f);
                }
                c.SayIfPlayerNear(CommonerLines.Timber(), 14f);
                yield return c.Do(ActionType.CarryLoad);
                c.carriedLogs = c.personality.IsHardWorking ? 4 : 3;
                c.SetCarry(true);
                c.FacingPoint = null;

                c.Note = "rapporte le bois";
                yield return c.WalkTo(c.woodpileSpot);
                c.Exposed = false;
                yield return c.Do(ActionType.CarryLoad);
                pile.Add(c.carriedLogs);
                c.carriedLogs = 0;
                c.SetCarry(false);
            }

            private IEnumerator DeliverForge(Woodpile pile)
            {
                int amount = pile.Take(Mathf.Min(6, c.smithy.maxFuel - c.smithy.fuel));
                c.forgeDeliveredDay = Day;
                if (amount <= 0) yield break;

                c.Note = "porte du bois à la forge";
                yield return c.Do(ActionType.CarryLoad);
                c.SetCarry(true);
                yield return c.WalkTo(c.smithyDropSpot);
                yield return c.Do(ActionType.CarryLoad);
                int stored = c.smithy.AddSupplies(c.smithy.fuelItem, amount);
                pile.Add(amount - stored);
                c.SetCarry(false);
                string smith = c.smithy.brain != null ? c.smithy.brain.npcName : "la forge";
                c.SayIfPlayerNear(CommonerLines.DeliverForge(smith), 14f);
            }

            private IEnumerator FeedCampfire(Woodpile pile)
            {
                c.Note = "porte les bûches du feu de camp";
                int amount = pile.Take(pile.campfireLogs);
                yield return c.Do(ActionType.CarryLoad);
                c.SetCarry(true);
                yield return c.WalkTo(c.campfireLogSpot);
                yield return c.Do(ActionType.CarryLoad);
                c.SetCarry(false);
                if (amount > 0) pile.CampfireFedDay = Day;
                c.SayIfPlayerNear(CommonerLines.FeedCampfire(), 12f);
            }

            public override void OnInterrupted()
            {
                c.FacingPoint = null;
                c.carriedLogs = 0; // il lâche son fagot pour fuir
                c.SetCarry(false);
                // Il reste « exposé » s'il fuit un loup en forêt (FleeActivity l'emmène vers le village).
                if (c.NearestThreat(c.FearRadius * 1.6f) == null) c.Exposed = false;
            }
        }

        // ================================================================== Maëlle : le linge, l'eau, les nouvelles

        protected class WashActivity : CommonerActivity
        {
            public WashActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Lave le linge";
            public override float Score() => c.IsWorkTime && !c.Injured ? 0.62f : 0f;

            public override IEnumerator Run()
            {
                while (true)
                {
                    Inn inn = Inn.Instance;
                    // 1) L'eau de l'auberge (une fois par jour) : elle remplit les gourdes de Gaspard.
                    if (c.waterDay != Day && Hour >= 9f && inn != null && inn.WelcomesVillagers)
                    {
                        c.Note = "porte l'eau à l'auberge";
                        yield return c.WalkTo(c.wellSpot);
                        yield return c.Do(ActionType.FetchWater);
                        c.SetCarry(true);
                        yield return c.WalkTo(inn.DoorInside);
                        yield return c.Do(ActionType.CarryLoad);
                        inn.flasks = Mathf.Max(inn.flasks, inn.maxFlasks);
                        c.SetCarry(false);
                        c.waterDay = Day;
                        c.SayIfPlayerNear(CommonerLines.WaterForInn(inn.KeeperName), 12f);
                        continue;
                    }

                    // 2) L'après-midi : le linge est sec, elle le décroche.
                    if (c.laundryOut && Hour >= 16.5f)
                    {
                        c.Note = "décroche le linge";
                        yield return c.WalkTo(c.lineSpot);
                        c.FacingPoint = c.lineLookAt;
                        yield return c.Do(ActionType.HangLaundry);
                        c.laundryOut = false;
                        c.SetLaundry(false);
                        c.FacingPoint = null;
                        continue;
                    }

                    // 3) La lessive du jour : laver au baquet, puis étendre.
                    if (c.laundryDay != Day && Hour < 15f)
                    {
                        c.Note = "lave le linge";
                        yield return c.WalkTo(c.washSpot);
                        c.FacingPoint = c.washLookAt;
                        for (int i = 0; i < 4; i++)
                        {
                            yield return c.Do(ActionType.Wash);
                            if (i == 1) c.SayIfPlayerNear(Random.value < 0.5f ? CommonerLines.Washing() : c.AnyGossip(), 12f);
                        }
                        c.SetCarry(true);
                        c.Note = "étend le linge";
                        yield return c.WalkTo(c.lineSpot);
                        c.FacingPoint = c.lineLookAt;
                        yield return c.Do(ActionType.HangLaundry);
                        yield return c.Do(ActionType.HangLaundry);
                        c.SetCarry(false);
                        c.SetLaundry(true);
                        c.laundryOut = true;
                        c.laundryDay = Day;
                        c.SayIfPlayerNear(CommonerLines.Hanging(), 10f);
                        c.FacingPoint = null;
                        continue;
                    }

                    // 4) Le reste du temps : au baquet, près du puits, elle bavarde avec qui passe.
                    c.Note = "bavarde au puits";
                    yield return c.WalkTo(c.washSpot);
                    c.FacingPoint = c.washLookAt;
                    yield return c.Do(ActionType.Wash);
                    yield return c.WaitSeconds(Random.Range(10f, 20f));
                    NPCAgent neighbour = Neighbour();
                    if (neighbour != null)
                    {
                        c.AttendTo(neighbour.transform, 4f);
                        c.SayIfPlayerNear(c.AnyGossip(), 14f);
                    }
                    else if (Random.value < 0.3f) c.SayIfPlayerNear(c.AnyGossip(), 10f);
                }
            }

            private NPCAgent Neighbour()
            {
                foreach (var npc in All)
                    if (npc != c && !npc.Hidden && FlatDistance(npc.transform.position, c.transform.position) < 4.5f) return npc;
                return null;
            }

            public override void OnInterrupted()
            {
                c.FacingPoint = null;
                c.SetCarry(false);
            }
        }

        // ================================================================== Pip et Lune : jouer

        protected class PlayActivity : CommonerActivity
        {
            public PlayActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Joue";
            public override float Score() => c.IsWorkTime && !c.Injured ? 0.62f : 0f;

            private bool Together =>
                c.playmate != null && !c.playmate.Hidden && !c.playmate.Sleeping && c.playmate.CurrentActivity is PlayActivity &&
                FlatDistance(c.playmate.transform.position, c.transform.position) < 15f;

            public override IEnumerator Run()
            {
                while (true)
                {
                    // Croc passe par là ? On va le caresser.
                    FarmAnimal dog = NearbyDog();
                    if (dog != null && Random.value < 0.25f)
                    {
                        c.Note = $"joue avec {dog.displayName}";
                        yield return c.WalkTo(dog.transform.position, true, 1f);
                        c.FacingPoint = dog.transform.position;
                        c.SayIfPlayerNear(AnimalLines.KidPetDog(dog.displayName), 12f);
                        yield return c.Do(ActionType.Pet, dog.gameObject);
                        CharacterActions.Trigger(dog, ActionType.Purr, c.gameObject);
                        c.FacingPoint = null;
                    }

                    if (!Together)
                    {
                        // Seul : il court, saute, lance des cailloux.
                        c.Note = "joue tout seul";
                        yield return c.WalkTo(RandomPoint(), Random.value < 0.5f);
                        yield return c.Do(ActionType.Play);
                        yield return c.WaitSeconds(Random.Range(2f, 5f));
                        continue;
                    }

                    // Les deux enfants changent de jeu ensemble (même créneau de jeu = même jeu).
                    int slot = Mathf.FloorToInt(Now * 2f);
                    bool duelFree = DuelArena.Instance == null || !DuelArena.Instance.Active;
                    if (slot % 3 == 2 && duelFree) yield return MockDuel();
                    else yield return Chase();
                }
            }

            private FarmAnimal NearbyDog()
            {
                foreach (var animal in FarmAnimal.All)
                    if (animal != null && animal.kind == FarmAnimal.Kind.Dog && !animal.Inside && !animal.Injured && animal.Following == null &&
                        FlatDistance(animal.transform.position, c.transform.position) < 10f)
                        return animal;
                return null;
            }

            private Vector3 RandomPoint()
            {
                Vector2 offset = Random.insideUnitCircle * c.playRadius;
                return c.playCenter + new Vector3(offset.x, 0f, offset.y);
            }

            // Chat : le meneur court d'un point à l'autre, l'autre lui court après.
            private IEnumerator Chase()
            {
                c.Note = "joue à chat";
                if (c.leader)
                {
                    yield return c.WalkTo(RandomPoint(), true);
                    c.Act(ActionType.Play);
                    if (Random.value < 0.3f) c.SayIfPlayerNear(CommonerLines.Chase(true), 12f);
                    yield return c.WaitSeconds(Random.Range(0.5f, 1.5f));
                }
                else
                {
                    yield return c.WalkTo(c.playmate.transform.position, true, 1.1f);
                    if (FlatDistance(c.playmate.transform.position, c.transform.position) < 1.4f)
                    {
                        c.Act(ActionType.Play, c.playmate.gameObject);
                        if (Random.value < 0.4f) c.SayIfPlayerNear(CommonerLines.Chase(false), 12f);
                        yield return c.WaitSeconds(1f);
                    }
                }
            }

            // Le duel pour rire, avec des bâtons : le meneur gagne toujours (c'est lui le grand).
            private IEnumerator MockDuel()
            {
                c.Note = "joue au duel";
                Vector3 spot = c.playCenter + Vector3.right * (c.leader ? 1.2f : -1.2f);
                yield return c.WalkTo(spot);
                c.FacingPoint = c.playmate.transform.position + Vector3.up;
                yield return c.Do(ActionType.Duel, c.playmate.gameObject);
                c.SayIfPlayerNear(CommonerLines.MockDuel(c.leader), 12f);
                for (int i = 0; i < 4; i++)
                {
                    c.FacingPoint = c.playmate.transform.position + Vector3.up;
                    c.Act(ActionType.Attack, c.playmate.gameObject); // pas de dégâts : c'est un jeu
                    yield return c.WaitSeconds(Random.Range(0.8f, 1.4f));
                }
                if (c.leader) yield return c.Do(ActionType.Cheer);
                else
                {
                    c.SayIfPlayerNear(CommonerLines.DuelYield(), 12f);
                    yield return c.Do(ActionType.Yield);
                }
                c.FacingPoint = null;
                // Attendre la fin du créneau (sinon ils recommenceraient aussitôt).
                int slot = Mathf.FloorToInt(Now * 2f);
                while (Mathf.FloorToInt(Now * 2f) == slot)
                {
                    yield return c.WalkTo(RandomPoint());
                    yield return c.Do(ActionType.Play);
                }
            }

            public override void OnInterrupted() => c.FacingPoint = null;
        }

        // ================================================================== Pip et Lune : suivre un héros

        protected class FollowHeroActivity : CommonerActivity
        {
            public FollowHeroActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => "Suit le héros";

            private bool HeroInVillage =>
                c.Player != null && VillageReputation.RankOf(c.Player) == ReputationRank.Hero &&
                FlatDistance(c.Player.position, c.villageCenter) < c.villageRadius;

            public override float Score()
            {
                if (!Free || Time.time < c.nextFollowAllowed || !(c.IsWorkTime || c.IsEvening)) return 0f;
                return HeroInVillage && c.DistanceToPlayer < 12f ? 0.7f : 0f;
            }

            public override IEnumerator Run()
            {
                c.nextFollowAllowed = Time.time + 300f; // une fois toutes les cinq minutes, pas plus
                c.Note = "suit le héros";
                c.Say(CommonerLines.FollowHero());
                float end = Time.time + 45f;
                while (Time.time < end && HeroInVillage && c.DistanceToPlayer < 20f)
                {
                    Vector3 behind = c.Player.position - c.Player.forward * 2.5f + c.Player.right * (c.leader ? 1f : -1f);
                    if (FlatDistance(c.transform.position, behind) > 1.5f)
                        yield return c.WalkTo(behind, c.DistanceToPlayer > 6f, 0.8f);
                    else
                    {
                        if (Random.value < 0.15f) c.Act(ActionType.Cheer);
                        yield return c.WaitSeconds(0.6f);
                    }
                }
                c.SayIfPlayerNear(CommonerLines.StopFollow(), 15f);
            }
        }

        // ================================================================== Pip et Lune : le chien aboie

        protected class RunHomeActivity : CommonerActivity
        {
            public RunHomeActivity(CommonerBrain brain) : base(brain) { }
            public override string Label => c.Hidden ? "Caché à la maison" : "Rentre en courant";
            public override bool CanInterrupt => false;
            public override float Score() => FarmAnimal.HeardFrom(c.transform.position) && !c.Sleeping && !c.Injured && !c.Traveling ? 1.7f : 0f;

            public override IEnumerator Run()
            {
                if (!c.Hidden)
                {
                    c.Act(ActionType.Worry);
                    c.Say(CommonerLines.DogBark(), 2f);
                    yield return c.WalkTo(c.homeDoor, true);
                    c.Hide(c.homeInside);
                }
                c.Note = "attend que Croc se calme";
                while (FarmAnimal.HeardFrom(c.homeDoor) || AlarmBell.Alarm || c.NearestThreat(25f, c.homeDoor) != null) yield return null;
                c.Show(c.homeDoor);
            }
        }

        // ================================================================== Pip et Lune : le soir

        // Si l'Ancien raconte ses histoires au feu de camp, ils vont l'écouter ; sinon, ils jouent devant la maison.
        private IEnumerator ChildEvening()
        {
            ElderBrain elder = null;
            foreach (var npc in All)
                if (npc is ElderBrain e) { elder = e; break; }

            bool listening = false;
            while (IsEvening)
            {
                bool story = elder != null && !elder.Hidden && elder.IsEvening &&
                             FlatDistance(elder.transform.position, elder.campfireSpot) < 4f;
                if (story)
                {
                    if (!listening)
                    {
                        Note = "écoute les histoires de l'Ancien";
                        yield return WalkTo(storySpot);
                        FacingPoint = elder.transform.position + Vector3.up;
                        yield return Do(ActionType.Sit);
                        listening = true;
                    }
                    yield return WaitSeconds(Random.Range(12f, 25f));
                    if (Random.value < 0.5f) Act(ActionType.Cheer);
                    else SayIfPlayerNear(CommonerLines.Story(), 12f);
                }
                else
                {
                    listening = false;
                    FacingPoint = null;
                    Note = "joue devant la maison";
                    Vector2 offset = Random.insideUnitCircle * 3f;
                    yield return WalkTo(homeDoor + new Vector3(offset.x, 0f, offset.y));
                    yield return Do(ActionType.Play);
                    yield return WaitSeconds(Random.Range(3f, 6f));
                }
            }
            FacingPoint = null;
            SayIfPlayerNear(CommonerLines.Bedtime(), 12f);
        }
    }
}
