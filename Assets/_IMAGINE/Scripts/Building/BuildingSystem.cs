using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Mode construction, façon jeu de survie :
    ///   [B] entrer/sortir   [1..9] choisir   [R] tourner   [Clic gauche] placer   [Clic droit] annuler
    /// Un "fantôme" suit le centre de l'écran : vert = possible, rouge = impossible.
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class BuildingSystem : MonoBehaviour
    {
        public List<BuildingData> buildings = new List<BuildingData>();
        public float maxDistance = 8f;
        public float gridSize = 1f;
        public KeyCode toggleKey = KeyCode.B;
        public KeyCode rotateKey = KeyCode.R;

        public bool IsBuilding { get; private set; }
        public int SelectedIndex { get; private set; }
        public BuildingData Selected => buildings.Count > 0 ? buildings[SelectedIndex] : null;
        public bool CanPlaceHere { get; private set; }
        public string Status { get; private set; } = "";

        private static readonly Color GhostOk = new Color(0.3f, 1f, 0.3f);
        private static readonly Color GhostBad = new Color(1f, 0.25f, 0.25f);

        private Inventory inventory;
        private Camera cam;
        private GameObject ghost;
        private Renderer[] ghostRenderers;
        private float rotationY;
        private Transform placedRoot;

        /// <summary>Parent de toutes les constructions du joueur (créé à la première utilisation).</summary>
        private Transform PlacedRoot
        {
            get
            {
                if (placedRoot == null) placedRoot = new GameObject("Constructions des joueurs").transform;
                return placedRoot;
            }
        }

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
        }

        private void Start()
        {
            cam = Camera.main;
        }

        private void Update()
        {
            if (UIState.MenuOpen) return;

            if (Input.GetKeyDown(toggleKey))
            {
                // B : le catalogue « Construction » (UI Toolkit) ; on y choisit, puis on place. B en plaçant : on arrête.
                if (!IsBuilding && UI.ImagineUI.Instance != null) UI.ImagineUI.Instance.OpenBuild();
                else SetBuilding(!IsBuilding);
            }
            if (!IsBuilding) return;

            for (int i = 0; i < buildings.Count && i < 9; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) Select(i);

            if (Input.GetKeyDown(rotateKey)) rotationY = (rotationY + 90f) % 360f;

            UpdateGhost();

            if (Input.GetMouseButtonDown(0))
            {
                if (CanPlaceHere) Place();
                else MessageLog.Add($"Impossible de construire : {Status}", MessageLog.Warning);
            }
            if (Input.GetMouseButtonDown(1)) SetBuilding(false);
        }

        public void SetBuilding(bool on)
        {
            IsBuilding = on && buildings.Count > 0;
            if (IsBuilding)
            {
                CreateGhost();
                MessageLog.Add("Mode construction activé.");
            }
            else
            {
                DestroyGhost();
            }
        }

        public void Select(int index)
        {
            SelectedIndex = Mathf.Clamp(index, 0, buildings.Count - 1);
            CreateGhost();
        }

        private void CreateGhost()
        {
            DestroyGhost();
            BuildingData data = Selected;
            if (data == null || data.prefab == null) return;

            ghost = Instantiate(data.prefab);
            ghost.name = "Fantôme de construction";

            // Le fantôme ne doit rien faire : pas de collisions, pas de scripts actifs.
            foreach (var col in ghost.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (var behaviour in ghost.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            foreach (var light in ghost.GetComponentsInChildren<Light>(true)) light.enabled = false;

            ghost.SetActive(true);
            ghostRenderers = ghost.GetComponentsInChildren<Renderer>(true);
        }

        private void DestroyGhost()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            CanPlaceHere = false;
        }

        private void UpdateGhost()
        {
            if (ghost == null || cam == null) return;
            BuildingData data = Selected;

            // On vise avec le centre de l'écran.
            Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f));
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance + 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ghost.SetActive(false);
                CanPlaceHere = false;
                Status = "visez le sol";
                return;
            }

            Vector3 position = hit.point;
            if (data.snapToGrid)
            {
                position.x = Mathf.Round(position.x / gridSize) * gridSize;
                position.z = Mathf.Round(position.z / gridSize) * gridSize;
            }
            Quaternion rotation = Quaternion.Euler(0f, rotationY, 0f);

            ghost.SetActive(true);
            ghost.transform.SetPositionAndRotation(position, rotation);

            // Vérifications : distance, place libre, ressources.
            bool inRange = Vector3.Distance(transform.position, position) <= maxDistance;
            Vector3 boxCenter = position + rotation * (Vector3.up * (data.size.y * 0.5f + 0.05f));
            bool free = !Physics.CheckBox(boxCenter, data.size * 0.475f, rotation, ~0, QueryTriggerInteraction.Ignore);
            bool affordable = CanAfford(data);

            CanPlaceHere = inRange && free && affordable;
            Status = !inRange ? "trop loin" : !free ? "pas assez de place" : !affordable ? "ressources manquantes" : "OK";

            Color tint = CanPlaceHere ? GhostOk : GhostBad;
            foreach (var r in ghostRenderers) Visuals.SetColor(r, tint);
        }

        private bool CanAfford(BuildingData data)
        {
            foreach (var c in data.cost)
                if (!inventory.Has(c.item, CostOf(c))) return false;
            return true;
        }

        /// <summary>Coût affiché dans l'interface (avec l'instinct de race).</summary>
        public string CostText(BuildingData data)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var c in data.cost)
                if (c.item != null) parts.Add($"{CostOf(c)} {c.item.displayName}");
            return string.Join(", ", parts);
        }

        /// <summary>Quantité réellement demandée (instinct de race : les Humains construisent moins cher).</summary>
        public int CostOf(ItemAmount c) => Mathf.Max(1, Mathf.RoundToInt(c.amount * PlayerRace.Of(this).buildCost));

        private void Place()
        {
            BuildingData data = Selected;
            foreach (var c in data.cost) inventory.Remove(c.item, CostOf(c));

            GameObject placed = SpawnPlayerBuilding(data, ghost.transform.position, ghost.transform.rotation);
            MessageLog.Add($"Construit : {data.displayName}", MessageLog.Good);
            CharacterActions.Trigger(this, ActionType.Build, placed);
        }

        /// <summary>
        /// Crée une construction du joueur (étiquetée PlacedBuilding pour être sauvegardée).
        /// Utilisé lors de la pose ET lors du chargement d'une sauvegarde.
        /// </summary>
        public GameObject SpawnPlayerBuilding(BuildingData data, Vector3 position, Quaternion rotation)
        {
            GameObject go = Spawn(data, position, rotation, PlacedRoot);
            go.AddComponent<PlacedBuilding>().data = data;
            return go;
        }

        /// <summary>Supprime toutes les constructions du joueur (avant de charger une sauvegarde).</summary>
        public void ClearPlayerBuildings()
        {
            foreach (Transform child in PlacedRoot) Destroy(child.gameObject);
        }

        /// <summary>Crée un bâtiment (utilisé aussi par le générateur de scène pour le village).</summary>
        public static GameObject Spawn(BuildingData data, Vector3 position, Quaternion rotation, Transform parent)
        {
            GameObject go = Instantiate(data.prefab, position, rotation, parent);
            go.name = data.displayName;
            go.SetActive(true);
            return go;
        }
    }
}
