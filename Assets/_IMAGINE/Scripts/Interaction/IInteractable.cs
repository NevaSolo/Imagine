namespace Imagine
{
    /// <summary>
    /// Tout ce avec quoi le joueur peut interagir avec la touche [E] :
    /// objet au sol, établi, marchand, (plus tard : coffre, porte, PNJ de quête...).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Texte affiché à l'écran, ex : "Ramasser Bois x1".</summary>
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerInteractor player);
    }
}
