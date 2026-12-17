using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    // Les activités propres au chasseur :
    //   - la chasse de l'aube (0,72 : une fois par jour, au lever) ;
    //   - le travail au camp (0,6 à 0,7 pendant les heures de travail) ;
    //   - la battue (0,9 : trop de loups autour du camp).
    // Sa soirée (feu de camp, parfois l'auberge) remplace celle des villageois : voir CustomEvening.
    // Les autres (dormir, manger, fuir, défendre, voyager...) sont communes : voir NPC/Activities/VillagerActivities.cs.
    public partial class HunterBrain
    {
        private int huntedDay = -1;
        private int innDeliveryDay = -1;
        private int armoryDeliveryDay = -1;
        private int eveningDecisionDay = -1;

        /// <summary>Sortir du camp (chasse, route du village) : les monstres peuvent s'en prendre à lui.</summary>
        private IEnumerator Excursion(List<Vector3> route, bool outward, bool exposedAtEnd = true)
        {
            Exposed = true;
            if (outward)
            {
                yield return FollowRoute(route);
                Exposed = exposedAtEnd;
            }
            else
            {
                var back = new List<Vector3>(route);
                back.Reverse();
                yield return FollowRoute(back);
                Exposed = false;
            }
        }

        private IEnumerator GoTo(Vector3 spot, Vector3 lookAt)
        {
            yield return WalkTo(spot, false, 0.3f);
            FacingPoint = lookAt;
        }

        /// <summary>Une flèche (visible) vers ce point. damage 0 = pour l'effet (la chasse du gibier est « simulée »).</summary>
        private void LooseArrow(Vector3 at, float damage)
        {
            Vector3 from = transform.position + Vector3.up * 1.5f + transform.forward * 0.5f;
            Vector3 dir = (at - from).normalized;
            Projectile.Launch(from, dir * 38f, damage, gameObject, null, aimDistance + 20f);
        }

        // ================================================================== La chasse de l'aube
        //
        //   1) Partir vers le terrain de chasse (exposé aux loups !).
        //   2) Jusqu'à deux bêtes : pister, s'approcher à portée, viser, tirer. Touché → dépecer sur place.
        //   3) Relever les collets.
        //   4) Rentrer, suspendre la viande au séchoir.
        private class HuntActivity : NPCActivity
        {
            private readonly HunterBrain h;
            private string stored = "";

            public HuntActivity(HunterBrain brain) => h = brain;

            public override string Label => "Chasse à l'aube";

            public override float Score()
            {
                HuntingCamp c = h.camp;
                if (c == null || h.huntRoute.Count == 0 || h.huntedDay == Day) return 0f;
                if (h.Injured || h.Traveling || h.IsSleepTime || h.Sheltering) return 0f;
                if (!IsBetween(Hour, h.WakeHour, h.WakeHour + 3.5f) || c.quiver <= 0) return 0f;
                if (c.meat >= c.maxMeat && c.hides >= c.maxHides) return 0f; // réserves pleines : il laisse la forêt tranquille
                return 0.72f;
            }

            public override IEnumerator Run()
            {
                HuntingCamp c = h.camp;
                h.huntedDay = Day; // une seule chasse par jour (même interrompue par un loup)
                h.huntState = HuntState.Hunting;
                stored = "";
                h.Note = "part chasser";
                h.SayIfPlayerNear(HuntLines.LeavingToHunt(), 15f);
                yield return h.Excursion(h.huntRoute, true);

                int kills = 0;
                for (int tries = 0; tries < 4 && kills < 2 && c.quiver > 0; tries++)
                {
                    GameAnimal prey = FindPrey();
                    if (prey == null) break;
                    string kind = prey.displayName;

                    h.Note = $"piste un {kind.ToLower()}";
                    h.FacingPoint = prey.transform.position;
                    yield return h.Do(ActionType.Track, prey.gameObject);
                    h.SayIfPlayerNear(HuntLines.Tracking(), 12f);

                    // S'approcher à portée de tir, sans courir (petits pas : la bête bouge).
                    float giveUp = Time.time + 40f;
                    while (prey != null && !prey.IsDead && Time.time < giveUp &&
                           FlatDistance(h.transform.position, prey.transform.position) > h.aimDistance)
                    {
                        Vector3 to = prey.transform.position - h.transform.position;
                        to.y = 0f;
                        float step = Mathf.Min(to.magnitude - h.aimDistance + 1f, 6f);
                        yield return h.WalkTo(h.transform.position + to.normalized * step, false, 0.5f);
                    }
                    if (prey == null || prey.IsDead || FlatDistance(h.transform.position, prey.transform.position) > h.aimDistance + 3f) continue;

                    h.Note = $"vise un {kind.ToLower()}";
                    h.FacingPoint = prey.transform.position;
                    yield return h.Do(ActionType.Aim, prey.gameObject, h.bowItem);
                    if (prey == null || prey.IsDead) continue;

                    c.quiver--;
                    h.Act(ActionType.ShootArrow, prey.gameObject, h.bowItem);
                    Vector3 target = prey.transform.position + Vector3.up * 0.5f;
                    bool hit = Random.value < 0.6f + 0.3f * h.personality.diligence;
                    if (hit)
                    {
                        prey.KillBy(h);
                        h.LooseArrow(target, 0f);
                        h.SayIfPlayerNear(HuntLines.Hit(kind), 15f);
                        yield return h.WaitSeconds(0.8f);

                        h.Note = $"dépèce un {kind.ToLower()}";
                        yield return h.WalkTo(prey.transform.position, false, 1f);
                        h.FacingPoint = prey.transform.position;
                        yield return h.Do(ActionType.Skin, prey.gameObject);
                        string got = c.StoreGame(kind);
                        prey.Butchered();
                        if (!string.IsNullOrEmpty(got)) stored = string.IsNullOrEmpty(stored) ? got : stored + ", " + got;
                        kills++;
                    }
                    else
                    {
                        h.LooseArrow(target + h.transform.right * Random.Range(-1.5f, 1.5f) + Vector3.up * 0.8f, 0f);
                        prey.Startle(h.transform.position);
                        h.SayIfPlayerNear(HuntLines.Missed(), 15f);
                        yield return h.WaitSeconds(1f);
                    }
                }

                if (kills == 0)
                {
                    h.noGameStreak++;
                    h.SayIfPlayerNear(HuntLines.NoGame(), 15f);
                }
                else h.noGameStreak = 0;

                // Les collets : un lièvre, parfois.
                if (h.trapSpots.Count > 0)
                {
                    h.SayIfPlayerNear(HuntLines.Traps(), 12f);
                    foreach (var trap in h.trapSpots)
                    {
                        h.Note = "relève ses collets";
                        yield return h.WalkTo(trap, false, 0.6f);
                        yield return h.Do(ActionType.SetTrap);
                        if (Random.value < 0.4f)
                        {
                            string got = c.StoreGame("Lièvre");
                            if (!string.IsNullOrEmpty(got)) stored = string.IsNullOrEmpty(stored) ? got : stored + ", " + got;
                        }
                    }
                }

                h.Note = "rentre au camp";
                yield return h.Excursion(h.huntRoute, false);
                yield return h.GoTo(h.rackSpot, h.rackLookAt);
                yield return h.Do(ActionType.Stock);
                h.huntState = HuntState.Camp;
                h.SayIfPlayerNear(HuntLines.BackFromHunt(), 15f);
                MessageLog.Add(string.IsNullOrEmpty(stored)
                                   ? $"{h.npcName} est rentré{h.E} de la chasse bredouille."
                                   : $"{h.npcName} est rentré{h.E} de la chasse : {stored}.",
                               new Color(0.9f, 0.8f, 0.55f));
                h.Note = null;
            }

            // La bête la plus proche du terrain de chasse (un cerf d'abord, s'il manque de viande ou de peaux).
            private GameAnimal FindPrey()
            {
                HuntingCamp c = h.camp;
                bool wantDeer = c.LowMeat || c.hides < c.maxHides / 2;
                GameAnimal best = null;
                float bestScore = float.MaxValue;
                foreach (var animal in GameAnimal.All)
                {
                    if (animal == null || animal.IsDead) continue;
                    float d = FlatDistance(h.transform.position, animal.transform.position);
                    if (d > h.huntRadius) continue;
                    float score = d - (wantDeer && animal.displayName == "Cerf" ? 12f : 0f);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = animal;
                    }
                }
                return best;
            }

            public override void OnInterrupted()
            {
                // Rattrapé par un loup : la viande déjà dépecée reste au camp (StoreGame range tout de suite).
                if (h.huntState == HuntState.Hunting) h.huntState = HuntState.Camp;
            }
        }

        // ================================================================== Le travail au camp
        //
        //   Dans l'ordre :
        //     - prévenir quand une commande de joueur est prête ;
        //     - livrer la viande à l'auberge (une fois par jour, si son garde-manger baisse)
        //       et le cuir tanné à l'armurerie (si une armure manque) ;
        //     - tanner une peau, fumer de la viande, tailler des flèches ;
        //     - sinon, petites occupations (surveiller la lisière, s'asseoir, compter son or).
        private class CampWorkActivity : NPCActivity
        {
            private readonly HunterBrain h;

            public CampWorkActivity(HunterBrain brain) => h = brain;

            public override string Label => h.huntState == HuntState.Delivering ? "Livre le village" : "Travaille au camp";

            public override float Score()
            {
                if (!h.IsWorkTime || h.Injured || h.Traveling || h.camp == null) return 0f;
                return 0.6f + 0.1f * h.personality.diligence;
            }

            public override IEnumerator Run()
            {
                HuntingCamp c = h.camp;
                h.huntState = HuntState.Camp;
                yield return h.GoTo(h.counterSpot, h.counterLookAt);
                h.Exposed = false; // de retour au camp (après une fuite, par exemple)

                while (h.IsWorkTime)
                {
                    AnnounceReadyOrders();

                    bool inn = c.InnNeedsMeat && h.innDeliveryDay != Day && c.inn.WelcomesVillagers && h.villageRoute.Count > 0;
                    bool armory = c.ArmoryNeedsLeather && h.armoryDeliveryDay != Day && c.armory.IsOpen && h.villageRoute.Count > 0;
                    if (inn || armory)
                    {
                        yield return DeliverVillage(inn, armory);
                        continue;
                    }

                    var tanned = c.ShelfEntry(c.tannedItem);
                    var jerky = c.ShelfEntry(c.jerkyItem);
                    bool canTan = c.hides > 0 && tanned != null && tanned.quantity < tanned.maxQuantity;
                    bool canSmoke = c.meat > c.keepMeat && jerky != null && jerky.quantity < jerky.maxQuantity;

                    if (canTan || c.HasPendingOrder(HuntOrderKind.Tan) && Random.value < 0.3f)
                    {
                        h.Note = "tanne une peau";
                        yield return h.GoTo(h.frameSpot, h.frameLookAt);
                        yield return h.Do(ActionType.Tan);
                        h.SayIfPlayerNear(HuntLines.Tanning(), 8f);
                        yield return h.Do(ActionType.Tan);
                        if (canTan) c.TanOne();
                    }
                    else if (canSmoke || c.HasPendingOrder(HuntOrderKind.Smoke) && Random.value < 0.3f)
                    {
                        h.Note = "fume de la viande";
                        yield return h.GoTo(h.rackSpot, h.rackLookAt);
                        yield return h.Do(ActionType.SmokeMeat);
                        h.SayIfPlayerNear(HuntLines.Smoking(), 8f);
                        yield return h.Do(ActionType.SmokeMeat);
                        if (canSmoke) c.SmokeSome();
                    }
                    else if (c.NeedsArrows)
                    {
                        h.Note = "taille des flèches";
                        yield return h.GoTo(h.counterSpot, h.counterLookAt);
                        yield return h.Do(ActionType.Inspect, null, c.arrowItem);
                        h.SayIfPlayerNear(HuntLines.Arrows(), 8f);
                        yield return h.Do(ActionType.Inspect, null, c.arrowItem);
                        c.MakeArrows(3);
                    }
                    else yield return Chores();

                    h.Note = null;
                    yield return h.GoTo(h.counterSpot, h.counterLookAt);
                    yield return h.WaitSeconds(Random.Range(3f, 7f));
                }
                h.Note = null;
            }

            private void AnnounceReadyOrders()
            {
                HuntingCamp c = h.camp;
                HuntOrder order;
                while ((order = c.NextFreshlyReady(h.announcedOrders)) != null)
                {
                    h.announcedOrders.Add(order);
                    if (h.Player == null || PlayerIdOf(h.Player) != order.ownerId) continue;
                    if (h.DistanceToPlayer < 25f)
                    {
                        h.Act(ActionType.Announce);
                        h.Say(HuntLines.OrderReady(order));
                    }
                    MessageLog.Add($"{order.Title} : c'est prêt au camp des chasseurs !", MessageLog.Good);
                }
                h.announcedOrders.RemoveWhere(o => !c.orders.Contains(o)); // récupérées : on oublie
            }

            // Porter la viande à l'auberge et le cuir à l'armurerie (Gaspard n'a plus besoin de venir).
            private IEnumerator DeliverVillage(bool inn, bool armory)
            {
                HuntingCamp c = h.camp;
                h.huntState = HuntState.Delivering;
                h.Note = "part livrer le village";
                if (inn) h.innDeliveryDay = Day;
                if (armory) h.armoryDeliveryDay = Day;
                yield return h.GoTo(h.rackSpot, h.rackLookAt);
                yield return h.Do(ActionType.LoadCart);
                yield return h.Excursion(h.villageRoute, true, false); // au village, plus de danger

                if (inn && c.inn != null)
                {
                    Inn place = c.inn;
                    h.Note = "livre la viande à l'auberge";
                    yield return h.WalkTo(place.DoorOutside, false, 0.6f);
                    yield return h.Do(ActionType.UnloadCart);
                    string delivered = c.DeliverToInn();
                    if (!string.IsNullOrEmpty(delivered))
                    {
                        string keeper = place.brain != null ? place.brain.npcName : null;
                        h.SayIfPlayerNear(HuntLines.InnDelivery(keeper), 15f);
                        if (place.brain != null)
                        {
                            place.brain.AttendTo(h.transform, 3f);
                            place.brain.SayIfPlayerNear(HuntLines.InnThanks(h.npcName), 15f);
                        }
                        MessageLog.Add($"{h.npcName} a livré {delivered} à l'auberge « {place.innName} ».", new Color(0.9f, 0.8f, 0.55f));
                    }
                }

                if (armory && c.armory != null)
                {
                    Merchant shop = c.armory;
                    h.Note = $"livre du cuir à {shop.merchantName}";
                    Vector3 front = shop.transform.position + shop.transform.forward * 1.7f;
                    yield return h.WalkTo(front, false, 0.4f);
                    h.FacingPoint = shop.transform.position;
                    yield return h.Do(ActionType.UnloadCart);
                    if (c.DeliverToArmory())
                    {
                        string keeper = shop.brain != null ? shop.brain.npcName : null;
                        h.SayIfPlayerNear(HuntLines.ArmoryDelivery(keeper), 15f);
                        if (shop.brain != null)
                        {
                            shop.brain.AttendTo(h.transform, 3f);
                            shop.brain.SayIfPlayerNear(HuntLines.ArmoryThanks(h.npcName), 15f);
                        }
                        MessageLog.Add($"{h.npcName} a livré du cuir tanné à « {shop.merchantName} » : une armure de cuir de plus en vente.",
                                       new Color(0.9f, 0.8f, 0.55f));
                    }
                }

                h.Note = "rentre au camp";
                yield return h.WalkTo(h.villageRoute[h.villageRoute.Count - 1], false, 1f);
                yield return h.Excursion(h.villageRoute, false);
                h.huntState = HuntState.Camp;
                h.Note = null;
            }

            private IEnumerator Chores()
            {
                h.Note = null;
                float r = Random.value;
                if (h.fatigue > 0.6f && r < 0.3f)
                {
                    h.Note = "se repose un instant";
                    yield return h.GoTo(h.fireSpot, h.fireLookAt);
                    yield return h.Do(ActionType.Sit, null, null, 4f);
                    h.fatigue = Mathf.Max(0f, h.fatigue - 0.1f);
                }
                else if (r < 0.35f)
                {
                    // Il surveille la lisière : les loups, le gibier.
                    h.Note = "surveille la lisière";
                    Vector2 look = Random.insideUnitCircle.normalized * 15f;
                    h.FacingPoint = h.camp.Center + new Vector3(look.x, 0f, look.y);
                    yield return h.Do(ActionType.Point);
                    yield return h.WaitSeconds(Random.Range(4f, 8f));
                }
                else if (r < 0.6f)
                {
                    h.Note = "aiguise son couteau";
                    yield return h.Do(ActionType.Inspect);
                }
                else if (r < 0.75f)
                {
                    h.Note = "range le séchoir";
                    yield return h.GoTo(h.rackSpot, h.rackLookAt);
                    yield return h.Do(ActionType.Stock);
                }
                else if (r < 0.75f + 0.2f * h.personality.greed)
                {
                    yield return h.Do(ActionType.CountGold);
                }
                else yield return h.WaitSeconds(Random.Range(5f, 10f));
                h.Note = null;
            }

            public override void OnInterrupted()
            {
                if (h.huntState == HuntState.Delivering) h.huntState = HuntState.Camp;
            }
        }

        // ================================================================== La battue
        //
        //   Trop de loups autour du camp (voir HuntingCamp.TryStartBattue) : il sort à leur rencontre et tire de loin.
        //   Le loup touché charge : s'il arrive au camp, Rurik le combat au corps à corps (DefendActivity) ;
        //   ailleurs, il recule vers le camp (FleeActivity). Deux loups abattus, et la forêt est tranquille.
        private class BattueActivity : NPCActivity
        {
            private readonly HunterBrain h;
            private MonsterAI target;

            public BattueActivity(HunterBrain brain) => h = brain;

            public override string Label => target != null ? $"Battue ({target.displayName})" : "Battue contre les loups";

            public override float Score()
            {
                HuntingCamp c = h.camp;
                if (c == null || !c.BattueActive || h.battueKills >= c.battueBounty.count) return 0f;
                if (h.Injured || h.Traveling || h.IsSleepTime || h.Hidden || h.Sheltering || c.quiver <= 0) return 0f;
                if (h.Health.Normalized < 0.6f) return 0f;
                return NearestWolf() != null ? 0.9f : 0f;
            }

            private MonsterAI NearestWolf()
            {
                HuntingCamp c = h.camp;
                MonsterAI best = null;
                float bestDistance = float.MaxValue;
                foreach (var m in MonsterAI.All)
                {
                    if (m == null || m.IsDead || m.displayName != c.battueBounty.target) continue;
                    if (FlatDistance(m.transform.position, c.Center) > c.battueRadius) continue;
                    float d = FlatDistance(m.transform.position, h.transform.position);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = m;
                    }
                }
                return best;
            }

            public override IEnumerator Run()
            {
                HuntingCamp c = h.camp;
                h.huntState = HuntState.Battue;
                h.Exposed = true;
                h.SayIfPlayerNear(HuntLines.BattueStart(), 25f);

                while (h.battueKills < c.battueBounty.count && c.quiver > 0 && h.Health.Normalized >= 0.6f)
                {
                    target = NearestWolf();
                    if (target == null) break;
                    h.Note = $"traque un {target.displayName.ToLower()}";

                    float distance = FlatDistance(h.transform.position, target.transform.position);
                    if (distance > h.aimDistance)
                    {
                        Vector3 to = target.transform.position - h.transform.position;
                        to.y = 0f;
                        float step = Mathf.Min(distance - h.aimDistance + 1f, 5f);
                        yield return h.WalkTo(h.transform.position + to.normalized * step, false, 0.4f);
                        continue;
                    }

                    h.StopMoving();
                    h.FacingPoint = target.transform.position;
                    yield return h.Do(ActionType.Aim, target.gameObject, h.bowItem);
                    if (target == null || target.IsDead) continue;
                    c.quiver--;
                    h.Act(ActionType.ShootArrow, target.gameObject, h.bowItem);
                    // Une vraie flèche : elle peut rater (le loup bouge) et elle blesse vraiment.
                    Vector3 aim = target.transform.position + Vector3.up * 0.7f + Random.insideUnitSphere * 0.5f;
                    h.LooseArrow(aim, h.bowDamage);
                    yield return h.WaitSeconds(1.2f);
                }

                target = null;
                h.Exposed = false;
                h.huntState = HuntState.Camp;
                h.Note = null;
                if (h.battueKills >= c.battueBounty.count) h.SayIfPlayerNear(HuntLines.BattueOver(), 25f);
                yield return h.GoTo(h.counterSpot, h.counterLookAt);
            }

            public override void OnInterrupted()
            {
                target = null;
                if (h.huntState == HuntState.Battue) h.huntState = HuntState.Camp;
            }
        }

        // ================================================================== La soirée
        //
        // D'habitude : assis à son feu, en silence (quelques mots si on vient le voir).
        // Un soir sur quatre : une bière à l'auberge, puis retour au camp avant de dormir.
        protected override IEnumerator CustomEvening() => Evening();

        private IEnumerator Evening()
        {
            Inn inn = Inn.Instance;
            bool decideToday = eveningDecisionDay != Day;
            eveningDecisionDay = Day;
            bool goInn = decideToday && villageRoute.Count > 0 && inn != null && inn.WelcomesVillagers && Random.value < 0.25f;

            if (goInn && inn.TryTakeSeat(this, out _, out _))
            {
                huntState = HuntState.Away;
                awayReason = "boire une bière à l'auberge";
                Note = "va boire une bière à l'auberge";
                yield return Excursion(villageRoute, true, false);
                yield return inn.SitAndOrder(this, "boit une bière", false);
                SayIfPlayerNear(HuntLines.EveningInn(), 12f);
                while (IsEvening && !IsBetween(Hour, sleepHour - 1f, sleepHour) && inn.WelcomesVillagers)
                {
                    yield return WaitSeconds(Random.Range(20f, 35f));
                    if (Random.value < 0.3f) SayIfPlayerNear(NPCLines.Rumor(this), 12f);
                }
                inn.LeaveSeat(this);
                Note = "rentre au camp";
                yield return WalkTo(villageRoute[villageRoute.Count - 1], false, 1f);
                yield return Excursion(villageRoute, false);
                huntState = HuntState.Camp;
                Note = null;
            }

            yield return GoTo(fireSpot, fireLookAt);
            Exposed = false;
            huntState = HuntState.Camp;
            yield return Do(ActionType.Sit);
            while (IsEvening)
            {
                yield return WaitSeconds(Random.Range(20f, 40f));
                if (Random.value < 0.5f) SayIfPlayerNear(HuntLines.EveningFire(), 10f);
            }
        }
    }
}
