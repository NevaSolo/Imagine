using System;
using System.Collections;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Buisson de baies : [E] pour cueillir. Les baies repoussent après un moment.
    /// Les "fruits" visibles sont les objets listés dans berryVisuals (cachés une fois cueillis).
    /// </summary>
    public class BerryBush : MonoBehaviour, IInteractable
    {
        public ItemData berry;
        public int minAmount = 2;
        public int maxAmount = 4;
        public float regrowTime = 90f;
        public GameObject[] berryVisuals;

        private bool ready = true;

        /// <summary>Baies cueillies / repoussées (pour une future animation du buisson).</summary>
        public event Action OnPicked;
        public event Action OnRegrown;

        public string Prompt => "Cueillir des baies";
        public bool CanInteract => ready && berry != null;

        public void Interact(PlayerInteractor player)
        {
            int amount = UnityEngine.Random.Range(minAmount, maxAmount + 1);
            amount = RaceInstinct.Scale(amount, PlayerRace.Of(player).berryYield);
            int left = player.Inventory.Add(berry, amount);
            if (amount - left > 0) MessageLog.Add($"+{amount - left} {berry.displayName}", MessageLog.Good);
            if (left > 0) MessageLog.Add("Inventaire plein !", MessageLog.Bad);
            CharacterActions.Trigger(player, ActionType.Harvest, gameObject, berry);
            StartCoroutine(Regrow());
        }

        private IEnumerator Regrow()
        {
            SetBerries(false);
            OnPicked?.Invoke();
            yield return new WaitForSeconds(regrowTime);
            SetBerries(true);
            OnRegrown?.Invoke();
        }

        private void SetBerries(bool visible)
        {
            ready = visible;
            if (berryVisuals == null) return;
            foreach (var b in berryVisuals)
                if (b != null) b.SetActive(visible);
        }
    }
}
