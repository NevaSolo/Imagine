using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Les répliques des villageois sans boutique : Hugo (fermier), Brann (bûcheron), Maëlle (lavandière)
    /// et ses enfants Pip et Lune. Voir CommonerBrain.
    /// </summary>
    public static class CommonerLines
    {
        private static string Pick(params string[] options) => NPCLines.Pick(options);

        // ================================================================== Hugo, le fermier

        public static string FarmerGreet(string playerName, int ripe) =>
            ripe > 0
                ? Pick($"Salut, {playerName} ! {ripe} parcelle{(ripe > 1 ? "s sont mûres" : " est mûre")}. Un coup de main ? Je paie !",
                       "Ah, de la visite ! Tu tombes bien : la récolte n'attend pas.")
                : Pick($"Bonjour, {playerName}. La terre est lourde aujourd'hui.",
                       "Ça pousse, ça pousse... Faut juste de la patience. Et de l'eau.");

        public static string FarmerTalk(int ripe, int basket) =>
            ripe > 0 ? "Récolte une parcelle mûre pendant que je suis là : 3 pièces la parcelle, et les légumes vont dans mon panier."
            : basket > 0 ? $"Mon panier est presque prêt : {basket} légumes pour Gaspard. Sa soupe dépend de moi, tu sais."
            : Pick("Laboure, sème, arrose, attends. Ça fait vingt ans que je fais ça.",
                   "Si tu vois un loup près du champ, préviens-moi. Mes poules ont peur de leur ombre.");

        public static string Plowing() => Pick("Allez, la houe...", "Cette terre est pleine de cailloux.", "Encore un sillon.");
        public static string Sowing() => Pick("Des carottes ici, des choux là.", "Pousse, petite graine.");
        public static string Watering() => Pick("Un peu d'eau, et ça repart.", "Pas une goutte de pluie depuis deux jours...");
        public static string Harvesting() => Pick("Belles carottes ! Gaspard va être content.", "Ah, ça c'est une récolte !");
        public static string FeedChickens() => Pick("Petits, petits, petits !", "Allez, mangez, les filles !", "Pas de bagarre, il y en a pour tout le monde !");

        public static string DeliverInn(string innkeeper, int amount) =>
            Pick($"{innkeeper} ! Voilà de quoi remplir ton garde-manger : légumes, œufs et lait !", $"Livraison ! {amount} bonnes choses de la ferme, toutes fraîches.");

        public static string HelpThanks(string playerName, int pay) =>
            Pick($"Merci, {playerName} ! Tiens, {pay} pièces. Bien mérité.", $"T'as la main verte, {playerName} ! {pay} pièces pour toi.");

        public static string TheftSeen(string playerName) =>
            Pick($"Hé ! {playerName} ! Ce sont MES légumes ! Voleur !", $"Je t'ai vu, {playerName} ! Tout le village va le savoir !");

        public static string TheftWitness(string playerName, string farmer) =>
            Pick($"Hé, {playerName} ! C'est le champ de {farmer}, ça !", "Au voleur ! Au voleur !");

        public static string TheftDiscovered(int plots) =>
            plots > 1 ? $"Quelqu'un a pillé {plots} parcelles cette nuit ! Si je tiens le voleur..."
                      : "Quelqu'un s'est servi dans mon champ cette nuit ! Les voleurs...";

        // ================================================================== Brann, le bûcheron

        public static string WoodcutterGreet(string playerName, bool pileFull) =>
            pileFull ? Pick($"{playerName} ! Mon tas est plein. Une bonne journée de hache.", "Le bois est rentré. On aura chaud cet hiver.")
                     : Pick($"Salut, {playerName}. T'as du bois ? Je te le rachète, deux pièces la bûche.",
                            "Hm. Bonjour.", $"{playerName}. Fais attention en forêt : les loups sont nerveux.");

        public static string WoodcutterTalk(int logs, int max, bool forgeLow) =>
            forgeLow ? "Tora n'a presque plus de bois pour sa forge. Je lui en porte dès que mon tas le permet."
            : logs < max / 3 ? "Mon tas est presque vide. Si t'as du bois, pose-le sur le tas : je paie."
            : Pick("Un bon arbre, une bonne hache, et du silence. C'est tout ce qu'il me faut.",
                   "Je coupe à l'orée, jamais au cœur de la forêt. Là-bas, c'est chez les loups.",
                   "Le soir, c'est mon bois qui brûle au feu de camp. Pense à me remercier, hein.");

        public static string Chopping() => Pick("Hah !", "Encore quelques coups...", "Il va tomber, celui-là !");
        public static string Timber() => Pick("Attention ! Ça tombe !", "Et un de plus !");
        public static string DeliverForge(string smith) => Pick($"{smith} ! Du bois pour ta forge !", $"Tiens, {smith}. De quoi chauffer un moment.");
        public static string FeedCampfire() => Pick("Deux belles bûches pour ce soir.", "Le feu aura de quoi manger.");
        public static string WoodThanks(string playerName, int amount) =>
            amount >= 5 ? $"Ça, c'est une belle brassée, {playerName} ! Merci." : Pick("Merci pour le bois.", "Hm. Du bon bois. Merci.");

        public static string ForestWolf() => Pick("Un loup ! Je recule !", "Hé ! Va-t'en, sale bête !");

        // ================================================================== Maëlle, la lavandière

        public static string WasherGreet(string playerName) =>
            Pick($"Ah, {playerName} ! Approche, j'ai des nouvelles !", $"Bonjour, {playerName} ! Tu sais pas la dernière ?",
                 "Tiens, de la visite ! Assieds-toi, j'en ai pour une minute avec ce drap.");

        /// <summary>Une nouvelle qui concerne le joueur lui-même.</summary>
        public static string GossipAboutYou(string playerName, string text) =>
            Pick($"{playerName} ! Tout le village en parle : « {text} » C'est vrai, alors ?",
                 $"On m'a raconté que... « {text} » C'est bien toi, non ?");

        public static string GossipNews(string text) =>
            Pick($"Tu sais pas la dernière ? « {text} »", $"Paraît que... « {text} » Si, si, je te jure !",
                 $"Au puits, ce matin, on ne parlait que de ça : « {text} »");

        public static string GossipRumor(VillagerBrain m)
        {
            string rumor = NPCLines.Rumor(m);
            return Pick($"Entre nous... {rumor}", $"On dit que... {rumor}");
        }

        public static string Washing() => Pick("Frotte, frotte...", "Cette tache de Rurik ne partira jamais.", "Ce linge est plus sale qu'un ours.");
        public static string Hanging() => Pick("Avec ce vent, ce sera sec en deux heures.", "Voilà, bien étendu.");
        public static string WaterForInn(string innkeeper) => Pick($"{innkeeper}, tes seaux d'eau !", "L'eau pour la cuisine !");
        public static string CallKids(string a, string b) => Pick($"{a} ! {b} ! À la maison, tout de suite !", $"{a}, {b}, on rentre !");

        // ================================================================== Pip et Lune, les enfants

        public static string ChildGreet(string playerName, bool hero) =>
            hero ? Pick($"C'est {playerName} ! Le héros !", $"Wah ! {playerName} ! Tu nous montres ton arme ?")
                 : Pick("Salut !", "T'es qui, toi ?", "Tu joues avec nous ?", "Bonjour, monsieur-madame !");

        public static string ChildTalk(bool hero) =>
            hero ? Pick("C'est vrai que t'as tué un monstre ? Il était grand comment ?", "Quand je serai grand, je serai comme toi !")
                 : Pick("Maman dit qu'il faut pas aller vers les ruines. Toi t'y es allé ?",
                        "Aldric raconte des histoires de monstres le soir. Tu viens écouter ?",
                        "Le chien de Hugo, il s'appelle Croc. Il aboie quand y a des loups.");

        public static string Chase(bool leader) =>
            leader ? Pick("Attrape-moi si tu peux !", "Trop lent ! Trop lent !", "Hé hé !")
                   : Pick("Je vais t'avoir !", "Attends-moi !", "Touché ! ... Non ? Si !");

        public static string MockDuel(bool leader) =>
            leader ? Pick("En garde ! Je suis Tora la forgeronne !", "Je suis Rurik, et je vais te transformer en tapis !")
                   : Pick("Moi, je suis le héros qui a battu le Golem !", "Tu peux pas me battre, j'ai une épée en bois !");

        public static string DuelYield() => Pick("Je me rends ! Je me rends !", "Pouce ! Pouce !");
        public static string FollowHero() => Pick("On peut venir avec toi ?", "Attends-nous !", "Tu vas tuer un monstre ? On regarde !");
        public static string StopFollow() => Pick("Bon... Maman veut pas qu'on aille trop loin.", "On reste là. Reviens nous raconter !");
        public static string Story() => Pick("Encore une histoire !", "Et après ? Et après ?", "Ouhhh...", "J'ai même pas peur.");
        public static string DogBark() => Pick("Croc aboie ! Maman !", "Y a un loup ! Vite, à la maison !");
        public static string Bedtime() => Pick("Déjà ? Encore cinq minutes...", "Bonne nuit, Aldric !");

        // ================================================================== Tout le monde

        public static string CheerDuel() => Pick("Allez ! Allez !", "Frappe ! Frappe !", "Oh ! Joli coup !", "Hou !");
        public static string CheerContest() => Pick("En plein dans le mille !", "Allez, encore une !", "Concentre-toi !");
        public static string SmallFire() => Pick("Le feu est maigre ce soir... Brann n'a pas apporté de bûches ?",
                                                 "Brrr. Il fait froid près de ce petit feu.");
    }
}
