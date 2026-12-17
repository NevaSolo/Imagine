using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Affiche l'équipement sur le personnage :
    ///   - le modèle de l'objet en main (hache, épée...) dans la main droite ;
    ///   - les pièces d'armure, de la couleur de l'armure équipée.
    /// Le mouvement du coup est géré par HumanoidAnimator.
    /// </summary>
    public class HeldItemVisual : MonoBehaviour
    {
        public PlayerEquipment equipment;
        public HumanoidRig rig;

        private ItemData shownItem;
        private GameObject shownModel;
        private Renderer[] armorRenderers;

        private void Start()
        {
            if (rig != null && rig.armor != null) armorRenderers = rig.armor.GetComponentsInChildren<Renderer>(true);
            if (equipment != null) equipment.OnChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (equipment != null) equipment.OnChanged -= Refresh;
        }

        /// <summary>Le modèle du personnage a été reconstruit (PlayerAppearance) : on y raccroche l'équipement.</summary>
        public void SetRig(HumanoidRig newRig)
        {
            rig = newRig;
            if (shownModel != null) Destroy(shownModel);
            shownModel = null;
            shownItem = null;
            armorRenderers = rig != null && rig.armor != null ? rig.armor.GetComponentsInChildren<Renderer>(true) : null;
            Refresh();
        }

        private void Refresh()
        {
            if (rig == null || equipment == null) return;

            // Objet en main : on reconstruit le modèle seulement s'il a changé.
            ItemData item = equipment.MainHand;
            if (item != shownItem)
            {
                if (shownModel != null) Destroy(shownModel);
                shownModel = null;
                shownItem = item;
                if (item != null && rig.handSocket != null)
                {
                    shownModel = ModelFactory.BuildItem(item, rig.handSocket);
                    Visuals.SetLayerRecursive(shownModel, gameObject.layer); // même couche que le joueur
                }
            }

            // Armure
            if (rig.armor != null)
            {
                ItemData armor = equipment.Armor;
                rig.armor.gameObject.SetActive(armor != null);
                if (armor != null && armorRenderers != null)
                    foreach (var r in armorRenderers) Visuals.SetColor(r, armor.worldColor);
            }
        }
    }
}
