namespace Imagine
{
    /// <summary>
    /// Répliques du forgeron (les répliques communes à tous les villageois sont dans NPCLines).
    /// Pour ajouter une réplique : ajoute simplement une variante dans la liste correspondante.
    /// </summary>
    public static class SmithLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        private static string Lower(ItemData item) => item != null ? item.displayName.ToLower() : "pièce";

        // ------------------------------------------------------------------ Journée

        public static string LightingForge() =>
            Pick("J'allume la forge. Il faut qu'elle chauffe, revenez dans un moment.",
                 "Allez, on réveille les braises !");

        public static string ForgeReady() =>
            Pick("La forge est chaude ! On peut travailler.", "Le feu est prêt. Qui a quelque chose à réparer ?");

        public static string Pause() => Pick("Je fais une pause, le feu m'attend.", "Je reviens vite à l'enclume !");

        public static string Closing() => Pick("Je couvre les braises. À demain !", "C'est tout pour aujourd'hui. La forge rouvre demain matin.");

        public static string NoFuel() =>
            Pick("Plus de bois pour la forge ! Je rachète du bois, bon prix !",
                 "Mon feu s'éteint... Quelqu'un aurait du bois à me vendre ?");

        public static string BuyingMaterials(bool fuel, bool metal)
        {
            if (fuel && metal) return Pick("Je rachète du bois et du minerai de fer ! Bon prix !", "Bois et minerai recherchés à la forge !");
            if (fuel) return Pick("Je rachète du bois pour la forge !", "Du bois ! Il me faut du bois !");
            return Pick("Je rachète du minerai de fer, bon prix !", "Qui a du minerai de fer ? La forge en manque !");
        }

        // ------------------------------------------------------------------ Commandes

        public static string OrderTaken(SmithOrder order, string estimate)
        {
            string e = estimate.ToLower();
            switch (order.kind)
            {
                case SmithOrderKind.Repair:
                    return Pick($"Fais voir... Ah oui, elle a souffert. Je m'en occupe : {e}.",
                                $"Je te remets ça à neuf. {estimate}.");
                case SmithOrderKind.Forge:
                    return Pick($"Une {Lower(order.item)} ? Bon choix. {estimate}.",
                                $"Je te forge ça avec soin. {estimate}.");
                default:
                    return Pick($"Je fonds ça pour toi. {estimate}.", "Du bon minerai. Je le mets au creuset.");
            }
        }

        // (Les armes et outils du jeu sont des noms féminins : hache, épée, pioche, massue, armure.)
        public static string OrderReady(SmithOrder order) =>
            order.kind == SmithOrderKind.Smelt
                ? Pick($"{order.ownerName}, tes lingots sont prêts !", $"Hé, {order.ownerName} ! Ton fer est fondu.")
                : Pick($"{order.ownerName}, ta {Lower(order.item)} est prête !",
                 $"Hé, {order.ownerName} ! Ta commande t'attend à la forge.",
                 $"{order.Title} : terminé ! Viens la chercher, {order.ownerName}.");

        public static string OrderWaiting() =>
            Pick("Ta commande est prête, elle t'attend sur le présentoir !", "Ah, te voilà ! J'ai fini ton travail.");

        public static string OrderCollected(SmithOrder order) =>
            order.kind == SmithOrderKind.Repair
                ? Pick("Comme neuve. Prends-en soin, cette fois !", "Voilà. Elle tiendra encore longtemps.")
                : Pick("Du beau travail, si je puis dire.", "Fais-en bon usage.", "Elle est solide, tu verras.");

        public static string ThanksMaterial(ItemData item) =>
            Pick($"Merci ! Ce {Lower(item)} me sera utile.", "Parfait, la forge en avait besoin.");

        // ------------------------------------------------------------------ Remarques

        public static string WornGear(ItemData item) =>
            Pick($"Ta {Lower(item)} est en piteux état. Passe me voir avant qu'elle casse !",
                 $"Hum... Ta {Lower(item)} ne tiendra plus très longtemps. Je peux la réparer.",
                 $"On dirait que ta {Lower(item)} a vécu. Laisse-la-moi une heure.");

        public static string ExploitComment(DefeatedMonsterRecord record)
        {
            string monster = string.IsNullOrEmpty(record.monsterTitle) ? "ce monstre" : record.monsterTitle;
            return Pick($"C'est toi qui as abattu {monster} ? Rapporte-moi un morceau de sa carcasse, j'en ferai quelque chose !",
                        $"Le vainqueur de {monster} ! Ton arme a dû en voir de belles. Montre-la-moi.");
        }

        // ------------------------------------------------------------------ Armurerie

        public static string Delivery(string shopkeeper) =>
            string.IsNullOrEmpty(shopkeeper)
                ? Pick("Livraison de la forge !", "Voilà la marchandise.")
                : Pick($"Livraison pour toi, {shopkeeper} ! Tout frais sorti de la forge.", $"{shopkeeper}, je t'ai fait de nouvelles pièces.");

        public static string DeliveryThanks(string smithName) =>
            Pick($"Pas trop tôt, {smithName} !", $"Merci, {smithName}. Ça va se vendre vite.", "Hmm. Du bon travail. Pose ça là.");

        // ------------------------------------------------------------------ Voyages

        public static string TripPlanned(string destination, Smithy smithy)
        {
            string what = smithy != null && smithy.LowFuel ? "de bois" : "de fer";
            return Pick($"Je manque {what}... Demain à l'aube, je pars vers {destination}.",
                        $"Si personne ne me vend de quoi travailler, demain je vais moi-même à {destination}.");
        }

        public static string BackFromTrip() =>
            Pick("Me revoilà, les bras chargés ! La forge va rallumer.", "De quoi travailler pour un bon moment !");
    }
}
