using System.Collections.Generic;
using UnityEngine;

namespace Imagine.UI
{
    // Les écrans des métiers du village, dans le style de la maquette (voir ServiceScreen).
    // Toute la logique est celle des anciens panneaux IMGUI de GameHUD : seul l'affichage change.

    // ====================================================================== Forge

    public class SmithyScreen : ServiceScreen
    {
        private readonly Smithy smithy;

        public SmithyScreen(Smithy smithy, int tab) : base(tab) => this.smithy = smithy;

        protected override string Title => smithy.smithyName;
        protected override string Keeper => smithy.SmithName;
        protected override string Greeting => "« Le fer n'attend pas. Qu'est-ce qu'il te faut ? »";
        protected override NPCAgent Npc => smithy.brain;
        protected override ItemData Currency => smithy.currency;
        protected override bool InRange() => Near(smithy, 6f);
        protected override string ClosedReason() => smithy.IsOpen ? null : $"{smithy.smithyName} fermée : {smithy.ClosedReason}.";

        protected override string[] TabNames()
        {
            int ready = smithy.ReadyCountFor(inventory);
            return new[] { "Réparer", "Commander", "Fondre", "Vendre", ready > 0 ? $"Commandes ({ready})" : "Mes commandes" };
        }

        protected override string Header()
        {
            string fire = smithy.IsHot ? "<color=#ffa040>chaude</color>"
                        : smithy.heat > 0.05f ? $"<color=#ffcf80>chauffe ({Mathf.RoundToInt(smithy.heat * 100f)} %)</color>"
                        : Soft("froide");
            return $"Forge : {fire}\nBois : <b>{smithy.fuel}</b>/{smithy.maxFuel}\nMinerai : <b>{smithy.ore}</b>/{smithy.maxOre}\nLingots : <b>{smithy.ingots}</b>/{smithy.maxIngots}";
        }

        protected override void BuildTab(int tab)
        {
            switch (tab)
            {
                case 0: Repair(); break;
                case 1: Forge(); break;
                case 2: Smelt(); break;
                case 3: Sell(); break;
                default: Orders(); break;
            }
        }

