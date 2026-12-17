using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Point d'eau (puits, étang, rivière) : [E] pour boire.
    /// À placer sur un objet avec un collider (un collider "Is Trigger" suffit).
    /// </summary>
    public class WaterSource : MonoBehaviour, IInteractable
    {
        public string sourceName = "Puits";
        [Tooltip("Soif rendue à chaque gorgée.")]
        public float thirstPerDrink = 35f;

        public string Prompt => $"Boire ({sourceName})";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            var survival = player.GetComponent<SurvivalStats>();
            if (survival == null) return;

            if (!survival.NeedsWater)
            {
                MessageLog.Add("Vous n'avez pas soif.");
                return;
            }
            survival.Eat(0f, thirstPerDrink);
            CharacterActions.Trigger(player, ActionType.Drink, gameObject);
            MessageLog.Add($"Vous buvez une gorgée d'eau fraîche. (+{thirstPerDrink:0} soif)", MessageLog.Good);
        }
    }
}
