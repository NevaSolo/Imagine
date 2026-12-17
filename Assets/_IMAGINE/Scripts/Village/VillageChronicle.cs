using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>Le genre d'une page du Livre (pour les couleurs et le calcul de la réputation).</summary>
    public enum ChronicleKind { Monster, Legendary, Rescue, Battue, Trip, Clan, Festival, Duel, Village, Bestiary, Raid }

    /// <summary>
    /// LE LIVRE DU VILLAGE, tenu par l'Ancien (Aldric) : l'histoire du monde, écrite au fil du jeu.
    ///
    ///   - les monstres uniques vaincus (par qui, quand) ;
    ///   - les objets légendaires (le premier porteur, puis chaque nouveau propriétaire) ;
    ///   - les grands événements : villageois sauvés, battues, voyages qui ont mal tourné,
    ///     clans fondés, fêtes, duels d'entraînement gagnés.
    ///
    /// Les pages sont enregistrées dans l'état du monde (WorldState, fichier imagine_world.json) :
    /// recharger une vieille sauvegarde n'efface pas l'histoire.
    /// 🌐 En multijoueur, le Livre vivra sur le serveur : tous les joueurs lisent la même histoire.
    /// </summary>
    public static class VillageChronicle
    {
        /// <summary>Une nouvelle page vient d'être écrite (l'Ancien l'annonce, les PNJ en parlent).</summary>
        public static event Action<ChronicleEntry> Recorded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Recorded = null;

        public static IReadOnlyList<ChronicleEntry> Pages => WorldState.Chronicle;

        /// <summary>Écrit une page sur un joueur (ou sur le village si player est null).</summary>
        public static ChronicleEntry Record(ChronicleKind kind, string text, GameObject player = null, string key = null)
        {
            string name = player != null ? PlayerIdentity.NameOf(player) : "";
            string id = player != null ? NPCAgent.PlayerIdOf(player.transform) : "";
            return Add(kind, text, name, id, key, true);
        }

        /// <summary>Écrit une page. Sans clé, la même phrase n'est écrite qu'une fois par jour.</summary>
        public static ChronicleEntry Add(ChronicleKind kind, string text, string whoName, string whoId, string key, bool announce)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int day = NPCAgent.Day;
            if (string.IsNullOrEmpty(key)) key = $"{kind}:{day}:{text}";
            if (WorldState.HasChronicle(key)) return null;

            var entry = new ChronicleEntry
            {
                key = key,
                kind = (int)kind,
                day = day,
                text = text,
                who = whoName ?? "",
                whoId = whoId ?? "",
            };
            WorldState.AddChronicle(entry);
            if (announce) Recorded?.Invoke(entry);
            return entry;
        }

        /// <summary>
        /// Recopie dans le Livre ce que l'état du monde sait déjà : monstres uniques vaincus, objets légendaires.
        /// Appelé régulièrement par l'Ancien (announce = false au premier passage : on n'annonce pas le passé).
        /// </summary>
        public static void SyncWorld(bool announce)
        {
            foreach (var record in WorldState.DefeatedMonsters)
            {
                string key = "monstre:" + record.monsterId;
                if (WorldState.HasChronicle(key)) continue;
                string title = string.IsNullOrEmpty(record.monsterTitle) ? record.monsterId : record.monsterTitle;
                Add(ChronicleKind.Monster, $"{record.defeatedBy} a vaincu {title}.", record.defeatedBy, IdOfName(record.defeatedBy), key, announce);
            }

            foreach (var record in WorldState.UniqueItems)
            {
                string itemName = ItemName(record.itemId);
                string first = "objet:" + record.itemId;
                if (!WorldState.HasChronicle(first) && !string.IsNullOrEmpty(record.firstObtainedBy))
                    Add(ChronicleKind.Legendary, $"{record.firstObtainedBy} est le premier à porter {itemName}.",
                        record.firstObtainedBy, record.holderId, first, announce);

                // Un nouveau porteur (un duel perdu, un objet ramassé au sol...).
                if (record.onGround || string.IsNullOrEmpty(record.holderId) || record.holderName == record.firstObtainedBy) continue;
                string holder = $"porteur:{record.itemId}:{record.holderId}";
                if (!WorldState.HasChronicle(holder))
                    Add(ChronicleKind.Legendary, $"{itemName} est désormais entre les mains de {record.holderName}.",
                        record.holderName, record.holderId, holder, announce);
            }
        }

        // Le Livre ne connaît que des noms pour les vieux exploits : on retrouve l'id du joueur local si c'est lui.
        private static string IdOfName(string playerName)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null || PlayerIdentity.NameOf(p) != playerName) return "";
            return NPCAgent.PlayerIdOf(p.transform) ?? "";
        }

        public static string ItemName(string itemId)
        {
            ItemData item = ContentRegistry.GetItem(itemId);
            return item != null ? item.displayName : itemId;
        }

        /// <summary>Combien de pages de ce genre parlent de ce joueur.</summary>
        public static int CountFor(string playerId, ChronicleKind kind)
        {
            if (string.IsNullOrEmpty(playerId)) return 0;
            int count = 0;
            foreach (var e in WorldState.Chronicle)
                if (e.kind == (int)kind && e.whoId == playerId) count++;
            return count;
        }

        /// <summary>Le nom du genre de page (affiché dans le Livre).</summary>
        public static string KindName(int kind)
        {
            switch ((ChronicleKind)kind)
            {
                case ChronicleKind.Monster: return "Exploit";
                case ChronicleKind.Legendary: return "Légende";
                case ChronicleKind.Rescue: return "Sauvetage";
                case ChronicleKind.Battue: return "Battue";
                case ChronicleKind.Trip: return "Route";
                case ChronicleKind.Clan: return "Clan";
                case ChronicleKind.Festival: return "Fête";
                case ChronicleKind.Duel: return "Duel";
                case ChronicleKind.Bestiary: return "Bestiaire";
                case ChronicleKind.Raid: return "Lune rouge";
                default: return "Village";
            }
        }

        /// <summary>Couleur (texte riche) du genre de page.</summary>
        public static string KindColor(int kind)
        {
            switch ((ChronicleKind)kind)
            {
                case ChronicleKind.Monster: return "#ff8a5a";
                case ChronicleKind.Legendary: return "#c58aff";
                case ChronicleKind.Rescue: return "#8aff8a";
                case ChronicleKind.Battue: return "#ffb060";
                case ChronicleKind.Trip: return "#ff9a6a";
                case ChronicleKind.Clan: return "#7ac8ff";
                case ChronicleKind.Festival: return "#ffd54a";
                case ChronicleKind.Duel: return "#e0e0e0";
                case ChronicleKind.Bestiary: return "#d9c7a0";
                case ChronicleKind.Raid: return "#ff6a6a";
                default: return "#bbbbbb";
            }
        }
    }
}
