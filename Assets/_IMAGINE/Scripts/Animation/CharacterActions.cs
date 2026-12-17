using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// "Haut-parleur" des actions d'un personnage (joueur, PNJ ou monstre).
    ///
    /// Le code de jeu ANNONCE ce qui se passe :   actions.Play(ActionType.Pickup, objet)
    /// Les scripts d'animation ÉCOUTENT :         actions.OnAction += ...
    ///
    /// Ainsi le jeu ne dépend d'aucune animation : on peut changer de modèle, passer des formes
    /// simples à un vrai personnage Mixamo, ou n'avoir aucune animation, sans toucher au gameplay.
    ///
    /// Les coups reçus et la mort sont annoncés automatiquement (via Health).
    /// </summary>
    public class CharacterActions : MonoBehaviour
    {
        /// <summary>Une action qui vient d'être déclenchée.</summary>
        public struct ActionEvent
        {
            public ActionType type;
            public float startTime;
            public float duration;
            public GameObject target;   // l'objet visé (arbre, coffre, marchand...) ou null
            public ItemData item;       // l'objet concerné (nourriture, arme équipée...) ou null

            public float Elapsed => Time.time - startTime;
            public float Progress => duration > 0f ? Mathf.Clamp01(Elapsed / duration) : 1f;
            public bool IsPlaying => type != ActionType.None && Elapsed < duration;
        }

        [Tooltip("Écrit chaque action dans la Console (pratique pour vérifier les branchements).")]
        public bool logActions = false;

        /// <summary>Déclenché à chaque action. C'est ici que les animateurs se branchent.</summary>
        public event Action<ActionEvent> OnAction;

        /// <summary>La dernière action jouée (pour les animateurs qui lisent l'état à chaque image).</summary>
        public ActionEvent Current { get; private set; }

        /// <summary>Une action est-elle en cours ? (Plus tard : bloquer le déplacement pendant certaines actions.)</summary>
        public bool IsBusy => Current.IsPlaying;

        private Health health;

        private void Start()
        {
            health = GetComponent<Health>();
            if (health != null)
            {
                health.OnDamaged += HandleDamaged;
                health.OnDied += HandleDied;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
                health.OnDied -= HandleDied;
            }
        }

        private void HandleDamaged(float amount, GameObject source)
        {
            if (!health.IsDead) Play(ActionType.Hurt, source);
        }

        private void HandleDied() => Play(ActionType.Die);

        /// <summary>
        /// Annonce une action. duration &lt; 0 = durée par défaut (voir DefaultDuration).
        /// </summary>
        public void Play(ActionType type, GameObject target = null, ItemData item = null, float duration = -1f)
        {
            if (type == ActionType.None) return;

            var e = new ActionEvent
            {
                type = type,
                startTime = Time.time,
                duration = duration >= 0f ? duration : DefaultDuration(type),
                target = target,
                item = item,
            };
            Current = e;

            if (logActions)
                Debug.Log($"[IMAGINE] {name} → {type}" + (target ? $" (cible : {target.name})" : "") +
                          (item ? $" (objet : {item.displayName})" : ""));

            OnAction?.Invoke(e);
        }

        /// <summary>
        /// Raccourci : annonce une action sur n'importe quel objet, s'il a un CharacterActions.
        /// (Le gameplay continue normalement s'il n'en a pas.)
        /// </summary>
        public static void Trigger(Component who, ActionType type, GameObject target = null, ItemData item = null)
        {
            if (who == null) return;
            var actions = who.GetComponentInParent<CharacterActions>();
            if (actions != null) actions.Play(type, target, item);
        }

        /// <summary>
        /// Durée indicative de chaque action (secondes). À ajuster quand les vraies animations
        /// seront là, pour qu'elles correspondent à la longueur des clips.
        /// </summary>
        public static float DefaultDuration(ActionType type)
        {
            switch (type)
            {
                case ActionType.Hurt: return 0.3f;
                case ActionType.Die: return 1.5f;
                case ActionType.Spawn: return 1.5f;
                case ActionType.Despawn: return 1.5f;
                case ActionType.Jump: return 0.3f;
                case ActionType.Land: return 0.25f;
                case ActionType.Respawn: return 1.2f;
                case ActionType.Attack: return 0.35f;
                case ActionType.ChopTree: return 0.5f;
                case ActionType.Mine: return 0.5f;
                case ActionType.Pickup: return 0.6f;
                case ActionType.Harvest: return 0.8f;
                case ActionType.Eat: return 1.2f;
                case ActionType.Drink: return 1.2f;
                case ActionType.Heal: return 1.5f;
                case ActionType.Equip:
                case ActionType.Unequip: return 0.5f;
                case ActionType.EquipArmor:
                case ActionType.UnequipArmor: return 0.8f;
                case ActionType.Craft: return 1.2f;
                case ActionType.CraftWorkbench: return 1.5f;
                case ActionType.Smith: return 1.5f;
                case ActionType.Cook: return 1.5f;
                case ActionType.Build: return 1f;
                case ActionType.Talk: return 1f;
                case ActionType.OpenChest: return 0.6f;
                case ActionType.Offering: return 2f;
                case ActionType.Greet: return 1.2f;
                case ActionType.Trade: return 1f;
                case ActionType.Roar: return 1.2f;
                case ActionType.Sleep: return 1.5f;
                case ActionType.Sit: return 1f;
                case ActionType.OpenStall: return 2.5f;
                case ActionType.CloseStall: return 2.5f;
                case ActionType.Stock: return 2f;
                case ActionType.CountGold: return 2.5f;
                case ActionType.CallOut: return 1.5f;
                case ActionType.Wave: return 1.2f;
                case ActionType.Point: return 1f;
                case ActionType.Worry: return 1.2f;
                case ActionType.Flee: return 0.5f;
                case ActionType.LoadCart: return 3f;
                case ActionType.UnloadCart: return 3f;
                case ActionType.HarnessAnimal: return 2.5f;
                case ActionType.Announce: return 2f;
                case ActionType.CallForHelp: return 1.5f;
                case ActionType.WakeUp: return 2f;
                case ActionType.LightForge: return 2.5f;
                case ActionType.Bellows: return 2f;
                case ActionType.Hammer: return 0.9f;
                case ActionType.Quench: return 2f;
                case ActionType.Inspect: return 2f;
                case ActionType.CoverFire: return 2f;
                case ActionType.Sweep: return 3f;
                case ActionType.Serve: return 1.5f;
                case ActionType.Wipe: return 2f;
                case ActionType.PourDrink: return 1.8f;
                case ActionType.LightLamp: return 1.5f;
                case ActionType.FetchWater: return 3f;
                case ActionType.Water: return 2.5f;
                case ActionType.Gather: return 1.8f;
                case ActionType.Grind: return 2.5f;
                case ActionType.Stir: return 2f;
                case ActionType.Treat: return 3f;
                case ActionType.Bottle: return 1.8f;
                case ActionType.Track: return 3f;
                case ActionType.Aim: return 1.6f;
                case ActionType.ShootArrow: return 0.6f;
                case ActionType.Skin: return 4f;
                case ActionType.Tan: return 3.5f;
                case ActionType.SmokeMeat: return 3f;
                case ActionType.SetTrap: return 3f;
                case ActionType.RingBell: return 3f;
                case ActionType.Write: return 4f;
                case ActionType.Read: return 3f;
                case ActionType.TellStory: return 4f;
                case ActionType.FeedBirds: return 3f;
                case ActionType.LeanOnCane: return 2.5f;
                case ActionType.Bless: return 2.5f;
                case ActionType.Duel: return 1.5f;
                case ActionType.Yield: return 2f;
                case ActionType.Cheer: return 2f;
                case ActionType.Hoe: return 2.5f;
                case ActionType.Sow: return 2f;
                case ActionType.FeedAnimals: return 2.5f;
                case ActionType.CarryLoad: return 1.5f;
                case ActionType.Wash: return 3f;
                case ActionType.HangLaundry: return 2.5f;
                case ActionType.Play: return 1.5f;
                case ActionType.Bark: return 1f;
                case ActionType.Milk: return 4f;
                case ActionType.CollectEggs: return 2f;
                case ActionType.Pet: return 1.5f;
                case ActionType.Crow: return 2f;
                case ActionType.Graze: return 3f;
                case ActionType.Peck: return 1f;
                case ActionType.Purr: return 2f;
                case ActionType.FlyAway: return 1.2f;
                case ActionType.WindUp: return 0.5f;
                case ActionType.Charge: return 1.2f;
                case ActionType.Pounce: return 0.5f;
                case ActionType.Howl: return 1.5f;
                case ActionType.RearUp: return 1.5f;
                case ActionType.SpinWeb: return 0.8f;
                case ActionType.DropDown: return 0.8f;
                case ActionType.RiseFromGround: return 1.5f;
                case ActionType.Stunned: return 1.5f;
                default: return 0.5f;
            }
        }
    }
}
