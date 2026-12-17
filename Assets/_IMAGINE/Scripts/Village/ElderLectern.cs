using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le pupitre devant la maison de l'Ancien, avec le LIVRE DU VILLAGE posé dessus.
    /// [E] ouvre le Livre (chroniques, légendes, réputation, clans, duels), même quand l'Ancien n'est pas là ;
    /// seuls les services qui demandent l'Ancien en personne (fonder un clan, arbitrer un duel,
    /// écouter une légende) attendent son retour.
    /// </summary>
    public class ElderLectern : MonoBehaviour, IInteractable
    {
        public string bookName = "Livre du village";
        public ElderBrain elder;

        public string ElderName => elder != null ? elder.npcName : "l'Ancien";

        /// <summary>L'Ancien est là, éveillé, disponible pour ses services.</summary>
        public bool ElderPresent => elder != null && elder.ServiceOpen;

        public string ElderAbsentReason => elder != null ? elder.ClosedReason : "personne ne tient le Livre";

        public string Prompt => $"Lire le {bookName}" + (ElderPresent ? $" (avec {ElderName})" : "");
        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            CharacterActions.Trigger(player, ActionType.Read, gameObject);
            if (elder != null && elder.ServiceOpen && NPCAgent.FlatDistance(elder.transform.position, transform.position) < 8f)
                elder.OnVisitor(player);
            if (GameHUD.Instance != null) GameHUD.Instance.OpenElder(this);
        }
    }
}
