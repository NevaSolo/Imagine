using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le modèle visible du joueur. Rebuild() le reconstruit (écran de création, changement d'apparence)
    /// et rebranche ce qui en dépend : l'animation et l'objet tenu en main.
    ///
    /// Plus tard, avec de vrais modèles 3D : Rebuild instanciera le prefab de la race
    /// au lieu des formes simples de ModelFactory.
    /// </summary>
    public class PlayerAppearance : MonoBehaviour
    {
        public HumanoidRig Rig { get; private set; }

        public HumanoidRig Rebuild(HumanoidLook look)
        {
            if (Rig != null)
            {
                Rig.gameObject.SetActive(false); // caché tout de suite, détruit en fin d'image
                Destroy(Rig.gameObject);
            }

            Rig = ModelFactory.BuildHumanoid(transform, look);
            Rig.gameObject.AddComponent<HumanoidAnimator>();
            Visuals.SetLayerRecursive(Rig.gameObject, gameObject.layer); // même couche que le joueur

            var held = GetComponent<HeldItemVisual>();
            if (held != null) held.SetRig(Rig);
            return Rig;
        }

        /// <summary>
        /// Applique un profil complet au joueur : pseudo, race (instinct) et apparence.
        /// Utilisé au lancement (profil existant) et à la fin de l'écran de création.
        /// </summary>
        public static void ApplyProfile(GameObject player, PlayerProfile profile)
        {
            if (player == null || profile == null) return;
            RaceData race = profile.Race;

            var identity = player.GetComponent<PlayerIdentity>();
            if (identity != null) identity.playerName = profile.playerName;

            var playerRace = player.GetComponent<PlayerRace>();
            if (playerRace == null) playerRace = player.AddComponent<PlayerRace>();
            playerRace.Apply(race);

            var appearance = player.GetComponent<PlayerAppearance>();
            if (appearance == null) appearance = player.AddComponent<PlayerAppearance>();
            appearance.Rebuild(profile.appearance.ToLook(race));
        }
    }
}
