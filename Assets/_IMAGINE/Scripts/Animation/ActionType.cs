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

        // --- PNJ : forgeron
        LightForge = 107,    // allumer la forge (ou le feu de la cuisine)
        Bellows = 108,       // actionner le soufflet (attiser le feu)
        Hammer = 109,        // frapper le métal sur l'enclume
        Quench = 110,        // tremper la pièce dans l'eau (vapeur !)
        Inspect = 111,       // examiner un objet (travail fini, outils)
        CoverFire = 112,     // couvrir les braises (fin de journée)

        // --- PNJ : aubergiste (LightForge sert aussi à allumer le feu de la cuisine)
        Sweep = 113,         // balayer la salle
        Serve = 114,         // servir un plat ou une boisson à table
        Wipe = 115,          // essuyer le comptoir, une chope
        PourDrink = 116,     // tirer une boisson au tonneau
        LightLamp = 117,     // allumer / éteindre une lanterne
        FetchWater = 118,    // remplir des seaux au puits

        // --- PNJ : herboriste
        Water = 119,         // arroser le jardin
        Gather = 120,        // cueillir une plante (accroupi)
        Grind = 121,         // broyer au mortier
        Stir = 122,          // remuer le chaudron
        Treat = 123,         // soigner quelqu'un (panser, faire boire)
        Bottle = 124,        // mettre un remède en fiole

        // --- Chasse (chasseur, et ShootArrow pour le joueur avec un arc)
        Track = 125,         // suivre une piste (accroupi, examine le sol)
        Aim = 126,           // bander l'arc et viser
        ShootArrow = 127,    // décocher une flèche
        Skin = 128,          // dépecer le gibier (à genoux)
        Tan = 129,           // gratter et tendre une peau sur son cadre
        SmokeMeat = 130,     // suspendre la viande au-dessus du feu (fumage)
        SetTrap = 131,       // poser ou relever un piège

        // --- L'Ancien (et la cloche d'alarme pour tout le monde)
        RingBell = 132,      // sonner la cloche d'alarme (tirer la corde)
        Write = 133,         // écrire dans le Livre du village (au pupitre)
        Read = 134,          // lire le Livre
        TellStory = 135,     // raconter une légende (grands gestes)
        FeedBirds = 136,     // jeter des miettes aux oiseaux
        LeanOnCane = 137,    // s'arrêter, appuyé sur sa canne (souffler un peu)
        Bless = 138,         // bénir (un clan qui naît, un duel qui commence)
        Duel = 139,          // saluer l'adversaire avant un duel
        Yield = 140,         // s'avouer vaincu (genou à terre)
        Cheer = 141,         // lever le poing, applaudir (victoire, fête)

        // --- Villageois (fermier, bûcheron, lavandière, enfants) et animaux du village
        Hoe = 142,           // labourer une parcelle à la houe
        Sow = 143,           // semer (jeter les graines à la volée)
        FeedAnimals = 144,   // nourrir les poules (grain jeté au sol)
        CarryLoad = 145,     // porter une charge (panier, fagot, seaux) : prendre ou poser
        Wash = 146,          // laver du linge au baquet
        HangLaundry = 147,   // étendre (ou décrocher) le linge
        Play = 148,          // jouer (enfants : courir, sauter, chat perché)
        Bark = 149,          // aboyer (le chien du village)

        // --- Animaux du village (et les gestes des joueurs et PNJ envers eux)
        Milk = 150,          // traire la vache (accroupi sur un tabouret)
        CollectEggs = 151,   // ramasser les œufs au poulailler
        Pet = 152,           // caresser un animal (joueur, enfants)
        Crow = 153,          // le coq chante à l'aube
        Graze = 154,         // brouter (vache, âne)
        Peck = 155,          // picorer (poules) ; le chat bondit sur une souris
        Purr = 156,          // ronronner, remuer la queue (content d'être caressé)
        FlyAway = 157,       // s'envoler (les oiseaux d'Aldric)

        // --- Monstres : les coups annoncés et les attaques spéciales (voir MonsterAI)
        WindUp = 158,        // préparer son coup (se ramasser, gratter le sol, lever le bras) : le moment d'esquiver
        Charge = 159,        // charger en ligne droite (sanglier, Grondefer)
        Pounce = 160,        // bondir sur sa proie (loup, Fenrir)
        Howl = 161,          // hurler pour appeler la meute
        RearUp = 162,        // se dresser, grogner (l'ours prévient ; le golem lève les bras avant de frapper le sol)
        SpinWeb = 163,       // cracher une toile, grimper au plafond (araignées)
        DropDown = 164,      // retomber du plafond sur sa proie (la Reine Tisseuse)
        RiseFromGround = 165,// sortir du sol, se relever (squelettes)
        Stunned = 166,       // étourdi (après avoir percuté un arbre, frappé par une arme qui renverse)
    }
}