        private void Repair()
        {
            Note("L'objet est confié à la forge, puis récupéré remis à neuf (onglet « Mes commandes »).");
            bool any = false;
            var slots = inventory.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty || !slot.item.HasDurability || slot.durability >= slot.item.maxDurability) continue;
                any = true;
                int index = i;
                string problem = smithy.RepairProblem(slot, inventory);
                int price = problem == null ? smithy.RepairPrice(slot, inventory) : 0;
                string equipped = equipment != null && equipment.IsEquippedSlot(i) ? Soft(" (équipé)") : "";
                Row(slot.item.displayName + equipped,
                    $"Usure {slot.durability}/{slot.item.maxDurability}" + (problem == null ? $" · {Gold(price)}" : ""),
                    "Réparer", problem, () => smithy.Repair(index, inventory), slot.item);
            }
            if (!any) Note("Aucun objet usé dans ton inventaire.");
        }

        private void Forge()
        {
            Note($"Apporte les lingots (tu en as {inventory.Count(smithy.ingotItem)}) et paie la façon. " +
                 $"Il t'en manque ? La forge les fournit à {smithy.IngotPrice(inventory)} or pièce.");
            foreach (var recipe in smithy.recipes)
            {
                if (recipe == null || recipe.result == null) continue;
                var r = recipe;
                string problem = smithy.ForgeProblem(recipe, inventory);
                int missing = smithy.MissingIngots(recipe, inventory);
                string ingots = missing > 0 ? $"{recipe.ingots} lingots (dont {missing} de la forge)" : $"{recipe.ingots} lingots";
                Row(recipe.result.displayName, $"{ingots} · {Gold(smithy.ForgePrice(recipe, inventory))} · ≈ {recipe.hours:0.#} h de travail",
                    "Commander", problem, () => smithy.Commission(r, inventory), recipe.result);
            }
        }

        private void Smelt()
        {
            ItemData ore = smithy.oreItem;
            if (ore == null) return;
            Note($"{smithy.oreForOneIngot} {ore.displayName.ToLower()} → 1 lingot. Gratuit : la forge garde " +
                 $"{Mathf.Max(0, smithy.oreForOneIngot - 2)} minerai(s) pour sa peine. Tu as {inventory.Count(ore)} minerai(s).");
            Row($"Fondre {smithy.oreForOneIngot} minerais → 1 lingot", null, "Fondre", smithy.SmeltProblem(inventory),
                () => smithy.Smelt(inventory), smithy.ingotItem != null ? smithy.ingotItem : ore);
        }

        private void Sell()
        {
            Note("La forge rachète bois, minerai et lingots. Elle paie plus cher quand elle en manque.");
            foreach (var item in new[] { smithy.fuelItem, smithy.oreItem, smithy.ingotItem })
            {
                if (item == null) continue;
                ItemData material = item;
                int have = inventory.Count(item);
                bool full = smithy.StockOf(item) >= smithy.MaxOf(item);
                string problem = full ? "la forge en a assez" : have <= 0 ? "tu n'en as pas" : null;
                Row(item.displayName, $"Tu en as {have} · +{Gold(smithy.MaterialPrice(item, inventory))}", "Vendre 1", problem,
                    () => smithy.SellMaterial(material, inventory), item);
            }
        }

        private void Orders()
        {
            var mine = smithy.OrdersOf(inventory);
            if (mine.Count == 0) { Note("Aucune commande en cours."); return; }
            foreach (var order in mine)
            {
                var o = order;
                if (order.Ready) Row(order.Title, Good("Prête !"), "Récupérer", null, () => smithy.Collect(o, inventory));
                else Row(order.Title, $"{Mathf.RoundToInt(order.Progress * 100f)} % — {smithy.ReadyEstimate(order)}", null, null, null);
            }
        }
    }

    // ====================================================================== Auberge

    public class InnScreen : ServiceScreen
    {
        private readonly Inn inn;

        public InnScreen(Inn inn) => this.inn = inn;

        protected override string Title => inn.innName;
        protected override string Keeper => inn.KeeperName;
        protected override string Greeting => "« Entre, il fait meilleur près du feu. »";
        protected override NPCAgent Npc => inn.brain;
        protected override ItemData Currency => inn.currency;
        protected override bool InRange() => Near(inn, 6f);
        protected override string ClosedReason() => inn.IsOpen ? null : $"{inn.innName} : {inn.ClosedReason}.";
        protected override string[] TabNames() => new[] { "Manger", "Chambre", "Provisions", "Vendre", "Rumeurs" };

        protected override string Header()
        {
            InnDish dish = inn.TodaysDish;
            string dishText = dish != null ? $"{dish.displayName} ({inn.DishPortions} part{(inn.DishPortions > 1 ? "s" : "")})" : "pas encore prêt";
            return $"Plat du jour : <b>{dishText}</b>\nGarde-manger : <b>{inn.food}</b>/{inn.maxFood}\nGourdes : <b>{inn.flasks}</b>/{inn.maxFlasks}";
        }

        protected override void BuildTab(int tab)
        {
            switch (tab)
            {
                case 0: Eat(); break;
                case 1: Room(); break;
                case 2: Provisions(); break;
                case 3: Sell(); break;
                default: Rumors(); break;
            }
        }

        private void Eat()
        {
            Note($"Un repas remplit la faim et la soif et donne « Bien nourri » ({Mathf.RoundToInt(inn.wellFedHours)} h : la vie remonte doucement).");
            Row("Repas chaud", Gold(inn.MealPrice(inventory)), "Manger", inn.MealProblem(), () => inn.Meal(inventory), inn.cookedMeat);
            InnDish dish = inn.TodaysDish;
            if (dish != null)
                Row(dish.displayName, $"{dish.description} · {Gold(inn.DishPrice(inventory))}", "Commander", inn.DishProblem(), () => inn.Dish(inventory));
            else
                Row("Plat du jour", "Pas encore prêt.", "Commander", inn.DishProblem(), () => inn.Dish(inventory));
        }

        private void Room()
        {
            if (inn.HasRoom(inventory))
            {
                Note($"Ta chambre est louée jusqu'au {inn.RoomUntilText(inventory)}. Tu y réapparaîtras si tu meurs.");
                bool night = NPCAgent.Hour >= 18f || NPCAgent.Hour < 6f;
                Row(night ? "Dormir jusqu'au matin (7h00)" : "Faire une sieste (3 h)", "Soigné et « Reposé » au réveil.",
                    "Dormir", inn.SleepProblem(inventory), () => inn.Sleep(inventory));
                Row($"Prolonger de {Mathf.RoundToInt(inn.roomDays)} jours", Gold(inn.RoomPrice(inventory)), "Prolonger", null, () => inn.RentRoom(inventory));
            }
            else
            {
                Note($"Une chambre pour {Mathf.RoundToInt(inn.roomDays)} jours : tu peux y dormir (la nuit passe, tu es soigné et « Reposé ») " +
                     "et tu y réapparais si tu meurs.");
                Row("Louer une chambre", Gold(inn.RoomPrice(inventory)), "Louer", null, () => inn.RentRoom(inventory));
            }
        }

        private void Provisions()
        {
            Note("De quoi tenir pendant une expédition.");
            foreach (var item in new[] { inn.cookedMeat, inn.waterFlask })
            {
                if (item == null) continue;
                ItemData provision = item;
                Row(item.displayName, $"{item.description} · {Gold(inn.ProvisionPrice(item, inventory))}", "Acheter", inn.ProvisionProblem(item),
                    () => inn.BuyProvision(provision, inventory), item);
            }
        }

        private void Sell()
        {
            Note("L'aubergiste rachète de quoi cuisiner. Plus son garde-manger est vide, plus il paie.");
            foreach (var item in new[] { inn.rawMeat, inn.berries, inn.vegetables, inn.eggs, inn.milk })
            {
                if (item == null) continue;
                ItemData food = item;
                int have = inventory.Count(item);
                string problem = have <= 0 ? "tu n'en as pas" : inn.food >= inn.maxFood ? "garde-manger plein" : null;
                Row(item.displayName, $"Tu en as {have} · +{Gold(inn.FoodPrice(item, inventory))}", "Vendre 1", problem, () => inn.SellFood(food, inventory), item);
            }
        }

        private void Rumors()
        {
            Row("Les nouvelles du village", "Gratuit.", "Écouter", null, () => inn.News(inventory));
            int price = inn.TipPrice(inventory);
            Row("Un indice sur le monde", price > 0 ? Gold(price) : Good("Offert aux habitués."), "Demander", null, () => inn.Tip(inventory));
            if (!string.IsNullOrEmpty(inn.LastTold))
            {
                Space(10f);
                Text($"« {inn.LastTold} »", 20f, ImagineTheme.OrPale, ImagineTheme.TitleItalicFont);
            }
        }
    }

    // ====================================================================== Herboristerie

    public class ApothecaryScreen : ServiceScreen
    {
        private readonly Apothecary a;

        public ApothecaryScreen(Apothecary apothecary, int tab) : base(tab) => a = apothecary;

        protected override string Title => a.apothecaryName;
        protected override string Keeper => a.HerbalistName;
        protected override string Greeting => "« Une plaie, une fièvre, un poison ? Montre-moi. »";
        protected override NPCAgent Npc => a.brain;
        protected override ItemData Currency => a.currency;
        protected override bool InRange() => Near(a, 6f);
        protected override string ClosedReason() => a.IsOpen ? null : $"{a.apothecaryName} fermée : {a.ClosedReason}.";

        protected override string[] TabNames()
        {
            int ready = a.ReadyCountFor(inventory);
            return new[] { "Remèdes", "Soins", ready > 0 ? $"Commander ({ready})" : "Commander", "Vendre", "Herbier" };
        }

        protected override string Header() =>
            $"Feuilles : <b>{a.leaves}</b>/{a.maxLeaves}\nRacines : <b>{a.roots}</b>/{a.maxRoots}\nFleurs de lune : <b>{a.flowers}</b>/{a.maxFlowers}";

        protected override void BuildTab(int tab)
        {
            switch (tab)
            {
                case 0: Remedies(); break;
                case 1: Care(); break;
                case 2: Orders(); break;
                case 3: Sell(); break;
                default: Herbal(); break;
            }
        }

        private void Remedies()
        {
            Note("Ce qui est sur les étagères. Le stock se refait au chaudron.");
            foreach (var entry in a.shelf)
            {
                if (entry.item == null) continue;
                var e = entry;
                Row($"{entry.item.displayName} {Soft($"(x{entry.quantity})")}", $"{entry.item.description} · {Gold(a.RemedyPrice(entry, inventory))}",
                    "Acheter", entry.quantity <= 0 ? "épuisé" : null, () => a.BuyRemedy(e, inventory), entry.item);
            }
        }

        private void Care()
        {
            var buffs = PlayerBuffs.Of(inventory);
            bool poisoned = buffs != null && buffs.IsPoisoned;
            if (health != null)
                Gauge("Ta vie", health.Current / Mathf.Max(1f, health.Max), new Color(0.78f, 0.2f, 0.18f),
                      $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Max)}", 160f);
            if (poisoned) Text(Bad("<b>Empoisonné</b>"));
            Note($"Elle referme tes plaies et chasse le poison. Gratuit si tu es à moins de {Mathf.RoundToInt(a.freeHealBelow * 100f)} % de vie.");
            string problem = a.HealProblem(inventory);
            int price = problem == null ? a.HealPrice(inventory) : 0;
            Row("Se faire soigner", price > 0 ? Gold(price) : Good("Gratuit."), "Soigner", problem, () => a.Heal(inventory));
        }

        private void Orders()
        {
            Note("Apporte les plantes : elle prépare le remède au chaudron.");
            foreach (var recipe in a.OrderableRecipes())
            {
                var r = recipe;
                Row(recipe.result.displayName, $"{Apothecary.IngredientsText(recipe, a)} + {Gold(a.OrderPrice(recipe, inventory))}",
                    "Commander", a.OrderProblem(recipe, inventory), () => a.Commission(r, inventory), recipe.result);
            }
            var mine = a.OrdersOf(inventory);
            if (mine.Count == 0) return;
            Heading("Mes préparations");
            foreach (var order in mine)
            {
                var o = order;
                if (order.Ready) Row(order.Item.displayName, Good("Prête !"), "Récupérer", null, () => a.Collect(o, inventory), order.Item);
                else Row(order.Item.displayName, $"{Mathf.RoundToInt(order.Progress * 100f)} % — {a.ReadyEstimate(order)}", null, null, null, order.Item);
            }
        }

        private void Sell()
        {
            Note("Elle rachète les plantes. Plus sa réserve est vide, plus elle paie.");
            foreach (var item in new[] { a.leafItem, a.rootItem, a.flowerItem })
            {
                if (item == null) continue;
                ItemData herb = item;
                int have = inventory.Count(item);
                string problem = have <= 0 ? "tu n'en as pas" : a.StockOf(item) >= a.MaxOf(item) ? "elle en a assez" : null;
                Row(item.displayName, $"Tu en as {have} · +{Gold(a.HerbPrice(item, inventory))}", "Vendre 1", problem, () => a.SellHerb(herb, inventory), item);
            }
        }

        private void Herbal()
        {
            foreach (var note in a.herbalNotes) Bullet(note);
            Heading("Ses recettes");
            Note($"Il faut sa confiance. {a.teachPrice} or la leçon.");
            foreach (var recipe in a.teachable)
            {
                if (recipe == null) continue;
                var r = recipe;
                Row(recipe.DisplayName, $"{RecipeData.StationName(recipe.requiredStation)} : {Ingredients(recipe)}", "Apprendre",
                    a.TeachProblem(recipe, inventory), () => a.Teach(r, inventory), recipe.result);
            }
        }

        internal static string Ingredients(RecipeData recipe)
        {
            var parts = new List<string>();
            foreach (var i in recipe.ingredients) parts.Add($"{i.amount} {i.item.displayName.ToLower()}");
            return string.Join(" + ", parts);
        }
    }

    // ====================================================================== Camp des chasseurs

    public class HuntingCampScreen : ServiceScreen
    {
        private readonly HuntingCamp c;

        public HuntingCampScreen(HuntingCamp camp, int tab) : base(tab) => c = camp;

        protected override string Title => c.campName;
        protected override string Keeper => c.HunterName;
        protected override string Greeting => "« Les bêtes laissent des traces. Il suffit de savoir lire. »";
        protected override NPCAgent Npc => c.brain;
        protected override ItemData Currency => c.currency;
        protected override bool InRange() => Near(c, 7f);
        protected override string ClosedReason() => c.IsOpen ? null : $"{c.campName} : {c.ClosedReason}.";

        protected override string[] TabNames()
        {
            int ready = c.ReadyCountFor(inventory);
            int done = c.DoneCountFor(inventory);
            return new[]
            {
                "Acheter", "Vendre", ready > 0 ? $"Tanner / Fumer ({ready})" : "Tanner / Fumer",
                done > 0 ? $"Primes ({done} !)" : c.BattueActive ? "Primes (battue)" : "Primes", "Pistes",
            };
        }

        protected override string Header() =>
            $"Viande : <b>{c.meat}</b>/{c.maxMeat}\nPeaux : <b>{c.hides}</b>/{c.maxHides}\nCrocs : <b>{c.fangs}</b>/{c.maxFangs}\nBois de cerf : <b>{c.antlers}</b>/{c.maxAntlers}";

        protected override void BuildTab(int tab)
        {
            switch (tab)
            {
                case 0: Buy(); break;
                case 1: Sell(); break;
                case 2: Orders(); break;
                case 3: Bounties(); break;
                default: Tracks(); break;
            }
        }

        private void Buy()
        {
            Note("Ce que le camp produit. La viande séchée et le cuir viennent de sa chasse.");
            foreach (var entry in c.shelf)
            {
                if (entry.item == null) continue;
                var e = entry;
                int amount = c.BuyAmount(entry);
                string lot = c.BundleOf(entry.item) > 1 ? $" · lot de {Mathf.Max(amount, 1)}" : "";
                Row($"{entry.item.displayName} {Soft($"(x{entry.quantity})")}",
                    $"{entry.item.description}{lot} · {Gold(amount > 0 ? c.BuyPrice(entry, inventory) : entry.price)}",
                    "Acheter", amount <= 0 ? "épuisé" : null, () => c.Buy(e, inventory), entry.item);
            }
        }

        private void Sell()
        {
            Note("Il rachète ta chasse. Plus sa réserve est vide, plus il paie. Il aime qu'on rapporte ce qu'on tue.");
            foreach (var item in new[] { c.meatItem, c.hideItem, c.fangItem, c.antlerItem })
            {
                if (item == null) continue;
                ItemData game = item;
                int have = inventory.Count(item);
                string problem = have <= 0 ? "tu n'en as pas" : c.StockOf(item) >= c.MaxOf(item) ? "il en a assez" : null;
                Row(item.displayName, $"Tu en as {have} · +{Gold(c.SellPrice(item, inventory))}", "Vendre 1", problem, () => c.Sell(game, inventory), item);
            }
        }

        private void Orders()
        {
            Note($"Dépose tes peaux ou ta viande (jusqu'à {c.maxPerOrder} à la fois) : c'est prêt quelques heures plus tard.");
            foreach (var kind in new[] { HuntOrderKind.Tan, HuntOrderKind.Smoke })
            {
                var k = kind;
                int amount = c.OrderAmount(kind, inventory);
                string problem = c.OrderProblem(kind, inventory);
                string verb = kind == HuntOrderKind.Tan ? "Tanner" : "Fumer";
                string price = problem == null ? $" · {Gold(c.OrderPrice(kind, amount, inventory))}" : "";
                Row($"{verb} : {Mathf.Max(amount, 1)} × {c.InputOf(kind).displayName.ToLower()} → {c.ResultOf(kind).displayName.ToLower()}",
                    $"{Mathf.RoundToInt(c.HoursOf(kind))} h{price}", verb, problem, () => c.Commission(k, inventory), c.ResultOf(kind));
            }
            var mine = c.OrdersOf(inventory);
            if (mine.Count == 0) return;
            Heading("Mes affaires au camp");
            foreach (var order in mine)
            {
                var o = order;
                if (order.Ready) Row(order.Title, Good("Prêt !"), "Récupérer", null, () => c.Collect(o, inventory));
                else Row(order.Title, $"Prêt vers {NPCAgent.HourText(order.readyAt % 24f)}", null, null, null);
            }
        }

        private void Bounties()
        {
            HuntBounty today = c.TodayBounty;
            if (today != null)
            {
                Heading("Prime du jour");
                Row(today.Label, Gold(today.reward), "Accepter", c.AcceptProblem(false, inventory), () => c.Accept(false, inventory));
            }
            if (c.BattueActive)
            {
                Heading("Battue !");
                Note($"{c.WolvesNearCamp()} loups rôdent autour du camp. Abats-en autour du camp aujourd'hui.");
                Row($"{c.battueBounty.Label} autour du camp", Gold(c.battueBounty.reward), "Accepter", c.AcceptProblem(true, inventory),
                    () => c.Accept(true, inventory));
            }
            var mine = c.BountiesOf(inventory);
            if (mine.Count == 0)
            {
                if (today == null && !c.BattueActive) Note("Pas de prime pour l'instant.");
                return;
            }
            Heading("Mes primes");
            foreach (var bounty in mine)
            {
                var b = bounty;
                if (bounty.Done) Row(bounty.Label, Good("Remplie !") + $" · {Gold(bounty.reward)}", "Réclamer", null, () => c.Claim(b, inventory));
                else Row(bounty.Label + (bounty.battue ? Soft(" (battue)") : ""), $"{bounty.progress} / {bounty.count}", null, null, null);
            }
        }

        private void Tracks()
        {
            foreach (var note in c.trackNotes) Bullet(note);
            bool trusted = c.brain == null || c.brain.TrustOf(inventory) >= c.liveTracksTrust;
            Space(6f);
            if (trusted) Text($"<b>Ce matin :</b> {c.LiveTracks()}");
            else Note("« Ce que j'ai vu ce matin ? Reviens quand je te connaîtrai mieux. »");
            Heading("Ce qu'il peut t'apprendre");
            Note($"Il faut sa confiance. {c.teachPrice} or la leçon.");
            foreach (var recipe in c.teachable)
            {
                if (recipe == null) continue;
                var r = recipe;
                Row(recipe.DisplayName, $"{RecipeData.StationName(recipe.requiredStation)} : {ApothecaryScreen.Ingredients(recipe)}", "Apprendre",
                    c.TeachProblem(recipe, inventory), () => c.Teach(r, inventory), recipe.result);
            }
        }
    }

    // ====================================================================== Le Livre du village (l'Ancien)

    public class ElderScreen : ServiceScreen
    {
        private readonly ElderLectern l;
        private string clanName = "", clanMotto = "";
        private int clanColor;

        public ElderScreen(ElderLectern lectern) => l = lectern;

        private ElderBrain Elder => l.elder;
        protected override string Title => l.bookName;
        protected override string Keeper => $"Tenu par {l.ElderName}";
        protected override string Greeting => l.ElderPresent ? "« Assieds-toi. Le Livre se souvient de tout. »" : null;
        protected override NPCAgent Npc => l.elder;
        protected override ItemData Currency => GameHUD.Instance != null ? GameHUD.Instance.currency : null;
        protected override bool InRange() => Near(l, 7f) || (l != null && Near(l.elder, 7f));
        protected override string ClosedReason() => null;
        protected override string[] TabNames() => new[] { "Chroniques", "Légendes", "Bestiaire", "Réputation", "Clans", "Duels" };

        protected override string Header()
        {
            ReputationRank rank = VillageReputation.RankOf(player.transform);
            ClanRecord clan = ClanRegistry.ClanOf(player.transform);
            string text = $"Jour {NPCAgent.Day}\nTon titre : <b>{VillageReputation.Title(rank)}</b>";
            if (clan != null) text += $"\nClan : <color={ClanRegistry.Hex(clan.banner)}><b>« {clan.name} »</b></color>";
            text += VillageFestival.Today ? "\n<color=#e8c27c><b>Jour de fête !</b></color>"
                  : VillageFestival.Tomorrow ? "\n<color=#e8c27c>Fête demain</color>"
                  : $"\nProchaine fête : jour {VillageFestival.NextFestivalDay()}";
            if (!l.ElderPresent) text += $"\n{Bad(l.ElderAbsentReason + ".")} Le Livre se lit quand même.";
            return text;
        }

        protected override void BuildTab(int tab)
        {
            switch (tab)
            {
                case 0: Chronicle(); break;
                case 1: Legends(); break;
                case 2: Bestiary_(); break;
                case 3: Reputation(); break;
                case 4: Clans(); break;
                default: Duels(); break;
            }
        }

        private void Chronicle()
        {
            ElderBrain elder = Elder;
            if (elder != null && elder.NewsDay == NPCAgent.Day && elder.TodayNews.Count > 0)
            {
                Heading("Les nouvelles du jour");
                Note("Recueillies pendant son tour du village.");
                foreach (var line in elder.TodayNews) Bullet(line);
            }
            var pages = VillageChronicle.Pages;
            if (pages.Count == 0)
            {
                Note("Le Livre est encore vierge. Les grands exploits, les sauvetages, les clans y seront écrits.");
                return;
            }
            Heading("Les pages du Livre");
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                ChronicleEntry e = pages[i];
                Text($"{Soft($"Jour {e.day}")}  <color={VillageChronicle.KindColor(e.kind)}><b>{VillageChronicle.KindName(e.kind)}</b></color> — {e.text}");
            }
        }

        private void Legends()
        {
            ElderBrain elder = Elder;
            Note("Les légendes de l'Ancien ne sont pas des contes : ce sont des indices. Il les raconte aussi le soir, au feu de camp.");
            foreach (var legend in ElderLines.Legends)
            {
                var lg = legend;
                bool heard = elder != null && elder.HasHeard(player.transform, legend);
                bool allowed = elder == null || elder.CanHear(player.transform, legend);
                if (heard)
                    Row($"« {legend.title} »", legend.summary, elder != null ? "Réécouter" : null,
                        elder != null ? elder.LegendProblem(player.transform, legend) : null, () => elder.TellLegend(player.transform, lg));
                else if (!allowed)
                    Row($"« {legend.title} »", $"{ElderLines.NotYetLegend()} (titre requis : « {VillageReputation.Title(legend.minRank)} »)", null, null, null);
                else if (elder != null)
                    Row($"« {legend.title} »", Soft("Pas encore entendue."), "Écouter", elder.LegendProblem(player.transform, legend),
                        () => elder.TellLegend(player.transform, lg));
            }
        }

        private void Bestiary_()
        {
            Note($"Chaque espèce s'écrit ici la première fois qu'elle est abattue. {Bestiary.KnownCount()} / {Bestiary.Entries.Length} fiches.");
            foreach (var entry in Bestiary.Entries)
            {
                string star = entry.unique ? "<color=#c58aff>★</color> " : "";
                if (!Bestiary.Known(entry.id))
                {
                    Row($"{star}???", $"{entry.zone}. Personne ne l'a encore abattu.", null, null, null);
                    continue;
                }
                Heading($"{entry.name}");
                Text($"{star}{Soft(entry.zone)}");
                Text(entry.description);
                Text($"<color=#e8c27c>Le conseil de l'Ancien :</color> {entry.advice}");
                Text(Soft($"Butin : {entry.loot}"));
            }
        }

        private void Reputation()
        {
            ReputationRank rank = VillageReputation.RankOf(player.transform);
            float value = VillageReputation.Of(player.transform);
            Heading(VillageReputation.Title(rank));
            Gauge("Réputation au village", (value + 1f) * 0.5f, value >= 0f ? new Color(0.45f, 0.75f, 0.38f) : new Color(0.8f, 0.32f, 0.26f),
                  $"{Mathf.RoundToInt(value * 100f)} %");
            Text(VillageReputation.Perks(rank));
            string next = VillageReputation.NextStep(player.transform);
            if (next != null) Note($"Prochain titre : {next}");
            float deeds = VillageReputation.Deeds(NPCAgent.PlayerIdOf(player.transform));
            if (deeds > 0f) Note($"Dont exploits écrits dans le Livre : +{Mathf.RoundToInt(deeds * 100f)} %");
            if (VillageFestival.Today) Text($"<color=#e8c27c>Jour de fête : -{Mathf.RoundToInt(VillageFestival.Discount * 100f)} % chez tous les villageois.</color>");

            Heading("Ce que pense chaque villageois");
            foreach (var npc in NPCAgent.All)
            {
                if (!(npc is VillagerBrain v)) continue;
                float trust = v.TrustOf(player.transform);
                Gauge($"{v.npcName} {Soft($"({v.role.ToLower()})")}", (trust + 1f) * 0.5f,
                      trust >= 0f ? new Color(0.42f, 0.66f, 0.8f) : new Color(0.8f, 0.32f, 0.26f), $"{Mathf.RoundToInt(trust * 100f)} %");
            }
        }

        private void Clans()
        {
            ElderBrain elder = Elder;
            ClanRecord clan = ClanRegistry.ClanOf(player.transform);
            if (clan != null)
            {
                Heading("Ton clan");
                Text($"<b><color={ClanRegistry.Hex(clan.banner)}>« {clan.name} »</color></b>", 24f);
                if (!string.IsNullOrEmpty(clan.motto)) Text($"« {clan.motto} »", 19f, ImagineTheme.OrPale, ImagineTheme.TitleItalicFont);
                Text($"Fondé le jour {clan.foundedDay} par {clan.founderName}. Membres : {string.Join(", ", clan.memberNames)}.");
                Note("Inviter d'autres joueurs : avec le multijoueur.");
                if (elder != null) Row("Quitter le clan", null, "Quitter", null, () => elder.LeaveClan(player.transform));
            }
            else
            {
                Heading("Fonder un clan");
                Note($"L'Ancien le bénit et l'inscrit au registre ; tous les villageois salueront ses membres. " +
                     $"Il faut être « {VillageReputation.Title(ClanRegistry.RequiredRank)} » et payer {ClanRegistry.FoundingFee} or.");
                Field("Nom du clan", clanName, ClanRegistry.MaxNameLength, v => clanName = v);
                Field("Devise", clanMotto, ClanRegistry.MaxMottoLength, v => clanMotto = v);
                Swatches("Bannière", ClanRegistry.BannerColorNames, ClanRegistry.BannerColors, clanColor, i => { clanColor = i; Rebuild(); });
                ItemData currency = Currency;
                string problem = elder != null ? elder.FoundClanProblem(player.transform, clanName, clanMotto, currency) : "l'Ancien n'est pas là";
                string n = clanName, m = clanMotto;
                int col = clanColor;
                Row("Fonder le clan", Gold(ClanRegistry.FoundingFee), "Fonder", problem, () =>
                {
                    if (elder != null && elder.FoundClan(player.transform, n, m, col, currency)) { clanName = ""; clanMotto = ""; }
                });
            }

            Heading("Le registre des clans");
            if (ClanRegistry.All.Count == 0) Note("Aucun clan pour l'instant.");
            foreach (var record in ClanRegistry.All)
                Text($"<color={ClanRegistry.Hex(record.banner)}>■</color> <b>{record.name}</b> — {record.memberIds.Count} membre{(record.memberIds.Count > 1 ? "s" : "")}, " +
                     $"fondé le jour {record.foundedDay} par {record.founderName}{(string.IsNullOrEmpty(record.motto) ? "" : $" — <i>« {record.motto} »</i>")}");
        }

        private void Duels()
        {
            ElderBrain elder = Elder;
            Heading("Le duel officiel");
            Text("Arbitré par l'Ancien : sous 30 % de vie, hors du cercle ou en abandonnant, on perd. " +
                 $"{Bad("Le perdant perd son équipement")} (arme et armure), une arme unique change de porteur. Personne ne meurt.");
            Note("Entre joueurs : avec le multijoueur.");

            Heading("Duel d'entraînement");
            Text($"Contre un villageois volontaire — mêmes règles, {Good("sans rien perdre")}. Va au cercle de la place.");
            DuelArena arena = DuelArena.Instance;
            if (arena == null) Note("Pas de cercle de duel.");
            else if (arena.Active)
                Text($"Duel en cours contre <b>{(arena.Opponent != null ? arena.Opponent.npcName : "?")}</b> — " +
                     (arena.Fighting ? "combats !" : "entre dans le cercle de la place."));
            else
                foreach (var v in arena.Volunteers())
                {
                    VillagerBrain opponent = v;
                    Row($"Défier {v.npcName}", Soft(v.role), "Défier", arena.ChallengeProblem(player.transform, v),
                        () => arena.Challenge(player.transform, opponent));
                }

            Heading("Concours de tir de la fête");
            Text($"Jours de fête, {NPCAgent.HourText(VillageFestival.ContestFrom)} - {NPCAgent.HourText(VillageFestival.ContestTo)} : " +
                 $"{VillageFestival.ContestShots} flèches dans la cible de la place, plus on tire de loin plus ça rapporte. " +
                 $"Bats le score de Rurik : {Gold(VillageFestival.ContestPrize)} et une page du Livre.");
            if (VillageFestival.Today) Text($"Score de Rurik aujourd'hui : <b>{VillageFestival.RurikScore(NPCAgent.Day)}</b>");
            Row("S'inscrire au concours de tir", null, "S'inscrire", elder != null ? elder.ContestProblem(player.transform) : "l'Ancien n'est pas là",
                () => { if (elder != null) elder.RegisterContest(player.transform); });
        }
    }
}
