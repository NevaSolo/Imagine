using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Répliques des PNJ : des modèles de phrases avec des variables (pseudo, objet, lieu, monstre...).
    /// On tire au hasard parmi plusieurs variantes pour que le PNJ ne se répète pas trop.
    ///
    /// Pour ajouter une réplique : ajoute simplement une ligne dans la liste correspondante.
    /// (Plus tard, une IA de dialogue pourra remplacer ces modèles pour les vraies conversations.)
    /// </summary>
    public static class NPCLines
    {
        public static string Pick(params string[] options) => options[Random.Range(0, options.Length)];

        // ------------------------------------------------------------------ Accueil

        public static string Greet(MerchantBrain m, string playerName, float trust, string playerRaceId)
        {
            bool evening = NPCAgent.Hour >= 18f;
            string hello = evening ? "Bonsoir" : "Bonjour";

            if (trust <= -0.2f)
                return Pick($"Hmm. {playerName}... Je t'ai à l'œil.",
                            "Toi. Pas d'histoires près de mon étal, compris ?",
                            "Encore toi... Paye d'abord, on discutera après.");
            if (trust >= 0.35f)
                return Pick($"Ah, {playerName} ! Mon client préféré !",
                            $"{hello} {playerName} ! Qu'est-ce qu'il te faut aujourd'hui ?",
                            $"Te revoilà, {playerName} ! Toujours un plaisir.");
            if (!string.IsNullOrEmpty(playerRaceId) && playerRaceId == m.raceId && Random.value < 0.4f)
                return Pick($"{hello} ! Ça fait plaisir de croiser quelqu'un de chez moi.",
                            "Tiens, un visage familier ! Bienvenue.");
            if (playerRaceId == "orc" && Random.value < 0.5f)
                return Pick("Un Orc... Bon. Tant que tu payes, tout va bien.",
                            "Doucement avec mes caisses, l'ami. Elles sont fragiles.");
            return Pick($"{hello}, voyageur !",
                        "Bienvenue au marché !",
                        "Approche, approche ! J'ai de tout... ou presque.",
                        $"{hello} ! Belle journée pour faire des affaires.");
        }

        public static string Farewell(string playerName, float trust) =>
            trust >= 0.35f
                ? Pick($"À bientôt, {playerName} !", "Reviens quand tu veux !", "Fais attention sur la route !")
                : Pick("Au revoir !", "Bonne route !", "Fais attention aux loups !");

        public static string ThanksTrade(bool playerBought) =>
            playerBought
                ? Pick("Merci ! Bon usage.", "Excellent choix !", "Tu ne le regretteras pas.", "Merci, à la prochaine !")
                : Pick("Marché conclu !", "Ça me sera utile, merci.", "Bonne affaire pour nous deux.");

        public static string CallOut(Merchant shop)
        {
            string item = null;
            if (shop != null)
            {
                var available = shop.stock.FindAll(e => e.item != null && e.quantity > 0);
                if (available.Count > 0) item = available[Random.Range(0, available.Count)].item.displayName;
            }
            return item != null
                ? Pick($"{item} ! Qui veut du {item.ToLower()} ?", $"Approchez ! {item}, tout frais, tout beau !", $"{item} à bon prix ! Profitez-en !")
                : Pick("Potions ! Outils ! Approchez !", "Le marché est ouvert !");
        }

        // ------------------------------------------------------------------ Commentaires

        public static string EquipmentComment(ItemData item) =>
            Pick($"Belle {item.displayName.ToLower()} ! Tu l'as fabriquée toi-même ?",
                 $"Hé, joli : {item.displayName.ToLower()}. Prends-en soin.",
                 $"Avec ça ({item.displayName.ToLower()}), les loups n'ont qu'à bien se tenir !");

        public static string ExploitComment(DefeatedMonsterRecord record)
        {
            string monster = string.IsNullOrEmpty(record.monsterTitle) ? "un monstre légendaire" : record.monsterTitle;
            return Pick($"C'est toi qui as vaincu {monster} ? Tout le village en parle !",
                        $"Le vainqueur de {monster} à mon étal ! Quel honneur !");
        }

        public static string DangerComment() =>
            Pick("Tu as vu ce monstre tout à l'heure ? J'ai eu une de ces peurs...",
                 "Ouf... Je n'aime pas quand les bêtes s'approchent du village.");

        public static string HitByPlayer() =>
            Pick("Hé ! Range ça tout de suite !", "Aïe ! Ça va pas, non ?", "Doucement ! Je vais appeler les gardes !");

        public static string StockOut(ItemData item) =>
            Pick($"Plus de {item.displayName.ToLower()}, désolé ! Je dois aller en chercher.",
                 $"Rupture de {item.displayName.ToLower()}... Repasse après mon prochain voyage.");

        // ------------------------------------------------------------------ Journée

        public static string Opening() => Pick("Le marché est ouvert !", "Allez, au travail !", "Nouvelle journée, nouvelles affaires !");
        public static string Pause() => Pick("Je vais manger un morceau, je reviens vite !", "Petite pause ! De retour bientôt.");
        public static string BackFromPause() => Pick("Me revoilà !", "C'est reparti !");
        public static string Closing() => Pick("Fermeture ! À demain !", "C'est fini pour aujourd'hui. Revenez demain !");
        public static string GoodNight() => Pick("Bonne nuit !", "Allez, au lit...", "Il est tard, je rentre.");
        public static string Night() => Pick("Il est tard ! Reviens demain matin.", "Le marché est fermé la nuit. Reviens demain !");
        public static string Recovered(string e) => Pick("Je me sens mieux. Le marché va rouvrir !", $"Remis{e} sur pied ! Merci de votre patience.");

        // ------------------------------------------------------------------ Voyage

        public static string TripPlanned(string destination) =>
            Pick($"Mon stock est presque vide... Demain à l'aube, je pars vers {destination}.",
                 $"Je n'ai presque plus rien à vendre. Demain matin, direction {destination} !");

        public static string TripDeparture(string destination) =>
            Pick($"Je pars vers {destination} chercher de la marchandise. À bientôt !",
                 $"En route pour {destination} ! Gardez la place au chaud.");

        public static string NewArrival(string e) => Pick("Nouvel arrivage ! Venez voir !", $"Je suis rentré{e} avec la charrette pleine ! Le marché rouvre !");

        public static string CallForHelp() =>
            Pick("À l'aide ! Au loup !", "Au secours ! Quelqu'un !", "Aidez-moi ! Il va me dévorer !");

        public static string Knocked() =>
            Pick("Aïe... Ma marchandise ! Je rentre au village...", "Ouille... J'ai tout fait tomber. Je rentre me soigner.");

        public static string RescueThanks(string playerName, int gold) =>
            Pick($"Merci, {playerName} ! Sans toi, j'y passais. Prends ces {gold} pièces d'or.",
                 $"{playerName}, tu m'as sauvé la vie ! Tiens, {gold} pièces d'or, c'est bien mérité.");

        public static string Hide() => Pick("Un monstre ! Tous aux abris !", "Attention ! Je ferme et je rentre !");

        // ------------------------------------------------------------------ Rumeurs

        public static string Rumor(MerchantBrain m)
        {
            var options = new List<string>();

            var defeats = WorldState.DefeatedMonsters;
            if (defeats.Count > 0)
            {
                var r = defeats[Random.Range(0, defeats.Count)];
                string monster = string.IsNullOrEmpty(r.monsterTitle) ? "un monstre légendaire" : r.monsterTitle;
                options.Add($"On raconte que {r.defeatedBy} a vaincu {monster}. Quel héros !");
            }
            if (m.PlannedDestinationName != null)
                options.Add($"Demain, je pars vers {m.PlannedDestinationName}. J'espère que la route sera calme...");
            if (DayNightCycle.NightFactor > 0.2f)
                options.Add("La nuit, les loups deviennent enragés. Ne traîne pas dehors.");

            options.Add("Au nord, il y a des ruines gardées par un golem. Personne n'en revient indemne.");
            options.Add("La carrière au nord-ouest regorge de fer... mais les loups y rôdent.");
            options.Add("Un voyageur m'a parlé d'un loup géant aux yeux violets qui ne sort que la nuit.");
            options.Add("On dit qu'un vieil autel, très loin au sud-ouest, attend une offrande.");
            options.Add("Les baies de l'orée de la forêt repoussent vite. Pratique quand on a faim.");
            return options[Random.Range(0, options.Count)];
        }
    }
}
