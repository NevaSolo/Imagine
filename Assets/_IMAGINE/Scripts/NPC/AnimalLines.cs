namespace Imagine
{
    /// <summary>Les phrases autour des animaux du village : leurs maîtres, et ce qu'on lit quand on les caresse. Voir FarmAnimal.</summary>
    public static class AnimalLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        // ================================================================== Ce qu'on voit en les caressant

        /// <summary>bond : l'attachement du chien à ce joueur (-1 = pas un chien).</summary>
        public static string Petted(FarmAnimal a, float bond)
        {
            switch (a.kind)
            {
                case FarmAnimal.Kind.Dog:
                    string level = bond >= 0.6f ? "il vous adore" : bond >= 0.3f ? "il vous aime bien" : "il apprend à vous connaître";
                    return $"{a.displayName} remue la queue ({level} : {UnityEngine.Mathf.RoundToInt(bond * 100f)} %). Donnez-lui de la viande pour qu'il s'attache plus vite.";
                case FarmAnimal.Kind.Cat: return Pick($"{a.displayName} ronronne et se frotte à vos jambes.", $"{a.displayName} ferme les yeux... puis vous mordille la main.");
                case FarmAnimal.Kind.Cow: return Pick($"{a.displayName} meugle doucement.", $"{a.displayName} vous renifle, puis retourne à son herbe.");
                case FarmAnimal.Kind.Donkey: return Pick($"{a.displayName} agite les oreilles, contente.", $"{a.displayName} pousse votre épaule du museau : elle veut une carotte.");
            }
            return $"{a.displayName} se laisse faire.";
        }

        // ================================================================== Les maîtres

        public static string OwnerSeesPet(FarmAnimal a)
        {
            switch (a.kind)
            {
                case FarmAnimal.Kind.Dog: return Pick($"Il t'aime bien, {a.displayName}. C'est bon signe.", "Attention, il va te suivre partout après ça !");
                case FarmAnimal.Kind.Cat: return Pick($"Sans {a.displayName}, les souris mangeraient tout mon garde-manger.", $"{a.displayName} ne se laisse pas caresser par n'importe qui, tu sais.");
                case FarmAnimal.Kind.Cow: return Pick($"Douce, hein ? {a.displayName} donne le meilleur lait de la vallée.", "Ne lui fais pas peur, elle ne donnerait plus de lait.");
                case FarmAnimal.Kind.Donkey: return Pick($"{a.displayName} a tiré ma charrette sur toutes les routes de la vallée.", $"Ne te laisse pas avoir : {a.displayName} est têtue comme... un âne.");
            }
            return "Elle t'aime bien.";
        }

        public static string TakeCareOfDog(string dog) =>
            Pick($"Prends soin de {dog}, hein ! Ramène-le avant la nuit.", $"{dog} part en aventure ? Fais attention à lui.");

        public static string AnimalHit(string playerName, FarmAnimal a) =>
            Pick($"Hé ! Laisse {Their(a)} tranquille, {playerName} !", "Touche pas à mes bêtes !", $"On ne frappe pas {Their(a)} !");

        public static string AnimalAttacked(FarmAnimal a) =>
            a.kind == FarmAnimal.Kind.Chicken || a.kind == FarmAnimal.Kind.Rooster
                ? Pick("Au loup ! Mes poules !", "Un loup au poulailler ! À l'aide !")
                : Pick($"Au secours ! On attaque {a.displayName} !", $"{a.displayName} ! Laisse-la, sale bête !");

        public static string AnimalRescued(string playerName, FarmAnimal a, int gold) =>
            Pick($"Merci, {playerName} ! Sans toi, {a.TheName} y passait. Tiens, {gold} pièces.",
                 $"Tu as sauvé {a.TheName} ! Je ne l'oublierai pas, {playerName}. Prends ça : {gold} pièces.");

        public static string AnimalLost(FarmAnimal a) =>
            Pick("Le loup a emporté une de mes poules... Misère.", "Une poule de moins. Maudits loups.");

        private static string Their(FarmAnimal a)
        {
            switch (a.kind)
            {
                case FarmAnimal.Kind.Chicken:
                case FarmAnimal.Kind.Rooster: return "mes poules";
                case FarmAnimal.Kind.Dog: return "mon chien";
                case FarmAnimal.Kind.Cat: return "mon chat";
                case FarmAnimal.Kind.Cow: return "ma vache";
                case FarmAnimal.Kind.Donkey: return "mon âne";
            }
            return "mes bêtes";
        }

        // ================================================================== La ferme (Hugo)

        public static string Milking(string cow) => Pick($"Tout doux, {cow}... Tout doux.", $"Allez, ma belle {cow}, un bon seau ce matin.");
        public static string CollectEggs(int eggs) =>
            eggs > 0 ? Pick($"{eggs} œufs ce matin ! Les filles ont bien travaillé.", "Des œufs tout chauds pour Gaspard.")
                     : "Pas un seul œuf ? Quelqu'un est passé avant moi...";
        public static string EggsSold(string playerName, int eggs, int price) =>
            Pick($"{eggs} œufs pour toi, {playerName}. {price} pièces, c'est donné !", "Des œufs du matin, rien de meilleur.");
        public static string EggTheftSeen(string playerName) =>
            Pick($"Hé ! {playerName} ! Ce sont MES œufs ! Voleur !", "Au voleur ! Il pille mon poulailler !");

        // ================================================================== Les enfants

        public static string KidPetDog(string dog) => Pick($"{dog} ! Viens ici, mon chien !", $"Assis, {dog} ! ... Bon, il s'assoit pas.");
    }
}
