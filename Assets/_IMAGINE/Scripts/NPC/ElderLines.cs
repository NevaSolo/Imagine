using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Une légende que l'Ancien raconte. Ce ne sont pas des contes : ce sont de VRAIS indices sur le monde.
    /// Certaines ne sont confiées qu'aux joueurs que le village estime assez (minRank).
    /// </summary>
    public class ElderLegend
    {
        public string id;
        public string title;
        public ReputationRank minRank = ReputationRank.Traveler;
        /// <summary>Ce qu'il dit, phrase après phrase (bulles).</summary>
        public string[] lines;
        /// <summary>Ce qu'on retient (écrit dans le Livre, onglet Légendes).</summary>
        public string summary;
    }

    /// <summary>
    /// Répliques de l'Ancien (Aldric) : les nouvelles du village, les légendes, les conseils, les sermons.
    /// Pour ajouter une légende : ajoute un ElderLegend dans la liste Legends (lignes + résumé).
    /// </summary>
    public static class ElderLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        // ================================================================== Les légendes (vrais indices)

        public static readonly ElderLegend[] Legends =
        {
            new ElderLegend
            {
                id = "fondation",
                title = "La cloche et l'auberge",
                lines = new[]
                {
                    "Quand j'étais petit, il n'y avait ici que trois maisons et un puits.",
                    "Les loups venaient jusqu'à la place. Alors on a pendu une cloche devant ma maison.",
                    "Quand elle sonne, tout le monde court à l'abri. L'auberge a des murs épais : c'est le refuge de tous.",
                    "Retiens ça, voyageur : si un monstre entre au village, sonne la cloche. Les braves viendront.",
                },
                summary = "La cloche devant la maison de l'Ancien appelle tout le monde à l'abri, et les braves au combat. L'auberge est le refuge du village.",
            },
            new ElderLegend
            {
                id = "loups_rochers",
                title = "Les loups des rochers",
                lines = new[]
                {
                    "À la carrière, au nord-ouest, les loups ne sont pas comme les autres.",
                    "Ils vivent entre les pierres, et leur morsure brûle comme un serpent.",
                    "Beaucoup de mineurs sont rentrés fiévreux. Ysolde l'herboriste fait un antidote... avec la racine amère qui pousse là-bas.",
                },
                summary = "Les loups des rochers de la carrière (nord-ouest) empoisonnent. L'antidote d'Ysolde protège ; il se fait avec la racine amère de la carrière.",
            },
            new ElderLegend
            {
                id = "golem",
                title = "Le gardien des ruines",
                lines = new[]
                {
                    "Au nord, au bout du sentier, il y a les ruines d'une ville plus vieille que nos grands-pères.",
                    "Un géant de pierre y garde des cristaux anciens. Il ne dort jamais.",
                    "Le jour, il est déjà terrible. La nuit... la nuit, n'y va pas.",
                    "Pour arracher un cristal à la roche, il faut une pioche en fer. Le bois et la pierre s'y brisent.",
                },
                summary = "Les ruines au nord sont gardées par un Golem. Les cristaux anciens s'extraient à la pioche en fer. Encore plus dangereux la nuit.",
            },
            new ElderLegend
            {
                id = "fleur_lune",
                title = "La fleur qui n'aime pas le soleil",
                lines = new[]
                {
                    "Près des ruines du nord pousse une fleur pâle. Le jour, elle reste fermée comme un poing.",
                    "La nuit, elle s'ouvre et brille un peu. C'est la fleur de lune.",
                    "Ysolde en fait un élixir : on y voit dans le noir, et les bêtes vous sentent moins.",
                    "Mais pour la cueillir, il faut aller près des ruines... la nuit. Tu vois le problème.",
                },
                summary = "La fleur de lune s'ouvre la nuit près des ruines du nord. Ysolde en tire l'Élixir de nuit (voir dans le noir, être moins repéré).",
            },
            new ElderLegend
            {
                id = "fenrir",
                title = "Le Loup d'Ombre",
                lines = new[]
                {
                    "Certaines nuits (jamais la toute première), on entend un hurlement glacé dans la forêt de l'est.",
                    "C'est Fenrir, le Loup d'Ombre. Grand comme un cheval, rapide comme un homme qui court.",
                    "Il ne se montre pas toujours au même endroit : au fond des bois, au nord, au sud, ou près du cœur de la forêt.",
                    "À l'aube, il se dissipe comme une fumée. Celui qui le vaincra portera son croc... et personne d'autre, jamais.",
                },
                summary = "Fenrir apparaît certaines nuits (dès la 2e) au fond de la forêt de l'est, à l'un de plusieurs repaires. Il disparaît à l'aube. Son croc est une dague unique.",
            },
            new ElderLegend
            {
                id = "autel",
                title = "L'autel oublié",
                minRank = ReputationRank.Friend,
                lines = new[]
                {
                    "Je vais te dire une chose que je ne dis pas à tout le monde.",
                    "Très loin au sud-ouest, bien au-delà des champs, il y a un cercle de rochers géants.",
                    "Il n'y a pas de chemin. Et le cercle n'a qu'une seule ouverture, étroite, tournée vers le nord-est.",
                    "Au milieu dort un autel de pierre bleue. Sur sa table, trois creux vides... comme s'ils attendaient quelque chose.",
                },
                summary = "Un autel oublié se cache très loin au sud-ouest, dans un cercle de rochers sans chemin. Une seule ouverture, au nord-est. Trois emplacements vides sur l'autel.",
            },
            new ElderLegend
            {
                id = "trois_cristaux",
                title = "Les trois cristaux",
                minRank = ReputationRank.Defender,
                lines = new[]
                {
                    "Tu as gagné le respect du village. Alors écoute bien.",
                    "Les trois creux de l'autel oublié attendent trois cristaux anciens. Ceux du Golem des ruines.",
                    "Pose-les, et la terre tremblera : le Gardien de Cristal se réveillera.",
                    "Il frappe comme un rocher qui tombe. Mais celui qui le brisera emportera sa lame de cristal vivant.",
                    "Prépare-toi. Des potions, une bonne armure. Et n'y va pas seul, si tu peux.",
                },
                summary = "Trois cristaux anciens posés sur l'autel oublié réveillent le Gardien de Cristal. Très puissant. Il garde une lame unique.",
            },
            new ElderLegend
            {
                id = "porteurs",
                title = "Les porteurs de légende",
                minRank = ReputationRank.Hero,
                lines = new[]
                {
                    "Les armes des monstres uniques n'existent qu'une fois dans tout le monde.",
                    "Elles ne se forgent pas, ne s'achètent pas. Elles passent de main en main... par le duel.",
                    "Le perdant d'un duel officiel perd son équipement. Le Livre écrit chaque nouveau porteur.",
                    "Toi qui es un héros : garde bien ce que tu portes. D'autres viendront te le disputer.",
                },
                summary = "Chaque arme unique n'existe qu'une fois. Elle change de main par le duel officiel (le perdant perd son équipement) ; le Livre note chaque porteur.",
            },
            new ElderLegend
            {
                id = "grondefer",
                title = "Le père des sangliers",
                lines = new[]
                {
                    "Dans la forêt de l'est vit un sanglier plus vieux que moi. On l'appelle Grondefer.",
                    "Il ne sort pas pour un rien. Mais tue ses petits... cinq, peut-être, et il viendra te chercher.",
                    "Ses charges brisent les chênes. Personne ne lui résiste en face.",
                    "Alors ne reste pas en face : attends-le devant un gros arbre, et saute de côté. Sonné, il ne se défend plus.",
                },
                summary = "Grondefer, le Roi Sanglier, sort de sa bauge quand on a abattu cinq sangliers. Attire sa charge contre un gros arbre : sonné, il ne se défend plus.",
            },
            new ElderLegend
            {
                id = "reine_tisseuse",
                title = "La grotte qui tisse",
                minRank = ReputationRank.Friend,
                lines = new[]
                {
                    "À la carrière, il y a une grotte que les mineurs ne regardent plus.",
                    "Des araignées grosses comme des chiens en gardent l'entrée. Au fond, un mur de toiles.",
                    "Derrière vit leur mère : la Reine Tisseuse. Elle marche au plafond et tombe sur ceux qui s'arrêtent.",
                    "Le mur ne cède qu'au feu. Une torche : du bois, et la soie de ses propres filles.",
                },
                summary = "Au fond de la grotte de la carrière, un mur de toiles cache la Reine Tisseuse. Il se brûle avec une torche (bois + soie d'araignée). Ne jamais rester immobile : elle tombe du plafond.",
            },
        };

        public static ElderLegend FindLegend(string id)
        {
            foreach (var legend in Legends)
                if (legend.id == id) return legend;
            return null;
        }

        // ================================================================== Accueil

        public static string Welcome(string hello) =>
            Pick($"{hello}, mon enfant. Approche, mes oreilles ne sont plus ce qu'elles étaient.",
                 $"{hello} ! Un nouveau visage... Assieds-toi, raconte-moi d'où tu viens.",
                 "Ah, de la visite. Le Livre du village aime les nouveaux noms.");

        public static string Visitor() =>
            Pick("Que puis-je pour toi ? Le Livre est ouvert.", "Tu veux entendre une histoire ? Ou voir le Livre ?",
                 "Assieds-toi. Les jambes d'un vieil homme sont lentes, mais sa mémoire est longue.");

        public static string Sermon(string playerName) =>
            Pick($"{playerName}... On me dit des choses sur toi. Un village, c'est une famille. On ne frappe pas sa famille.",
                 "Le respect se gagne goutte à goutte, et se perd d'un seul coup. Rends service, et on oubliera.",
                 "Tu sais, j'ai vu passer beaucoup de voyageurs. Ceux qui restent sont ceux qui aident.");

        public static string VillageDistrusts(string playerName) =>
            Pick($"{playerName}. Tout le village se méfie de toi, maintenant. Même moi, j'ai du mal à te défendre.",
                 "Les portes se ferment quand tu passes. Ce n'est pas un hasard. Change, tant qu'il est temps.");

        public static string ClanGreet(string playerName, string clanName) =>
            Pick($"Ah ! {playerName}, du clan « {clanName} ». Que ta bannière flotte longtemps.",
                 $"« {clanName} »... Je l'ai écrit moi-même dans le registre. Bienvenue, {playerName}.");

        public static string HeroGreet(string playerName) =>
            Pick($"{playerName}, héros de la vallée. Le Livre a une page entière pour toi.",
                 "Les enfants jouent à être toi, tu sais. Ça me fait rire.");

        public static string Congratulate(string playerName, string deed) =>
            Pick($"{playerName} ! J'ai écrit ton nom dans le Livre : {deed}",
                 $"On ne parle que de toi au village. {deed} Je l'ai écrit de ma plus belle plume.");

        public static string UniqueWeapon(ItemData item)
        {
            if (item == null) return "Cette arme...";
            if (item.id == "unique_croc_fenrir")
                return Pick("Le Croc de Fenrir... Je l'ai vu une fois, dans ma jeunesse. Briller dans le noir, au fond des bois.",
                            "Le croc du Loup d'Ombre. Je n'aurais jamais cru le voir de mes yeux, et tenu par une main amie.");
            if (item.id == "unique_lame_gardien")
                return Pick("La lame du Gardien... Alors l'autel existe vraiment. Mon grand-père avait raison.",
                            "Du cristal vivant. Il chante quand tu marches, tu l'entends ? Prends-en soin.");
            return $"{item.displayName}... Une arme de légende. Le Livre connaît son nom.";
        }

        public static string ThanksForVillage(string villager) =>
            Pick($"Tu as sauvé {villager}. Au nom de tout le village : merci. On ne l'oubliera pas.",
                 $"On m'a raconté pour {villager}. Le village a une dette envers toi, mon enfant.");

        public static string RuinsWarning() =>
            Pick("Hé ! Pas vers les ruines à cette heure ! La nuit, le géant de pierre ne pardonne pas !",
                 "Tu montes aux ruines ? La nuit tombe, mon enfant. Reviens demain, avec le soleil.",
                 "Les ruines, la nuit... J'ai enterré des gens plus forts que toi. Sois prudent !");

        public static string FalseAlarm() =>
            Pick("Qui a sonné la cloche ?! Il n'y a aucun monstre ! On ne joue pas avec ça !",
                 "La cloche n'est pas un jouet. Le jour où il y aura un vrai danger, plus personne ne courra.");

        public static string ThanksAlarm() =>
            Pick("Bien joué, tu as donné l'alerte !", "Merci d'avoir sonné. Mes jambes ne vont plus si vite.");

        // ================================================================== Sa journée

        public static string RingBell() => Pick("Un monstre ! À la cloche, vite !", "Aux abris ! Tout le monde aux abris !");
        public static string TakeCover() => Pick("Je ne suis plus d'âge à me battre... À l'abri !", "Allez, allez, tout le monde dedans !");
        public static string Recovered() => Pick("Je suis vieux, mais pas encore mort. Où est ma canne ?", "Ah, ça va mieux. Le Livre m'attendait.");

        public static string Writing() =>
            Pick("Voyons... Jour " + NPCAgent.Day + ". Le temps était...", "Une page de plus. Le Livre grossit.",
                 "Hm, où ai-je mis ma plume ?");

        public static string Announce(ChronicleEntry entry) =>
            Pick($"Écoutez ! J'écris dans le Livre : {entry.text}", $"Une nouvelle page pour le Livre du village : {entry.text}");

        public static string Birds() =>
            Pick("Petits, petits... Tenez, des miettes.", "Toujours les mêmes gourmands, hein ?",
                 "Les oiseaux savent quand il va pleuvoir. Moi, c'est mon genou.");

        public static string TourHello(NPCAgent other) =>
            Pick($"Bonjour, {other.npcName}. Quoi de neuf ?", $"Alors {other.npcName}, comment va ?",
                 $"{other.npcName} ! Tu as une minute pour un vieil homme ?");

        public static string TourAnswer(VillagerBrain other)
        {
            if (other.Injured) return Pick("Aïe... Ça ira, Aldric.", "Une mauvaise rencontre sur la route. Je m'en remettrai.");
            if (!string.IsNullOrEmpty(other.PlannedDestinationName)) return $"Je pars demain vers {other.PlannedDestinationName}.";
            if (VillageFestival.Tomorrow) return "Demain c'est la fête ! J'ai hâte.";
            return Pick("Tout va bien, Aldric.", "Le travail, toujours le travail !", "Rien de neuf. Et vous, vos jambes ?",
                        "On a vu des loups près de la route, hier.");
        }

        /// <summary>Ce que l'Ancien retient de sa visite (les nouvelles du jour, dans le Livre).</summary>
        public static string NewsAbout(VillagerBrain other)
        {
            if (other.Injured) return $"{other.npcName} est blessé{other.E} et se repose.";
            if (!string.IsNullOrEmpty(other.PlannedDestinationName)) return $"{other.npcName} part demain vers {other.PlannedDestinationName}.";
            return $"{other.npcName} va bien.";
        }

        public static string FindThem(VillagerBrain other, bool overdue) =>
            overdue
                ? Pick($"{other.npcName} n'est toujours pas rentré{other.E} de {other.TripDestinationName}... Ce n'est pas normal. Va voir, je t'en prie.",
                       $"Je m'inquiète pour {other.npcName}. Parti{other.E} vers {other.TripDestinationName} depuis trop longtemps. Tu pourrais aller voir ?")
                : Pick($"Tu entends ? C'est {other.npcName}, sur la route de {other.TripDestinationName} ! Va l'aider, vite !",
                       $"{other.npcName} appelle à l'aide ! Mes jambes sont trop vieilles... Cours !");

        public static string StoryStart(ElderLegend legend) =>
            Pick($"Approchez, approchez. Je vais vous raconter « {legend.title} ».", $"Ah... « {legend.title} ». Écoutez bien.");

        public static string StoryEnd() =>
            Pick("Et c'est pour ça qu'il faut écouter les vieux.", "Voilà. Une autre, demain soir.", "Hm. Où en étais-je ? Ah oui, c'est fini.");

        public static string NotYetLegend() =>
            Pick("Celle-là... Reviens quand le village te connaîtra mieux.", "Certaines histoires se méritent, mon enfant.");

        // ================================================================== Fête

        public static string FestivalTomorrow() =>
            Pick("Oyez ! Demain, c'est la fête du village ! Tables sur la place, concours de tir, et des histoires au feu du soir !",
                 "Demain, jour de fête ! Les marchands feront des prix, et Rurik remet son titre d'archer en jeu !");

        public static string FestivalToday() =>
            Pick("C'est jour de fête ! Concours de tir sur la place jusqu'à 18h. Ce soir, tous au feu de camp !",
                 "Bonne fête à tous ! Qui osera battre Rurik au tir, cette année ?");

        public static string ContestRegistered(int rurikScore) =>
            Pick($"Inscrit ! Cinq flèches dans la cible de la place. Rurik a fait {rurikScore}. À toi !",
                 $"Bonne chance ! Plus tu tires de loin, plus ça compte. Il te faut {rurikScore} points.");

        public static string ContestWon(string playerName) =>
            Pick($"{playerName} a battu Rurik ! Ça, c'est pour le Livre !", $"Bravo, {playerName} ! Rurik va bouder toute la semaine.");

        public static string ContestLost() =>
            Pick("Rurik garde son titre... Ce sera pour la prochaine fête.", "Pas mal, pas mal. Mais Rurik tire depuis quarante ans.");

        // ================================================================== Clans

        public static string ClanBlessed(string clanName, string motto) =>
            string.IsNullOrEmpty(motto)
                ? $"Par la cloche et par le Livre, je bénis le clan « {clanName} ». Que vos routes soient sûres."
                : $"Par la cloche et par le Livre, je bénis le clan « {clanName} ». « {motto} » : que ce soit vrai longtemps.";

        public static string ClanLeft(string clanName) =>
            Pick($"Tu quittes « {clanName} »... Je raye ton nom du registre. C'est triste, un nom rayé.",
                 "Les clans se font et se défont. Le Livre, lui, se souvient.");

        // ================================================================== Duels

        public static string DuelCalled(string opponent, string playerName) =>
            Pick($"Un duel d'entraînement ! {opponent} contre {playerName}. Au cercle de la place !",
                 $"{playerName} défie {opponent}. Au cercle ! Et pas de coups bas !");

        public static string DuelBlessing() =>
            Pick("Je bénis ce duel. On se bat pour apprendre, pas pour blesser.",
                 "Règle simple : sous trente pour cent de forces, on s'arrête. Hors du cercle, on a perdu.");

        public static string DuelWon(string playerName, string opponent) =>
            Pick($"Victoire de {playerName} ! {opponent} pose un genou à terre. Bien combattu, tous les deux.",
                 $"{playerName} l'emporte ! {opponent}, tu as été digne.");

        public static string DuelLost(string playerName, string opponent, string reason) =>
            reason != null
                ? $"{opponent} gagne : {reason}. Rien n'est perdu, {playerName}, c'était pour apprendre."
                : Pick($"{opponent} l'emporte ! Relève-toi, {playerName}. On apprend plus en perdant.",
                       $"Victoire de {opponent}. Ne fais pas cette tête, {playerName} : tu as encore ton épée.");

        public static string DuelCancelled(string reason) =>
            reason != null ? $"Le duel s'arrête : {reason}." : "Le duel est annulé.";

        public static string OpponentLost() =>
            Pick("Bien joué... Tu frappes fort.", "Je me rends ! La prochaine fois, je ne te ferai pas de cadeau.");

        public static string OpponentWon() =>
            Pick("Ha ! Il faudra plus d'entraînement !", "Pas mal, pour un début.", "Relève ta garde, la prochaine fois.");
    }
}
