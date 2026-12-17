namespace Imagine
{
    /// <summary>
    /// Répliques de l'herboriste (les répliques communes à tous les villageois sont dans NPCLines).
    /// Pour ajouter une réplique : ajoute simplement une variante dans la liste correspondante.
    /// (Les remèdes ont des genres différents : on évite les articles devant leur nom.)
    /// </summary>
    public static class HerbLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        private static string Name(ItemData item) => item != null ? item.displayName : "ce remède";

        // ------------------------------------------------------------------ Journée

        public static string LeavingToGather() =>
            Pick("Je pars cueillir à l'orée de la forêt. La rosée rend les feuilles plus fortes.",
                 "Les feuilles d'argent m'attendent. Je reviens avant que le soleil soit haut.");

        public static string Opening() => Pick("L'herboristerie est ouverte. Que la forêt vous garde.", "Remèdes, soins, conseils : entrez.");
        public static string Pause() => Pick("Je reviens vite.", "Un instant, les plantes n'attendent pas.");
        public static string Closing() => Pick("Je ferme. Que la nuit vous soit douce.", "C'est tout pour aujourd'hui. Reposez-vous.");

        public static string MoonflowerNight() =>
            Pick("La lune est pleine... Les fleurs de lune s'ouvrent cette nuit. J'y vais.",
                 "Pleine lune. Je pars vers les ruines, ne m'attendez pas.");

        // ------------------------------------------------------------------ Officine

        public static string RemedySold(ItemData item) =>
            Pick($"{Name(item)} : à prendre quand il le faudra, pas avant.", "Prends-en soin, c'est précieux.", "Que cela te garde en vie.");

        public static string OutOfStock(ItemData item) =>
            Pick($"Plus de {Name(item).ToLower()} sur mes étagères. Mon chaudron s'en occupe.", "Il ne m'en reste plus. Repasse plus tard.");

        public static string Healed(bool poisoned, bool free)
        {
            if (poisoned) return Pick("Voilà, le venin est parti. Évite les loups des rochers, la prochaine fois.",
                                      "Bois ça... Le poison recule. Tu as eu de la chance.");
            if (free) return Pick("Tu tenais à peine debout. Garde ton or, et garde ta vie.", "Pas d'or pour ça. On ne fait pas payer un mourant.");
            return Pick("Tes plaies sont refermées. Ménage-toi.", "Voilà. La forêt a de quoi soigner presque tout.");
        }

        public static string OrderTaken(HerbOrder order, string estimate) =>
            Pick($"Je prépare ça avec tes plantes. {estimate}.", $"Bonne cueillette. {Name(order.Item)} : {estimate.ToLower()}.");

        public static string OrderReady(HerbOrder order) =>
            Pick($"{order.ownerName}, ta préparation est prête !", $"{order.ownerName} ! {Name(order.Item)} : c'est prêt.");

        public static string OrderWaiting() => Pick("Ta préparation t'attend sur mon étagère.", "Ah, te voilà. Ce que tu m'as commandé est prêt.");
        public static string OrderCollected(HerbOrder order) => Pick("Utilise-le avec sagesse.", "Voilà. La forêt te le prête.");

        public static string ThanksHerb(ItemData item) =>
            Pick("Bien cueillie : tu as laissé la racine en terre. C'est bien.", "Merci. Mes étagères te remercient aussi.");

        public static string ThanksMoonflower() =>
            Pick("Une fleur de lune ?! Tu as osé approcher des ruines... Merci. Merci vraiment.",
                 "Elle brille encore... Je saurai quoi en faire.");

        public static string RecipeTaught(RecipeData recipe) =>
            Pick("Écoute bien : les proportions comptent plus que la force.", "Je te confie ce secret. Ne le gâche pas.");

        public static string BuyingHerbs(bool leaves, bool roots)
        {
            if (leaves && roots) return Pick("Je rachète feuilles d'argent et racines amères !", "Mes réserves se vident : j'achète vos plantes !");
            if (roots) return Pick("Quelqu'un aurait des racines amères ? La carrière en est pleine.", "Je rachète les racines amères, bon prix !");
            return Pick("Je rachète les feuilles d'argent de l'orée de la forêt !", "Des feuilles d'argent ? Je les prends !");
        }

        // ------------------------------------------------------------------ Le joueur

        public static string Welcome(string hello) =>
            Pick($"{hello}. Que la forêt te garde.", $"{hello} ! Tu cherches un remède ?", "Approche. Ça sent bon, n'est-ce pas ?");

        public static string YouArePoisoned() =>
            Pick("Viens ici, laisse-moi regarder ça... Tes veines noircissent. C'est du poison !",
                 "Tu es pâle et tu trembles. Une morsure de loup des rochers ? Viens vite.");

        public static string YouAreHurt() =>
            Pick("Viens ici, laisse-moi regarder ça.", "Tu saignes. Assieds-toi, je m'en occupe.");

        public static string YouHaveMoonflower() =>
            Pick("Tu as trouvé de la fleur de lune ?! Je la sens d'ici.", "Ce parfum... de la fleur de lune ! Tu me la vendrais ?");

        public static string YouHaveRoots() => Pick("Tu reviens de la carrière, je le sens aux racines amères.", "Des racines amères ? Tu tombes bien.");

        public static string Refuse() => Pick("Je ne soigne pas ceux qui saccagent mon jardin.", "Va-t'en. Reviens quand tu sauras respecter la forêt.");

        public static string GardenPicked() =>
            Pick("Hé ! C'est mon jardin, pas la forêt !", "Ne touche pas à mes plantes !", "Ces plantes, je les soigne depuis des semaines. Repose ça !");

        // ------------------------------------------------------------------ Villageois

        public static string GoingToHeal(string name) =>
            Pick($"{name} a besoin de moi ? J'arrive !", $"Je vais voir {name}. Les blessures n'attendent pas.");

        public static string CareGiven(string name) =>
            Pick($"Repose-toi, {name}. Ce cataplasme fera le reste.", $"Ça va aller, {name}. Dans quelques heures, tu seras debout.");

        public static string Delivery(string keeper) =>
            string.IsNullOrEmpty(keeper)
                ? Pick("Des potions de soin pour l'étal.", "Voilà mes potions.")
                : Pick($"{keeper}, voici tes potions de soin.", $"Pour toi, {keeper}. Fraîchement mises en fiole.");

        public static string DeliveryThanks(string herbalist) =>
            Pick($"Merci, {herbalist} ! Elles partent toujours vite.", $"Parfait, {herbalist}. Les voyageurs vont être contents.");

        // ------------------------------------------------------------------ Voyages

        public static string TripPlanned(string destination) =>
            Pick($"Plus de racines amères... Demain, je pars vers {destination}.",
                 $"Si personne ne m'en vend, demain je vais moi-même à {destination} chercher des racines.");

        public static string BackFromTrip() => Pick("Me revoilà, les paniers pleins de racines.", "La carrière n'a pas eu ma peau. Au travail !");
    }
}
