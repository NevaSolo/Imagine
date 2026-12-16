using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Identité du joueur : un identifiant unique et un nom.
    /// Sert à savoir QUI possède un objet unique et QUI a vaincu un monstre unique.
    ///
    /// Pour l'instant l'id est créé une fois et gardé sur ce PC (PlayerPrefs).
    /// 🌐 En multijoueur, c'est le serveur qui donnera l'id (celui du compte du joueur).
    /// </summary>
    public class PlayerIdentity : MonoBehaviour
    {
        private const string PrefsKey = "imagine_player_id";

        public string playerName = "Aventurier";

        public string PlayerId
        {
            get
            {
                if (string.IsNullOrEmpty(playerId)) playerId = LoadOrCreateId();
                return playerId;
            }
        }

        private string playerId;

        private static string LoadOrCreateId()
        {
            string id = PlayerPrefs.GetString(PrefsKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PrefsKey, id);
                PlayerPrefs.Save();
            }
            return id;
        }

        /// <summary>Nom à afficher pour n'importe quel objet (joueur ou non).</summary>
        public static string NameOf(GameObject go)
        {
            if (go == null) return "un inconnu";
            var identity = go.GetComponent<PlayerIdentity>();
            return identity != null ? identity.playerName : go.name;
        }
    }
}
