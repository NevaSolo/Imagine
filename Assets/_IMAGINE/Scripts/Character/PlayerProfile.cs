using System;
using System.IO;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le PROFIL du joueur : son personnage tel qu'il l'a créé (pseudo, race, apparence).
    /// Enregistré à part de la partie (imagine_profile.json) : supprimer sa sauvegarde
    /// ne supprime pas son personnage.
    ///
    /// Le pseudo et la race sont DÉFINITIFS une fois le personnage créé.
    /// 🌐 En multijoueur, ce profil sera stocké sur le serveur (lié au compte du joueur).
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public int version = 1;
        public string playerName = "";
        public string raceId = "humain";
        public CharacterAppearance appearance = new CharacterAppearance();
        public string createdAt = "";

        public RaceData Race => RaceCatalog.Find(raceId) ?? RaceCatalog.Default;
    }

    /// <summary>Lecture / écriture du profil sur le disque.</summary>
    public static class ProfileStore
    {
        public const string FileName = "imagine_profile.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists => File.Exists(FilePath);

        /// <summary>Charge le profil. Retourne null s'il n'existe pas ou s'il est illisible.</summary>
        public static PlayerProfile Load()
        {
            if (!Exists) return null;
            try
            {
                var profile = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(FilePath));
                if (profile == null || string.IsNullOrEmpty(profile.playerName)) return null;
                if (profile.appearance == null) profile.appearance = new CharacterAppearance();
                return profile;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IMAGINE] Profil illisible ({e.Message}) : un nouveau personnage sera créé.");
                return null;
            }
        }

        public static void Save(PlayerProfile profile)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(profile, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[IMAGINE] Impossible d'enregistrer le profil : {e.Message}");
            }
        }

        public static void Delete()
        {
            if (Exists) File.Delete(FilePath);
        }
    }
}
