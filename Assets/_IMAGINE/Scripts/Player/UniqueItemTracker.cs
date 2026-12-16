using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Surveille l'inventaire du joueur pour les OBJETS UNIQUES :
    ///   - quand un objet unique y entre, le joueur en devient le propriétaire officiel (WorldState) ;
    ///   - si un objet unique appartient officiellement à QUELQU'UN D'AUTRE, il est retiré (anti-duplication).
    ///
    /// Placer un objet unique dans SON coffre ne change pas le propriétaire.
    /// </summary>
    [RequireComponent(typeof(Inventory), typeof(PlayerIdentity))]
    public class UniqueItemTracker : MonoBehaviour
    {
        /// <summary>Mis à true pendant un chargement de sauvegarde (la vérification se fait après).</summary>
        public static bool Suspended;

        private Inventory inventory;
        private PlayerIdentity identity;
        private bool checking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Suspended = false;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
            identity = GetComponent<PlayerIdentity>();
            inventory.OnChanged += Check;
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.OnChanged -= Check;
        }

        private void Check()
        {
            if (Suspended || checking) return;
            checking = true;

            var illegal = new List<int>();
            var slots = inventory.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.IsEmpty || !slot.item.isUnique) continue;

                if (WorldState.CanClaim(slot.item.id, identity.PlayerId))
                {
                    if (WorldState.Claim(slot.item.id, identity.PlayerId, identity.playerName))
                        MessageLog.Add($"★ {identity.playerName} obtient « {slot.item.displayName} », un objet UNIQUE au monde !",
                                       UniqueColors.Gold);
                }
                else
                {
                    illegal.Add(i);
                }
            }

            foreach (int index in illegal)
            {
                var removed = inventory.TakeSlot(index);
                if (removed != null)
                    MessageLog.Add($"« {removed.item.displayName} » appartient déjà à quelqu'un d'autre : il disparaît.", MessageLog.Bad);
            }
            checking = false;
        }

        /// <summary>
        /// Retire d'un inventaire (joueur ou coffre) les objets uniques dont ce joueur n'est pas
        /// le propriétaire officiel. Utilisé après le chargement d'une sauvegarde.
        /// </summary>
        public static void PurgeNotOwned(Inventory inv, string playerId)
        {
            if (inv == null) return;
            var slots = inv.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.IsEmpty || !slot.item.isUnique) continue;
                if (WorldState.IsLegitimateHolder(slot.item.id, playerId)) continue;

                string name = slot.item.displayName;
                inv.TakeSlot(i);
                Debug.LogWarning($"[IMAGINE] Objet unique « {name} » retiré : ce joueur n'en est pas le propriétaire officiel.");
            }
        }
    }

    public static class UniqueColors
    {
        public static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        public const string GoldHex = "#ffcc33";
    }
}
