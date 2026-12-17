using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Les phrases de l'aubergiste (Gaspard) : service, chambres, bagarres, nouvelles du village et indices.
    /// Les indices (Tip) sont VRAIS : ils guident le joueur vers les zones et les monstres du jeu.
    /// </summary>
    public static class InnLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        // ------------------------------------------------------------------ Journée

        public static string Opening(InnDish dish) => dish != null
            ? Pick($"L'auberge est ouverte ! Aujourd'hui : {dish.displayName.ToLower()} !", $"Entrez, entrez ! {dish.displayName}, tout chaud !")
            : Pick("L'auberge est ouverte ! Entrez vous réchauffer !", "Le Chaudron Fumant ouvre ses portes !");

        public static string DishReady(InnDish dish) =>
            Pick($"Le plat du jour est prêt : {dish.displayName.ToLower()} !", $"Ça sent bon ! {dish.displayName}, qui en veut ?");

        public static string Pause() => Pick("Je reviens tout de suite, servez-vous en patience !", "Une petite minute, j'arrive !");
        public static string Closing() => Pick("On ferme ! Bonne nuit à tous !", "Allez, dehors les fêtards ! À demain !", "Dernière tournée... c'était la dernière !");

        // ------------------------------------------------------------------ Service

        public static string Served(string what) =>
            Pick($"Et voilà, {what} ! Bon appétit !", $"Tenez, {what}. Attention, c'est chaud !", "Régalez-vous !");

        public static string ServeVillager(string name) =>
            Pick($"Voilà pour toi, {name} !", $"Et un pour {name} !", $"Tiens, {name}. Celle-là, c'est la maison qui offre... non, je plaisante !");

        public static string CustomerThanks(string keeper) =>
            Pick($"Merci, {keeper} !", "Ah, ça fait du bien !", $"Toujours aussi bon, {keeper} !");

        public static string RoomRented() =>
            Pick("Votre chambre vous attend : la porte du fond. Draps propres, promis !",
                 "La chambre est à vous. Si un malheur arrive, c'est ici que vous vous réveillerez.");

        public static string GoodMorning() => Pick("Bien dormi ? Un bon repas pour commencer la journée ?", "Debout, voyageur ! Le soleil est levé.");
        public static string AfterNap() => Pick("Une bonne sieste, rien de tel !", "Reposé ? Tant mieux.");

        public static string ThanksFood(ItemData item) =>
            Pick("Parfait pour la marmite !", "Merci ! Mon garde-manger vous dit merci aussi.", "Ça, c'est de la belle marchandise !");

        public static string BuyingFood() =>
            Pick("J'achète de la viande et des baies ! Mon garde-manger est presque vide !",
                 "Chasseurs, cueilleurs ! Je rachète votre viande crue !");

        // ------------------------------------------------------------------ Le joueur

        public static string Welcome(string hello, Inn inn)
        {
            InnDish dish = inn != null ? inn.TodaysDish : null;
            var options = new List<string>
            {
                $"{hello}, voyageur ! Entrez donc vous réchauffer !",
                $"{hello} ! Une table, un lit, des nouvelles : tout est ici !",
            };
            if (dish != null && inn.DishPortions > 0) options.Add($"{hello} ! Il reste du {dish.displayName.ToLower()}, profitez-en !");
            return options[Random.Range(0, options.Count)];
        }

        public static string YouLookHungry() =>
            Pick("Vous avez une mine affamée ! Venez manger quelque chose.", "Votre ventre gargouille d'ici ! Un repas chaud ?");

        public static string YouLookHurt() =>
            Pick("Par tous les saints, vous êtes blessé ! Une nuit dans un bon lit vous remettra d'aplomb.",
                 "Vous saignez ! Asseyez-vous, je vous apporte de quoi reprendre des forces.");

        public static string Regular(string playerName) =>
            Pick($"Ah, {playerName} ! Votre place habituelle vous attend !",
                 $"{playerName} ! Comme d'habitude ?", $"Tiens, revoilà {playerName} ! Votre place vous attend.");

        public static string Refuse() =>
            Pick("Toi, tu as cogné dans mon auberge. Pas de service !", "Je ne sers pas les bagarreurs. Reviens quand tu seras calmé.");

        public static string Brawl() =>
            Pick("Hé ! Pas de bagarre dans mon auberge !", "On ne frappe pas mes clients ! Dehors !", "Arrête ça tout de suite ou je ne te sers plus !");

        // ------------------------------------------------------------------ Danger et voyages

        public static string TakeCover() => Pick("Vite, tous à l'auberge !", "Un monstre ! Entrez, je barricade la porte !");

        public static string TripPlanned(string destination) =>
            Pick($"Le garde-manger est vide... Demain, je pars à {destination} chercher de la viande.",
                 $"Plus rien à cuisiner ! Je file à {destination} demain matin.");

        public static string BackFromTrip() =>
            Pick("Me revoilà avec de quoi remplir la marmite !", "J'ai rapporté de la viande fraîche ! L'auberge rouvre !");

        // ------------------------------------------------------------------ Nouvelles du village

        /// <summary>Ce qui se passe au village en ce moment (voyages, blessés, exploits). Toujours vrai.</summary>
        public static string VillageNews(InnkeeperBrain keeper)
        {
            var options = new List<string>();
            foreach (var npc in NPCAgent.All)
            {
                if (!(npc is VillagerBrain v) || v == keeper) continue;
                if (v.Traveling)
                    options.Add($"{v.npcName} est parti{v.E} vers {v.TripDestinationName}. On attend son retour.");
                else if (v.Injured)
                    options.Add($"{v.npcName} est blessé{v.E}, le pauvre. Un monstre l'a mis{v.E} à terre.");
                else if (v.PlannedDestinationName != null)
                    options.Add($"{v.npcName} part demain vers {v.PlannedDestinationName}.");
            }

            var defeats = WorldState.DefeatedMonsters;
            if (defeats.Count > 0)
            {
                var r = defeats[defeats.Count - 1];
                string monster = string.IsNullOrEmpty(r.monsterTitle) ? "un monstre légendaire" : r.monsterTitle;
                options.Add($"La dernière grande nouvelle : {r.defeatedBy} a vaincu {monster} ! Tout le village en parle.");
            }

            if (keeper != null && keeper.inn != null && keeper.inn.LowFood)
                options.Add("Entre nous, mon garde-manger est presque vide. Si vous chassez, je rachète la viande !");

            if (options.Count == 0)
                options.Add(Pick("Rien de neuf au village : tout le monde travaille, personne n'est blessé. Une bonne journée !",
                                 "C'est calme en ce moment. Trop calme, peut-être..."));
            return options[Random.Range(0, options.Count)];
        }

        // ------------------------------------------------------------------ Indices (vrais)

        private static readonly string[] Tips =
        {
            "La carrière au nord-ouest regorge de fer. Prends de quoi te défendre : les loups y rôdent.",
            "Dans les ruines du nord, il y a des cristaux... mais un golem les garde. Et il te faudra une pioche en fer pour les extraire.",
            "Un loup géant aux yeux violets chasse la nuit dans la forêt de l'est. Ne t'y aventure pas sans une bonne armure.",
            "Très loin au sud-ouest, un vieil autel attend une offrande. Personne ne sait ce qu'il garde.",
            "La nuit, les loups deviennent plus forts et plus nombreux. Rentre avant la tombée du jour.",
            "Ton équipement s'use. Tora, la forgeronne, le répare pour quelques pièces.",
            "Les baies de l'orée de la forêt repoussent vite. Pratique quand on n'a plus rien à manger.",
            "Mon plat du jour donne un bonus pour la journée. Le ragoût soigne, la soupe cale, le pain au miel donne du souffle !",
            "Loue une chambre : si tu tombes au combat, c'est ici que tu te réveilleras, pas au milieu de nulle part.",
            "Les loups des rochers, dans la carrière, ont une morsure empoisonnée. Ysolde, l'herboriste, vend des antidotes.",
            "Les nuits de pleine lune, Ysolde part seule vers les ruines cueillir la fleur de lune. Un jour, il lui arrivera malheur...",
        };

        /// <summary>L'indice numéro « index » (on recommence au début après le dernier).</summary>
        public static string Tip(int index) => Tips[Mathf.Abs(index) % Tips.Length];
    }
}
