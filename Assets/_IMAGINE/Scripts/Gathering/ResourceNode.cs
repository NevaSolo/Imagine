using System;
using System.Collections;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Source de ressources : arbre, rocher, filon de minerai...
    /// Le joueur la frappe (clic gauche) ; elle donne des ressources puis s'épuise
    /// et repousse après un certain temps.
    ///
    /// Règles de progression :
    ///  - allowBareHands = true  → on peut récolter à mains nues (1 ressource par coup) ;
    ///  - avec le bon outil      → beaucoup plus de ressources ;
    ///  - requiredTier > 0       → outil obligatoire d'au moins ce niveau (ex : minerai de fer).
    /// </summary>
    public class ResourceNode : MonoBehaviour
    {
        public string displayName = "Arbre";
        public ItemData resource;

        [Header("Rendement")]
        [Min(1)] public int minPerHit = 2;
        [Min(1)] public int maxPerHit = 3;
        [Min(1)] public int hitsToDeplete = 6;

        [Header("Outil")]
        public ToolType bestTool = ToolType.Axe;
        [Tooltip("0 = pas de niveau minimum. 1 = outil en pierre minimum, 2 = fer...")]
        [Min(0)] public int requiredTier = 0;
        public bool allowBareHands = true;

        [Header("Repousse")]
        public float respawnTime = 60f;

        [Header("Animation")]
        [Tooltip("Délai (s) avant que la ressource épuisée disparaisse : laisse le temps à une animation " +
                 "(arbre qui tombe, rocher qui éclate). 0 = disparaît tout de suite.")]
        [Min(0)] public float depleteDelay = 0f;

        /// <summary>Frappée avec succès / épuisée / repoussée (pour les futures animations et effets).</summary>
        public event Action<ResourceNode> OnHitEvent;
        public event Action<ResourceNode> OnDepleted;
        public event Action<ResourceNode> OnRespawned;

        private int hitsLeft;
        private Renderer[] renderers;
        private Collider[] colliders;
        private Vector3 baseScale;

        public bool IsDepleted => hitsLeft <= 0;

        // Start (et pas Awake) : quand la ressource est créée par code, ses réglages
        // sont modifiés juste APRÈS AddComponent ; Start s'exécute après ces réglages.
        private void Start()
        {
            hitsLeft = hitsToDeplete;
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            baseScale = transform.localScale;
        }

        /// <summary>Texte d'aide affiché quand le joueur est à côté.</summary>
        public string HintText
        {
            get
            {
                if (bestTool == ToolType.None) return displayName;
                string tool = ItemData.ToolName(bestTool);
                if (requiredTier > 0) return $"{displayName} (nécessite une {tool} niv. {requiredTier}+)";
                return $"{displayName} (une {tool} est plus efficace)";
            }
        }

        /// <summary>Frappe la ressource. Retourne true si la récolte a eu lieu (l'outil s'use alors).</summary>
        public bool Hit(PlayerEquipment equipment, Inventory inventory)
        {
            if (IsDepleted) return false;

            int minTier = Mathf.Max(1, requiredTier);
            bool rightTool = equipment.CurrentTool == bestTool && equipment.CurrentToolTier >= minTier;

            if (!rightTool && (requiredTier > 0 || !allowBareHands))
            {
                MessageLog.Add($"Il faut une {ItemData.ToolName(bestTool)} de niveau {minTier} ou plus pour : {displayName}",
                               MessageLog.Warning);
                return false;
            }

            // Bon outil : rendement normal + bonus selon le niveau. Sinon : 1 seule ressource.
            int amount = rightTool
                ? UnityEngine.Random.Range(minPerHit, maxPerHit + 1) + (equipment.CurrentToolTier - minTier)
                : 1;

            // Instinct de race : les Elfes récoltent plus de bois, les Nains plus de pierre.
            RaceInstinct race = PlayerRace.Of(inventory);
            float yieldMult = bestTool == ToolType.Axe ? race.woodYield : bestTool == ToolType.Pickaxe ? race.stoneYield : 1f;
            amount = RaceInstinct.Scale(amount, yieldMult);

            int left = inventory.Add(resource, amount);
            if (amount - left > 0) MessageLog.Add($"+{amount - left} {resource.displayName}", MessageLog.Good);
            if (left > 0) MessageLog.Add("Inventaire plein !", MessageLog.Bad);

            hitsLeft--;
            StartCoroutine(HitShake());
            OnHitEvent?.Invoke(this);
            if (IsDepleted) StartCoroutine(RespawnRoutine());
            return true;
        }

        private IEnumerator HitShake()
        {
            // Petit effet "boing" pour sentir l'impact (à remplacer plus tard par particules + son).
            transform.localScale = baseScale * 0.92f;
            yield return new WaitForSeconds(0.08f);
            transform.localScale = baseScale;
        }

        private IEnumerator RespawnRoutine()
        {
            OnDepleted?.Invoke(this);

            // On ne peut plus la frapper tout de suite, mais elle reste visible pendant l'animation.
            SetCollidersEnabled(false);
            if (depleteDelay > 0f) yield return new WaitForSeconds(depleteDelay);
            SetRenderersEnabled(false);

            yield return new WaitForSeconds(respawnTime);
            hitsLeft = hitsToDeplete;
            SetRenderersEnabled(true);
            SetCollidersEnabled(true);
            OnRespawned?.Invoke(this);
        }

        private void SetRenderersEnabled(bool visible)
        {
            foreach (var r in renderers) if (r != null) r.enabled = visible;
        }

        private void SetCollidersEnabled(bool enabled)
        {
            foreach (var c in colliders) if (c != null) c.enabled = enabled;
        }
    }
}
