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

            if (taken > 0) MessageLog.Add($"+{taken} {item.displayName}", MessageLog.Good);

            amount = left;
            if (amount <= 0) Destroy(gameObject);
            else MessageLog.Add("Inventaire plein !", MessageLog.Bad);
        }

        /// <summary>Crée un objet au sol (petit cube coloré) à la position donnée.</summary>
        public static WorldItem Spawn(ItemData item, int amount, Vector3 position, int durability = -1)
        {
            if (item == null || amount <= 0) return null;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Objet au sol - {item.displayName}";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * (item.isUnique ? 0.6f : 0.35f); // les objets uniques se voient de loin
            Visuals.SetColor(go.GetComponent<Renderer>(), item.worldColor);

            // Trigger : le joueur ne bute pas dessus, mais l'interacteur le détecte.
            go.GetComponent<Collider>().isTrigger = true;

            var worldItem = go.AddComponent<WorldItem>();
            worldItem.item = item;
            worldItem.amount = amount;
            worldItem.durability = durability;
            return worldItem;
        }
    }
}
