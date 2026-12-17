using System;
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

        /// <summary>Ouvert / refermé (pour une future animation du couvercle et un son).</summary>
        public event Action OnOpened;
        public event Action OnClosed;
        public bool IsOpen { get; private set; }

        public string Prompt => $"Ouvrir : {chestName}";
        public bool CanInteract => true;

        private void Awake()
        {
            Storage = GetComponent<Inventory>();
        }

        public void Interact(PlayerInteractor player)
        {
            CharacterActions.Trigger(player, ActionType.OpenChest, gameObject);
            if (GameHUD.Instance != null) GameHUD.Instance.OpenChest(this);
        }

        // Appelés par GameHUD quand l'écran du coffre s'ouvre / se ferme.
        public void NotifyOpened()
        {
            if (IsOpen) return;
            IsOpen = true;
            OnOpened?.Invoke();
        }

        public void NotifyClosed()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OnClosed?.Invoke();
        }
    }
}
