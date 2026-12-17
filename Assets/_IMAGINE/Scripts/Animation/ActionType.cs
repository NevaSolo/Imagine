namespace Imagine
{
    /// <summary>
    /// Toutes les actions qui peuvent être animées (joueur, PNJ, monstres).
    ///
    /// Le nom de chaque valeur est AUSSI le nom du "Trigger" à créer dans l'Animator Controller
    /// (voir AnimatorBridge et docs/05_ANIMATIONS.md). Exemple : ActionType.Pickup → trigger "Pickup".
    ///
    /// ⚠️ Ajoute toujours les nouvelles valeurs À LA FIN (les numéros sont enregistrés dans les fichiers Unity).
    /// </summary>
    public enum ActionType
    {
        None = 0,

        // --- Commun (joueur, PNJ, monstres)
        Hurt = 1,        // recevoir un coup
        Die = 2,         // mourir
        Spawn = 3,       // apparaître (monstre qui réapparaît, monstre unique invoqué)
        Despawn = 4,     // disparaître (Fenrir à l'aube)

        // --- Joueur : déplacement
        Jump = 10,       // impulsion du saut
        Land = 11,       // réception au sol
        Respawn = 12,    // se relever au village après la mort

        // --- Joueur : combat et récolte
        Attack = 20,     // coup d'arme ou de poing (sans cible de récolte)
        ChopTree = 21,   // coup de hache sur un arbre
        Mine = 22,       // coup de pioche sur un rocher / filon
        Pickup = 23,     // ramasser un objet au sol
        Harvest = 24,    // cueillir (baies)

        // --- Joueur : survie
        Eat = 30,
        Drink = 31,
        Heal = 32,       // bandage, potion

        // --- Joueur : équipement
        Equip = 40,
        Unequip = 41,
        EquipArmor = 42,
        UnequipArmor = 43,

        // --- Joueur : fabrication et construction
        Craft = 50,          // à la main
        CraftWorkbench = 51, // à l'établi
        Smith = 52,          // à la forge
        Cook = 53,           // au feu de camp
        Build = 54,          // poser un bâtiment

        // --- Joueur : interactions
        Talk = 60,       // parler à un PNJ
        OpenChest = 61,
        Offering = 62,   // déposer une offrande sur un autel

        // --- PNJ
        Greet = 70,      // saluer le joueur
        Trade = 71,      // conclure un achat / une vente

        // --- Monstres
        Roar = 80,       // repère le joueur / s'éveille

        // --- PNJ : vie quotidienne (marchand, villageois)
        Sleep = 90,          // s'endormir
        Sit = 91,            // s'asseoir (tabouret, banc, feu du soir)
        OpenStall = 92,      // ouvrir l'étal (retirer la bâche, sortir les caisses)
        CloseStall = 93,     // fermer l'étal
        Stock = 94,          // installer / ranger la marchandise
        CountGold = 95,      // compter son or
        CallOut = 96,        // crier pour attirer les clients
        Wave = 97,           // faire au revoir de la main
        Point = 98,          // montrer du doigt
        Worry = 99,          // s'inquiéter, regarder autour de soi
        Flee = 100,          // s'enfuir (début de la fuite)
        LoadCart = 101,      // charger la charrette
        UnloadCart = 102,    // décharger la charrette
        HarnessAnimal = 103, // atteler l'âne / le cheval
        Announce = 104,      // annoncer à voix haute (« Nouvel arrivage ! »)
        CallForHelp = 105,   // appeler à l'aide
        WakeUp = 106,        // se réveiller, s'étirer
    }
}
