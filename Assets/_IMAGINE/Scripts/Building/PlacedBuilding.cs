using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Étiquette posée automatiquement sur chaque bâtiment construit PAR LE JOUEUR.
    /// Elle permet au système de sauvegarde de savoir quoi enregistrer
    /// (les bâtiments du village, eux, font partie de la carte et ne sont pas sauvegardés).
    /// </summary>
    public class PlacedBuilding : MonoBehaviour
    {
        public BuildingData data;
    }
}
