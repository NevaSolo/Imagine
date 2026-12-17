using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Un objet posé au sol que le joueur peut ramasser avec [E].
    /// Sert pour les branches/pierres de départ, le butin des monstres et les objets jetés.
    /// </summary>
    public class WorldItem : MonoBehaviour, IInteractable
    {
        public ItemData item;
        public int amount = 1;
        [Tooltip("Usure de l'objet (-1 = neuf). Conservée quand on jette puis ramasse un outil.")]
        public int durability = -1;

        private Vector3 basePosition;

        public string Prompt => item ? $"Ramasser {item.displayName} x{amount}" : "";
        public bool CanInteract => item != null && amount > 0;

        private void Start()
        {
            basePosition = transform.position;
        }

        private void Update()
        {
            // Petite animation pour repérer l'objet facilement.
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.05f);
        }

        public void Interact(PlayerInteractor player)
        {
            int left = player.Inventory.Add(item, amount, durability);
            int taken = amount - left;

            if (taken > 0)
            {
                MessageLog.Add($"+{taken} {item.displayName}", MessageLog.Good);
                CharacterActions.Trigger(player, ActionType.Pickup, gameObject, item);
            }

            amount = left;
            if (amount <= 0) Destroy(gameObject);
            else MessageLog.Add("Inventaire plein !", MessageLog.Bad);
        }

        /// <summary>Crée un objet au sol (avec son modèle simple, voir ModelFactory) à la position donnée.</summary>
        public static WorldItem Spawn(ItemData item, int amount, Vector3 position, int durability = -1)
        {
            if (item == null || amount <= 0) return null;

            var go = new GameObject($"Objet au sol - {item.displayName}");
            go.transform.position = position;
            if (item.isUnique) go.transform.localScale = Vector3.one * 1.5f; // les objets uniques se voient de loin

            GameObject model = ModelFactory.BuildItem(item, go.transform);
            if (ModelFactory.IsHandHeld(ModelFactory.ResolveShape(item)))
                model.transform.localRotation = Quaternion.Euler(0f, 0f, 65f); // outils et armes posés en biais

            // On centre le modèle sur l'objet, puis on le pose au-dessus du sol.
            Bounds bounds = ModelFactory.WorldBounds(go);
            model.transform.position -= bounds.center - go.transform.position;
            go.transform.position = new Vector3(position.x, Mathf.Max(position.y, bounds.extents.y + 0.05f), position.z);

            // Trigger : le joueur ne bute pas dessus, mais l'interacteur le détecte.
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            float scale = go.transform.localScale.x;
            trigger.size = Vector3.Max(bounds.size, Vector3.one * 0.5f) / scale;

            if (item.isUnique)
            {
                // Une lueur de la couleur de l'objet : on le repère même la nuit.
                var glow = new GameObject("Lueur");
                glow.transform.SetParent(go.transform, false);
                HdrpLighting.AddPointLight(glow, item.worldColor, 4f, 300f); // lumens (HDRP)
            }

            var worldItem = go.AddComponent<WorldItem>();
            worldItem.item = item;
            worldItem.amount = amount;
            worldItem.durability = durability;
            return worldItem;
        }
    }
}
