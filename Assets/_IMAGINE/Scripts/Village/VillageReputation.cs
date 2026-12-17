using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>Les titres que le village donne à un joueur (du pire au meilleur).</summary>
    public enum ReputationRank { Unwanted = -2, Disliked = -1, Traveler = 0, Friend = 1, Defender = 2, Hero = 3 }

    /// <summary>
    /// LA RÉPUTATION AU VILLAGE : ce que TOUT le village pense d'un joueur.
    ///
    /// Chaque villageois a sa propre confiance envers chaque joueur (NPCAgent.TrustOf) ;
    /// la réputation en est la MOYENNE, plus un bonus pour les exploits écrits dans le Livre du village
    /// (monstre unique vaincu, villageois sauvé, battue, concours de la fête...).
    ///
    ///   Indésirable  ≤ -0,30   tout le village se méfie : prix plus chers, accueil glacial
    ///   Mal vu       ≤ -0,10   l'Ancien fait la morale
    ///   Voyageur     <  0,15   le début
    ///   Ami du village  0,15   -3 % partout, on peut fonder un clan
    ///   Défenseur       0,35   -6 % partout, légendes secrètes
    ///   Héros de la vallée 0,60 (et un monstre unique vaincu)   -10 % partout, toutes les légendes
    ///
    /// 🌐 En multijoueur : calculée par le serveur, pour chaque joueur.
    /// </summary>
    public static class VillageReputation
    {
        private struct Cached { public float value; public float at; }
        private static readonly Dictionary<string, Cached> cache = new Dictionary<string, Cached>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cache.Clear();

        /// <summary>Réputation de -1 à 1 (gardée une seconde en mémoire : les boutiques la demandent souvent).</summary>
        public static float Of(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return 0f;
            if (cache.TryGetValue(playerId, out Cached c) && Time.time - c.at < 1f) return c.value;

            float sum = 0f;
            int count = 0;
            foreach (var npc in NPCAgent.All)
            {
                if (!(npc is VillagerBrain)) continue;
                sum += npc.TrustOf(playerId);
                count++;
            }
            float value = count > 0 ? sum / count : 0f;
            value += Deeds(playerId);
            value = Mathf.Clamp(value, -1f, 1f);
            cache[playerId] = new Cached { value = value, at = Time.time };
            return value;
        }

        public static float Of(Component who) => Of(NPCAgent.PlayerIdOf(who));

        /// <summary>Bonus des exploits écrits dans le Livre (au plus +0,35).</summary>
        public static float Deeds(string playerId)
        {
            float deeds = 0.12f * VillageChronicle.CountFor(playerId, ChronicleKind.Monster)
                        + 0.03f * VillageChronicle.CountFor(playerId, ChronicleKind.Rescue)
                        + 0.03f * VillageChronicle.CountFor(playerId, ChronicleKind.Battue)
                        + 0.03f * VillageChronicle.CountFor(playerId, ChronicleKind.Festival);
            return Mathf.Min(0.35f, deeds);
        }

        public static bool HasHeroicDeed(string playerId) => VillageChronicle.CountFor(playerId, ChronicleKind.Monster) > 0;

        public static ReputationRank RankOf(string playerId)
        {
            float r = Of(playerId);
            if (r <= -0.3f) return ReputationRank.Unwanted;
            if (r <= -0.1f) return ReputationRank.Disliked;
            if (r < 0.15f) return ReputationRank.Traveler;
            if (r < 0.35f) return ReputationRank.Friend;
            if (r < 0.6f || !(HasHeroicDeed(playerId) || r >= 0.8f)) return ReputationRank.Defender;
            return ReputationRank.Hero;
        }

        public static ReputationRank RankOf(Component who) => RankOf(NPCAgent.PlayerIdOf(who));

        public static string Title(ReputationRank rank)
        {
            switch (rank)
            {
                case ReputationRank.Unwanted: return "Indésirable";
                case ReputationRank.Disliked: return "Mal vu";
                case ReputationRank.Friend: return "Ami du village";
                case ReputationRank.Defender: return "Défenseur";
                case ReputationRank.Hero: return "Héros de la vallée";
                default: return "Voyageur";
            }
        }

        public static string TitleOf(Component who) => Title(RankOf(who));

        /// <summary>Ce que le titre change sur les prix de TOUS les villageois (négatif = moins cher).</summary>
        public static float PriceModifier(Component who)
        {
            switch (RankOf(who))
            {
                case ReputationRank.Unwanted: return 0.1f;
                case ReputationRank.Disliked: return 0.05f;
                case ReputationRank.Friend: return -0.03f;
                case ReputationRank.Defender: return -0.06f;
                case ReputationRank.Hero: return -0.1f;
                default: return 0f;
            }
        }

        /// <summary>Ce que le titre apporte (affiché dans le Livre de l'Ancien).</summary>
        public static string Perks(ReputationRank rank)
        {
            switch (rank)
            {
                case ReputationRank.Unwanted: return "Tout le village se méfie de vous : prix +10 %, accueil glacial.";
                case ReputationRank.Disliked: return "On vous regarde de travers : prix +5 %.";
                case ReputationRank.Friend: return "Prix -3 % chez tous les villageois. Vous pouvez fonder un clan.";
                case ReputationRank.Defender: return "Prix -6 % partout. L'Ancien vous confie des légendes secrètes.";
                case ReputationRank.Hero: return "Prix -10 % partout. Le village vous acclame. Toutes les légendes vous sont ouvertes.";
                default: return "Le village ne vous connaît pas encore. Rendez service, commercez, défendez-le.";
            }
        }

        /// <summary>Le seuil du titre suivant (null au sommet).</summary>
        public static string NextStep(Component who)
        {
            string id = NPCAgent.PlayerIdOf(who);
            switch (RankOf(id))
            {
                case ReputationRank.Unwanted:
                case ReputationRank.Disliked: return "Rendez service aux villageois pour regagner leur confiance.";
                case ReputationRank.Traveler: return "« Ami du village » à 15 % de réputation.";
                case ReputationRank.Friend: return "« Défenseur » à 35 % de réputation.";
                case ReputationRank.Defender:
                    return HasHeroicDeed(id)
                        ? "« Héros de la vallée » à 60 % de réputation."
                        : "« Héros de la vallée » : 60 % de réputation et un monstre unique vaincu (ou 80 %).";
                default: return null;
            }
        }

        /// <summary>Tout le village remercie (ou en veut à) un joueur : la confiance de chaque villageois change.</summary>
        public static void AddToAll(Component who, float delta)
        {
            string id = NPCAgent.PlayerIdOf(who);
            if (string.IsNullOrEmpty(id)) return;
            foreach (var npc in NPCAgent.All)
                if (npc is VillagerBrain) npc.AddTrust(id, delta);
            cache.Remove(id);
        }
    }
}
