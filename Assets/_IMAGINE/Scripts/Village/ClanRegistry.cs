using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// LE REGISTRE DES CLANS, tenu par l'Ancien.
    ///
    /// Fonder un clan : un nom (unique), une devise, une couleur de bannière.
    /// Il faut être « Ami du village » et payer le droit d'inscription. L'Ancien bénit le clan,
    /// l'écrit dans le Livre du village, et tous les PNJ saluent ensuite ses membres par le nom du clan.
    ///
    /// Les clans sont enregistrés dans l'état du monde (WorldState) : ils survivent aux sauvegardes.
    /// 🌐 En multijoueur : le serveur garde le registre ; AddMember / RemoveMember servent aux invitations.
    /// </summary>
    public static class ClanRegistry
    {
        public const int FoundingFee = 100;
        public const ReputationRank RequiredRank = ReputationRank.Friend;
        public const int MinNameLength = 3;
        public const int MaxNameLength = 24;
        public const int MaxMottoLength = 60;

        /// <summary>Les couleurs de bannière proposées.</summary>
        public static readonly Color[] BannerColors =
        {
            new Color(0.75f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.8f), new Color(0.2f, 0.6f, 0.25f),
            new Color(0.95f, 0.8f, 0.2f), new Color(0.5f, 0.25f, 0.65f), new Color(0.12f, 0.12f, 0.14f),
            new Color(0.92f, 0.92f, 0.88f), new Color(0.85f, 0.45f, 0.15f),
        };

        public static readonly string[] BannerColorNames =
            { "Rouge", "Bleu", "Vert", "Or", "Pourpre", "Noir", "Blanc", "Orange" };

        public static IReadOnlyList<ClanRecord> All => WorldState.Clans;

        public static ClanRecord ClanOf(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            foreach (var clan in WorldState.Clans)
                if (clan.memberIds.Contains(playerId)) return clan;
            return null;
        }

        public static ClanRecord ClanOf(Component who) => ClanOf(NPCAgent.PlayerIdOf(who));

        /// <summary>Le nom du clan du joueur (null s'il n'en a pas).</summary>
        public static string ClanNameOf(Component who) => ClanOf(who)?.name;

        /// <summary>Le nom est-il valable ? (null = oui, sinon la raison)</summary>
        public static string NameProblem(string name)
        {
            name = Clean(name);
            if (name.Length < MinNameLength) return $"le nom doit faire au moins {MinNameLength} lettres";
            if (name.Length > MaxNameLength) return $"le nom doit faire au plus {MaxNameLength} caractères";
            bool letter = false;
            foreach (char c in name)
            {
                if (char.IsLetter(c)) { letter = true; continue; }
                if (char.IsDigit(c) || c == ' ' || c == '-' || c == '\'') continue;
                return $"caractère interdit : « {c} »";
            }
            if (!letter) return "le nom doit contenir des lettres";
            if (NameRules.IsOffensive(name)) return "ce nom n'est pas autorisé";
            foreach (var clan in WorldState.Clans)
                if (string.Equals(clan.name, name, StringComparison.OrdinalIgnoreCase)) return "ce nom est déjà pris";
            return null;
        }

        public static string MottoProblem(string motto)
        {
            motto = Clean(motto);
            if (motto.Length > MaxMottoLength) return $"la devise doit faire au plus {MaxMottoLength} caractères";
            if (NameRules.IsOffensive(motto)) return "cette devise n'est pas autorisée";
            return null;
        }

        /// <summary>Pourquoi ce joueur ne peut pas (encore) fonder de clan (null = il peut).</summary>
        public static string FoundProblem(Component founder, ItemData gold)
        {
            string id = NPCAgent.PlayerIdOf(founder);
            if (string.IsNullOrEmpty(id)) return "personne à inscrire";
            ClanRecord mine = ClanOf(id);
            if (mine != null) return $"vous êtes déjà membre de « {mine.name} »";
            if (VillageReputation.RankOf(id) < RequiredRank)
                return $"il faut être « {VillageReputation.Title(RequiredRank)} »";
            var inventory = founder.GetComponentInParent<Inventory>();
            if (gold != null && (inventory == null || inventory.Count(gold) < FoundingFee)) return $"il faut {FoundingFee} or";
            return null;
        }

        /// <summary>Fonde le clan (le joueur paie). Retourne le clan, ou null avec la raison dans problem.</summary>
        public static ClanRecord Found(Component founder, string name, string motto, int colorIndex, ItemData gold, out string problem)
        {
            name = Clean(name);
            motto = Clean(motto);
            problem = FoundProblem(founder, gold) ?? NameProblem(name) ?? MottoProblem(motto);
            if (problem != null) return null;

            var inventory = founder.GetComponentInParent<Inventory>();
            if (gold != null && (inventory == null || !inventory.Remove(gold, FoundingFee)))
            {
                problem = $"il faut {FoundingFee} or";
                return null;
            }

            string id = NPCAgent.PlayerIdOf(founder);
            string playerName = PlayerIdentity.NameOf(founder.gameObject);
            var clan = new ClanRecord
            {
                id = Guid.NewGuid().ToString("N"),
                name = name,
                motto = motto,
                banner = BannerColors[Mathf.Clamp(colorIndex, 0, BannerColors.Length - 1)],
                founderId = id,
                founderName = playerName,
                foundedDay = NPCAgent.Day,
                foundedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            };
            clan.memberIds.Add(id);
            clan.memberNames.Add(playerName);
            WorldState.AddClan(clan);
            return clan;
        }

        /// <summary>🌐 Multijoueur : un membre rejoint le clan (invitation acceptée).</summary>
        public static bool AddMember(ClanRecord clan, string playerId, string playerName)
        {
            if (clan == null || string.IsNullOrEmpty(playerId) || ClanOf(playerId) != null) return false;
            clan.memberIds.Add(playerId);
            clan.memberNames.Add(playerName ?? "");
            WorldState.SaveClans();
            return true;
        }

        /// <summary>Quitte le clan. Le dernier membre qui part dissout le clan.</summary>
        public static bool RemoveMember(string playerId)
        {
            ClanRecord clan = ClanOf(playerId);
            if (clan == null) return false;
            int index = clan.memberIds.IndexOf(playerId);
            clan.memberIds.RemoveAt(index);
            if (index < clan.memberNames.Count) clan.memberNames.RemoveAt(index);
            if (clan.memberIds.Count == 0) WorldState.RemoveClan(clan);
            else
            {
                if (clan.founderId == playerId)
                {
                    clan.founderId = clan.memberIds[0];
                    clan.founderName = clan.memberNames.Count > 0 ? clan.memberNames[0] : "";
                }
                WorldState.SaveClans();
            }
            return true;
        }

        /// <summary>Un code couleur pour le texte riche (« #c02626 »).</summary>
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        private static string Clean(string text) => (text ?? "").Trim().Replace("\n", " ").Replace("\r", "");
    }
}
