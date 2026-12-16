using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Coffre de stockage (phase 4) : un Inventory posé dans le monde.
    /// [E] ouvre l'écran coffre : cliquer sur une case la transfère de l'autre côté.
    /// Son contenu est enregistré dans la sauvegarde (via PlacedBuilding).
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class StorageChest : MonoBehaviour, IInteractable
    {
        public string chestName = "Coffre";

        public Inventory Storage { get; private set; }

        public string Prompt => $"Ouvrir : {chestName}";
        public bool CanInteract => true;

        private void Awake()
        {
            Storage = GetComponent<Inventory>();
        }

        public void Interact(PlayerInteractor player)
        {
            if (GameHUD.Instance != null) GameHUD.Instance.OpenChest(this);
        }
    }
}
