namespace Imagine
{
    /// <summary>
    /// Répliques du chasseur (les répliques communes à tous les villageois sont dans NPCLines).
    /// Rurik est un Orc solitaire : phrases courtes, bourru mais juste.
    /// Pour ajouter une réplique : ajoute simplement une variante dans la liste correspondante.
    /// (Les objets ont des genres différents : on évite les articles devant leur nom.)
    /// </summary>
    public static class HuntLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        private static string Name(ItemData item) => item != null ? item.displayName : "ça";
        private static string Lower(ItemData item) => Name(item).ToLower();

        // ------------------------------------------------------------------ Accueil

        public static string Welcome(string hello) =>
            Pick($"{hello}. Parle doucement, tu fais fuir le gibier.", "Hm. Un visiteur.", $"{hello}. Assieds-toi près du feu, si tu veux.");

        public static string Refuse() =>
            Pick("Toi, tu dégages de mon camp.", "Je ne commerce pas avec toi. Va-t'en.", "Non. Tu sais pourquoi.");

        public static string Busy() => Pick("Pas maintenant.", "Plus tard. Je travaille.");

        // ------------------------------------------------------------------ L'étal

        public static string OutOfStock(ItemData item) =>
            Pick($"Plus de {Lower(item)}. Reviens demain.", "Rien de ça pour l'instant. La forêt décide.");

        public static string Enough(ItemData item) =>
            Pick($"J'ai assez de {Lower(item)}. Garde-le.", "Mes réserves sont pleines. Vends ça au village.");

        public static string Sold(ItemData item) =>
            Pick("Bon choix.", $"{Name(item)}. Ça ne te trahira pas.", "Prends-en soin.");

        public static string SoldBow() =>
            Pick("Un arc. Vise le flanc, pas la tête. Et respire avant de lâcher.",
                 "Tire sous le vent. Le gibier sent l'odeur avant de voir l'arc.");

        public static string Bought(ItemData item) =>
            Pick("Ça, c'est utile. Merci.", $"{Name(item)}, bien. Rien ne se perd, ici.", "Tu rapportes ce que tu tues. Bien.");

        public static string BoughtTrophy(ItemData item) =>
            Pick($"{Name(item)}... Belle pièce. Tu as tiré proprement.", "Un trophée. Celui-là, tu l'as mérité.");

        public static string BuyingMeat(bool meat, bool hides)
        {
            if (meat && hides) return Pick("Toi ! Tu as de la viande, des peaux ? J'achète.", "J'achète viande et peaux. Bon prix, aujourd'hui.");
            if (meat) return Pick("Je manque de viande. Tu en as ? J'achète.", "De la viande crue ? Je paie bien.");
            return Pick("Des peaux ? J'en manque. Je paie.", "J'achète le cuir. Les cadres sont vides.");
        }

        // ------------------------------------------------------------------ Tanner / fumer

        public static string OrderTaken(HuntOrder order) =>
            order.kind == HuntOrderKind.Tan
                ? Pick("Je tends ça sur un cadre. Repasse dans quelques heures.", "Une peau, ça se travaille. Reviens plus tard.")
                : Pick("Ça va au fumoir. Repasse dans quelques heures.", "Je fume ça. Pas trop de bois, pas trop vite.");

        public static string OrderReady(HuntOrder order) =>
            order.kind == HuntOrderKind.Tan ? Pick("Hé ! Ton cuir est prêt.", "Ta peau est tannée. Viens.")
                                            : Pick("Hé ! Ta viande est fumée.", "Ta viande séchée t'attend.");

        public static string OrderCollected(HuntOrder order) =>
            Pick("Voilà. Du bon travail.", order.kind == HuntOrderKind.Tan ? "Souple et solide. Fais-en quelque chose." : "Ça tiendra des jours sur la route.");

        public static string OrderWaiting() => Pick("Ce que tu m'as laissé est prêt.", "Tes affaires t'attendent sur le cadre.");

        // ------------------------------------------------------------------ Primes

        public static string BountyAccepted(HuntBounty bounty) =>
            bounty.battue
                ? Pick("Bien. On nettoie la forêt ensemble. Reste derrière les arbres.", "Une lame de plus. Les loups vont comprendre.")
                : Pick($"{bounty.Label}. Rapporte-moi la preuve... ou je le saurai.", "Bonne chasse. Ne meurs pas pour quelques pièces.");

        public static string BountyClaimed(HuntBounty bounty) =>
            Pick("Ta part. Tu l'as gagnée.", "Du travail propre. Voilà ton or.", "Hm. Tu chasses bien. Reviens demain.");

        public static string BountyDone() => Pick("Ta prime est remplie. Viens chercher ton or.", "La forêt me dit que tu as tenu parole. Viens.");

        // ------------------------------------------------------------------ Pistes

        public static string LiveTracks(int deer, int hares, int wolves)
        {
            string game = deer + hares == 0
                ? "Ce matin, rien. Pas une trace. Le gibier se cache."
                : $"Ce matin : {Count(deer, "cerf", "cerfs")}, {Count(hares, "lièvre", "lièvres")}, entre la route et les rochers de l'est.";
            string danger = wolves >= 2 ? $" Et {wolves} loups rôdent autour du camp. Prudence."
                          : wolves == 1 ? " Un loup traîne près du camp." : "";
            return game + danger;
        }

        private static string Count(int n, string one, string many) => n == 0 ? $"aucun {one}" : n == 1 ? $"un {one}" : $"{n} {many}";

