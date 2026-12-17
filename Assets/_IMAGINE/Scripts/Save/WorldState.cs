using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Imagine
{
    [Serializable]
    public class UniqueItemRecord
    {
        public string itemId;
        public string holderId;        // id du joueur qui le possède (inventaire ou coffres)
        public string holderName;
        public bool onGround;          // tombé au sol (inventaire plein au moment du butin)
        public Vector3 groundPosition;
        public string firstObtainedBy; // nom du premier joueur à l'avoir obtenu (pour l'histoire)
        public string firstObtainedAt;
    }

    [Serializable]
    public class DefeatedMonsterRecord
    {
        public string monsterId;
        public string defeatedBy;
        public string defeatedAt;
        public string monsterTitle;    // nom affiché (les PNJ en parlent)
    }

    /// <summary>Une page du Livre du village (voir VillageChronicle).</summary>
    [Serializable]
    public class ChronicleEntry
    {
        public string key;             // évite d'écrire deux fois le même événement (« monstre:fenrir »)
        public int kind;               // ChronicleKind
        public int day;                // jour de jeu
        public string text;
        public string who;             // nom du joueur concerné (vide = le village)
        public string whoId;
    }

    /// <summary>Un clan enregistré auprès de l'Ancien (voir ClanRegistry).</summary>
    [Serializable]
    public class ClanRecord
    {
        public string id;
        public string name;
        public string motto;
        public Color banner = Color.white;
        public string founderId;
        public string founderName;
        public int foundedDay;
        public string foundedAt;
        public List<string> memberIds = new List<string>();
        public List<string> memberNames = new List<string>();
    }

    /// <summary>Un compteur partagé par tout le monde (« piste:grondefer » = sangliers abattus).</summary>
    [Serializable]
    public class CounterRecord
    {
        public string key;
        public int value;
    }

    [Serializable]
    public class WorldStateData
    {
        public int version = 1;
        public List<DefeatedMonsterRecord> defeatedUniqueMonsters = new List<DefeatedMonsterRecord>();
        public List<UniqueItemRecord> uniqueItems = new List<UniqueItemRecord>();
        public List<ChronicleEntry> chronicle = new List<ChronicleEntry>();
        public List<ClanRecord> clans = new List<ClanRecord>();
        public List<CounterRecord> counters = new List<CounterRecord>();
    }

    /// <summary>
    /// ÉTAT DU MONDE : ce qui est vrai pour TOUS les joueurs et ne doit jamais revenir en arrière.
    ///   - quels monstres uniques ont été vaincus (ils ne réapparaissent plus jamais) ;
    ///   - qui possède chaque objet unique (un seul exemplaire dans le monde) ;
    ///   - le Livre du village (l'histoire du monde) et les clans enregistrés.
    ///
    /// Il est enregistré dans un fichier SÉPARÉ de la sauvegarde du joueur (imagine_world.json),
    /// immédiatement à chaque changement : recharger une vieille sauvegarde de personnage
    /// ne fait pas revenir un monstre unique et ne duplique pas une arme unique.
    ///
    /// 🌐 En multijoueur, cette classe vivra UNIQUEMENT sur le serveur (dans une base de données) :
    /// c'est le serveur qui garantit qu'une arme unique n'appartient qu'à un seul joueur.
    /// </summary>
    public static class WorldState
    {
        public const string FileName = "imagine_world.json";
        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private static WorldStateData data;

        private static WorldStateData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => data = null; // relu depuis le disque au prochain accès

        // ------------------------------------------------------------------ Monstres uniques

        public static bool IsMonsterDefeated(string monsterId) =>
            Data.defeatedUniqueMonsters.Exists(m => m.monsterId == monsterId);

        /// <summary>Tous les monstres uniques vaincus (les PNJ commentent les exploits).</summary>
        public static IReadOnlyList<DefeatedMonsterRecord> DefeatedMonsters => Data.defeatedUniqueMonsters;

        public static void MarkMonsterDefeated(string monsterId, string defeatedBy, string monsterTitle = null)
        {
            if (IsMonsterDefeated(monsterId)) return;
            Data.defeatedUniqueMonsters.Add(new DefeatedMonsterRecord
            {
                monsterId = monsterId,
                defeatedBy = defeatedBy,
                defeatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                monsterTitle = monsterTitle,
            });
            Save();
        }

        public static DefeatedMonsterRecord GetDefeat(string monsterId) =>
            Data.defeatedUniqueMonsters.Find(m => m.monsterId == monsterId);

        // ------------------------------------------------------------------ Objets uniques

        /// <summary>Tous les objets uniques apparus dans le monde (le Livre du village les raconte).</summary>
        public static IReadOnlyList<UniqueItemRecord> UniqueItems => Data.uniqueItems;

        public static UniqueItemRecord GetUniqueItem(string itemId) =>
            Data.uniqueItems.Find(r => r.itemId == itemId);

        /// <summary>L'objet unique est-il déjà apparu dans le monde (possédé ou au sol) ?</summary>
        public static bool IsUniqueItemInWorld(string itemId) => GetUniqueItem(itemId) != null;

        /// <summary>Le joueur est-il le propriétaire officiel de cet objet unique ?</summary>
        public static bool IsLegitimateHolder(string itemId, string playerId)
        {
            var r = GetUniqueItem(itemId);
            return r != null && !r.onGround && r.holderId == playerId;
        }

        /// <summary>Peut-on donner cet objet à ce joueur ? (personne ne l'a, il est au sol, ou c'est déjà le sien)</summary>
        public static bool CanClaim(string itemId, string playerId)
        {
            var r = GetUniqueItem(itemId);
            return r == null || r.onGround || r.holderId == playerId;
        }

        /// <summary>Le joueur devient propriétaire de l'objet unique. Retourne true si c'est une première.</summary>
        public static bool Claim(string itemId, string playerId, string playerName)
        {
            var r = GetUniqueItem(itemId);
            bool first = r == null;
            if (first)
            {
                r = new UniqueItemRecord
                {
                    itemId = itemId,
                    firstObtainedBy = playerName,
                    firstObtainedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                };
                Data.uniqueItems.Add(r);
            }
            if (!first && !r.onGround && r.holderId == playerId) return false; // rien ne change

            r.holderId = playerId;
            r.holderName = playerName;
            r.onGround = false;
            Save();
            return first;
        }

        /// <summary>L'objet unique est tombé au sol (il réapparaîtra au même endroit au prochain lancement).</summary>
        public static void SetOnGround(string itemId, Vector3 position, string firstFinderName)
        {
            var r = GetUniqueItem(itemId);
            if (r == null)
            {
                r = new UniqueItemRecord
                {
                    itemId = itemId,
                    firstObtainedBy = firstFinderName,
                    firstObtainedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                };
                Data.uniqueItems.Add(r);
            }
            r.holderId = "";
            r.holderName = "";
            r.onGround = true;
            r.groundPosition = position;
            Save();
        }

        /// <summary>À l'ouverture du monde : remet au sol les objets uniques que personne n'a ramassés.</summary>
        public static void RespawnGroundItems()
        {
            foreach (var r in Data.uniqueItems)
            {
                if (!r.onGround) continue;
                ItemData item = ContentRegistry.GetItem(r.itemId);
                if (item != null) WorldItem.Spawn(item, 1, r.groundPosition);
            }
        }

        // ------------------------------------------------------------------ Livre du village & clans

        /// <summary>Toutes les pages du Livre du village, de la plus ancienne à la plus récente.</summary>
        public static IReadOnlyList<ChronicleEntry> Chronicle => Data.chronicle;

        public static bool HasChronicle(string key) =>
            !string.IsNullOrEmpty(key) && Data.chronicle.Exists(e => e.key == key);

        public static void AddChronicle(ChronicleEntry entry)
        {
            if (entry == null || HasChronicle(entry.key)) return;
            Data.chronicle.Add(entry);
            Save();
        }

        public static IReadOnlyList<ClanRecord> Clans => Data.clans;

        public static void AddClan(ClanRecord clan)
        {
            if (clan == null) return;
            Data.clans.Add(clan);
            Save();
        }

        public static void RemoveClan(ClanRecord clan)
        {
            if (clan != null && Data.clans.Remove(clan)) Save();
        }

        /// <summary>Après avoir modifié un clan (membre en plus ou en moins).</summary>
        public static void SaveClans() => Save();

        // ------------------------------------------------------------------ Compteurs (pistes des monstres uniques...)

        public static int GetCounter(string key)
        {
            if (Data.counters == null) Data.counters = new List<CounterRecord>();
            var c = Data.counters.Find(r => r.key == key);
            return c != null ? c.value : 0;
        }

        /// <summary>Ajoute au compteur, enregistre, et retourne la nouvelle valeur.</summary>
        public static int AddCounter(string key, int delta)
        {
            if (Data.counters == null) Data.counters = new List<CounterRecord>();
            var c = Data.counters.Find(r => r.key == key);
            if (c == null)
            {
                c = new CounterRecord { key = key };
                Data.counters.Add(c);
            }
            c.value += delta;
            Save();
            return c.value;
        }

        // ------------------------------------------------------------------ Fichier

        private static void Load()
        {
            data = new WorldStateData();
            if (!File.Exists(FilePath)) return;
            try
            {
                data = JsonUtility.FromJson<WorldStateData>(File.ReadAllText(FilePath)) ?? new WorldStateData();
            }
            catch (Exception e)
            {
                Debug.LogError("[IMAGINE] État du monde illisible : " + e);
                data = new WorldStateData();
            }
        }

        private static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogError("[IMAGINE] Échec de l'enregistrement de l'état du monde : " + e);
            }
        }

        /// <summary>Efface l'état du monde : les monstres uniques reviendront, les objets uniques seront libres.</summary>
        public static void DeleteFile()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            data = null;
        }
    }
}
