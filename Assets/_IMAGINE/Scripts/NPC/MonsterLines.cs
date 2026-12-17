namespace Imagine
{
    /// <summary>Les phrases des villageois au sujet des monstres (gobelins, lune rouge...).</summary>
    public static class MonsterLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        /// <summary>Un marchand volé par les gobelins sur la route.</summary>
        public static string RobbedByGoblins(string playerName) =>
            Pick($"{playerName}... Les gobelins m'ont dévalisé sur la route ! Leur camp est à l'ouest de la route de la carrière. Si tu retrouves mes marchandises...",
                 "Ces maudits gobelins ont pillé ma charrette ! Tout est sûrement dans leur coffre, à leur camp.",
                 "Si quelqu'un pouvait donner une leçon à ces gobelins... Ils m'ont pris la moitié de ma cargaison.");

        public static string RedMoonEvening() =>
            Pick("La lune est rouge... Ce soir, je ferme tout à double tour.", "Tu as vu la lune ? Les loups vont venir. Reste près de la cloche.");
    }
}