        public static string RecipeTaught(RecipeData recipe) =>
            Pick("Petit feu, beaucoup de fumée, et de la patience. C'est tout le secret.",
                 "Coupe fin. Sale un peu. Laisse la fumée faire le reste.");

        // ------------------------------------------------------------------ Journée

        public static string LeavingToHunt() => Pick("Le jour se lève. Je vais chasser.", "Je pars. Le gibier boit à l'aube.");
        public static string Tracking() => Pick("Des traces fraîches...", "Il est passé par là. Pas loin.");
        public static string Missed() => Pick("Raté. Il a senti le vent.", "Grr. La branche a bougé.");
        public static string Hit(string kind) => Pick($"Touché. Un {kind.ToLower()}, pour ce soir.", "Un tir propre. Il n'a pas souffert.");
        public static string NoGame() => Pick("Rien. La forêt est vide ce matin.", "Pas une trace. Les loups ont tout fait fuir.");
        public static string BackFromHunt() => Pick("Je suis rentré. Il y a de la viande.", "La chasse a été bonne.");
        public static string Traps() => Pick("Voyons les collets...", "Je relève mes pièges.");
        public static string Smoking() => Pick("Un peu plus de fumée...", "Le fumoir tire bien, aujourd'hui.");
        public static string Tanning() => Pick("Gratter, tendre, attendre.", "Une bonne peau, celle-là.");
        public static string Arrows() => Pick("Des plumes droites, une hampe droite. Sinon, elle tourne.", "Une flèche tordue rate toujours.");

        public static string InnDelivery(string keeper) =>
            keeper != null ? Pick($"{keeper}. De la viande pour ta marmite.", $"Tiens, {keeper}. Fraîche de ce matin.") : "De la viande pour l'auberge.";

        public static string InnThanks(string hunter) =>
            Pick($"Merci, {hunter} ! Ça m'évite la route de la forêt.", $"{hunter} ! Tu me sauves la soirée.");

        public static string ArmoryDelivery(string keeper) =>
            keeper != null ? Pick($"{keeper}. Du cuir tanné. Fais-en une armure solide.", $"Pour toi, {keeper}. Mon meilleur cuir.") : "Du cuir pour l'armurerie.";

        public static string ArmoryThanks(string hunter) =>
            Pick($"Hm. Bon cuir, {hunter}.", $"Merci, {hunter}. Celui-là fera une belle armure.");

        public static string EveningFire() =>
            Pick("Le feu, le silence. C'est tout ce qu'il faut.", "La nuit, la forêt parle. Il faut savoir écouter.",
                 "Mon peuple chassait le mammouth. Moi, le cerf. Les temps changent.");

        public static string EveningInn() => Pick("Une bière, Gaspard. Une seule.", "Trop de bruit ici... Mais la bière est bonne.");

        public static string TripPlanned(string destination) =>
            Pick($"Plus de gibier ici. Demain, je pars vers {destination}.", $"Demain à l'aube, {destination}. Il me faut de la viande.");

        public static string BackFromTrip() => Pick("Je suis rentré. La forêt profonde a été généreuse.", "Rentré. Avec de quoi tenir.");

        // ------------------------------------------------------------------ Battue, monstres

        public static string BattueStart() =>
            Pick("Trop de loups autour du camp. Battue aujourd'hui !", "Les loups s'approchent trop. On les chasse. Qui vient ?");

        public static string BattueCall() =>
            Pick("Toi ! Tu sais te battre ? Battue contre les loups, je paie.", "Les loups encerclent le camp. Aide-moi, il y a une prime.");

        public static string BattueOver() => Pick("Ça suffira. Ils vont se tenir à distance.", "Bien. La forêt respire.");

        public static string UniqueSpotted(string title) =>
            Pick($"J'ai vu {title}. Je ne l'affronte pas seul. Personne ne devrait.",
                 $"{title} rôde dans la forêt. Ses traces sont grandes comme ma tête. N'y va pas seul.");

        public static string WontFightUnique(string title) =>
            Pick($"{title} ! Recule ! Ça, ce n'est pas du gibier.", "Pas celui-là. Personne ne l'affronte seul.");

        public static string RespectUnique(string title) =>
            Pick($"Tu as abattu {title}... Ça, c'est de la chasse. Respect.", "Ça, c'est de la chasse. Respect.");

        // ------------------------------------------------------------------ Réactions au joueur

        public static string YouCarry(ItemData item) =>
            Pick($"Tu portes {Lower(item)}. Tu as chassé ? Je rachète.", $"{Name(item)}... Je le sens d'ici. Je t'en donne un bon prix.");

        public static string YourBow() => Pick("Un arc. Bien. Tu tiens ta main gauche trop haut.", "Tu chasses à l'arc, maintenant ? Bien.");

        public static string Wasted(string kind) =>
            Pick($"Tu as laissé pourrir un {kind.ToLower()} dans la forêt. On ne tue pas pour rien.",
                 "Une carcasse abandonnée. C'est toi ? Ça attire les loups et ça insulte la bête.");

        public static string CampFight() =>
            Pick("Pas de bagarre dans mon camp !", "On ne se bat pas chez moi. Dehors !", "Encore une fois, et je te chasse comme un loup.");

        public static string HitByPlayer() => Pick("Tu frappes un Orc ? Mauvaise idée.", "Recommence et tu le regretteras.");
    }
}
