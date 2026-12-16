using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Ce que le joueur a en main (outil ou arme) et sur le dos (armure).
    ///
    /// L'objet équipé reste DANS l'inventaire : on retient le NUMÉRO DE CASE équipée
    /// (deux haches peuvent avoir une usure différente). Si la case change (objet vendu,
    /// jeté, rangé dans un coffre, perdu en duel...), il est automatiquement déséquipé.
    ///
    /// Phase 4 : gère aussi la durabilité. L'arme/outil s'use à chaque coup qui touche,
    /// l'armure à chaque coup reçu. À 0, l'objet se brise et disparaît.
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class PlayerEquipment : MonoBehaviour
    {
        [Header("Mains nues")]
        public float fistDamage = 5f;
        public float fistRange = 1.6f;
        public float fistCooldown = 0.6f;

        public int MainHandIndex { get; private set; } = -1;
        public int ArmorIndex { get; private set; } = -1;
        public ItemData MainHand { get; private set; }
        public ItemData Armor { get; private set; }

        public event Action OnChanged;

        private Inventory inventory;
        private Health health;
        private SurvivalStats survival;

        public float Damage => MainHand != null && MainHand.damage > 0f ? MainHand.damage : fistDamage;
        public float Range => MainHand != null && MainHand.attackRange > 0f ? MainHand.attackRange : fistRange;
        public float Cooldown => MainHand != null && MainHand.attackCooldown > 0f ? MainHand.attackCooldown : fistCooldown;
        public ToolType CurrentTool => MainHand != null ? MainHand.toolType : ToolType.None;
        public int CurrentToolTier => MainHand != null ? MainHand.toolTier : 0;

        public InventorySlot MainHandSlot => MainHandIndex >= 0 ? inventory.Slots[MainHandIndex] : null;
        public InventorySlot ArmorSlot => ArmorIndex >= 0 ? inventory.Slots[ArmorIndex] : null;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
            inventory.OnChanged += ValidateEquipment;
        }

        private void Start()
        {
            health = GetComponent<Health>();
            survival = GetComponent<SurvivalStats>();
            if (health != null) health.OnDamaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.OnChanged -= ValidateEquipment;
            if (health != null) health.OnDamaged -= OnDamaged;
        }

        public bool IsEquippedSlot(int index) => index >= 0 && (index == MainHandIndex || index == ArmorIndex);

        /// <summary>Clic sur une case de l'inventaire : équipe, consomme, ou explique.</summary>
        public void UseSlot(int index)
        {
            if (index < 0 || index >= inventory.Slots.Count) return;
            InventorySlot slot = inventory.Slots[index];
            if (slot.IsEmpty) return;
            ItemData item = slot.item;

            switch (item.category)
            {
                case ItemCategory.Consumable:
                    Consume(index, item);
                    break;

                case ItemCategory.Tool:
                case ItemCategory.Weapon:
                case ItemCategory.Armor:
                    ToggleEquip(index, item);
                    break;

                default:
                    MessageLog.Add($"{item.displayName} : ressource utilisée pour fabriquer ou vendre.");
                    break;
            }
        }

        private void Consume(int index, ItemData item)
        {
            if (health == null) health = GetComponent<Health>();

            bool heals = item.healAmount > 0f && health != null && health.Current < health.Max;
            bool feeds = item.hungerRestore > 0f && survival != null && survival.NeedsFood;
            bool hydrates = item.thirstRestore > 0f && survival != null && survival.NeedsWater;
            if (!heals && !feeds && !hydrates)
            {
                MessageLog.Add("Vous n'en avez pas besoin pour l'instant.", MessageLog.Warning);
                return;
            }

            if (item.healAmount > 0f && health != null) health.Heal(item.healAmount);
            if (survival != null) survival.Eat(item.hungerRestore, item.thirstRestore);
            inventory.RemoveFromSlot(index, 1);

            var effects = new System.Collections.Generic.List<string>();
            if (item.healAmount > 0f) effects.Add($"+{item.healAmount:0} PV");
            if (item.hungerRestore > 0f) effects.Add($"+{item.hungerRestore:0} faim");
            if (item.thirstRestore > 0f) effects.Add($"+{item.thirstRestore:0} soif");
            MessageLog.Add($"{item.displayName} : {string.Join(", ", effects)}", MessageLog.Good);
        }

        private void ToggleEquip(int index, ItemData item)
        {
            if (item.category == ItemCategory.Armor)
            {
                bool unequip = ArmorIndex == index;
                ArmorIndex = unequip ? -1 : index;
                Armor = unequip ? null : item;
                MessageLog.Add(unequip ? "Armure retirée" : $"Armure équipée : {item.displayName}");
            }
            else
            {
                bool unequip = MainHandIndex == index;
                MainHandIndex = unequip ? -1 : index;
                MainHand = unequip ? null : item;
                MessageLog.Add(unequip ? "Mains nues" : $"En main : {item.displayName}");
            }
            ApplyStats();
        }

        /// <summary>Rééquipe les cases sauvegardées (chargement de partie).</summary>
        public void RestoreEquipped(int mainHandIndex, int armorIndex)
        {
            MainHandIndex = ArmorIndex = -1;
            MainHand = Armor = null;

            var slots = inventory.Slots;
            if (mainHandIndex >= 0 && mainHandIndex < slots.Count && !slots[mainHandIndex].IsEmpty &&
                slots[mainHandIndex].item.category != ItemCategory.Armor && slots[mainHandIndex].item.IsEquippable)
            {
                MainHandIndex = mainHandIndex;
                MainHand = slots[mainHandIndex].item;
            }
            if (armorIndex >= 0 && armorIndex < slots.Count && !slots[armorIndex].IsEmpty &&
                slots[armorIndex].item.category == ItemCategory.Armor)
            {
                ArmorIndex = armorIndex;
                Armor = slots[armorIndex].item;
            }
            ApplyStats();
        }

        // Si la case équipée ne contient plus le même objet, on déséquipe.
        private void ValidateEquipment()
        {
            bool changed = false;
            var slots = inventory.Slots;
            if (MainHandIndex >= 0 && slots[MainHandIndex].item != MainHand)
            {
                MainHandIndex = -1; MainHand = null; changed = true;
            }
            if (ArmorIndex >= 0 && slots[ArmorIndex].item != Armor)
            {
                ArmorIndex = -1; Armor = null; changed = true;
            }
            if (changed) ApplyStats();
        }

        private void ApplyStats()
        {
            if (health == null) health = GetComponent<Health>();
            if (health != null) health.armor = Armor != null ? Armor.armor : 0f;
            OnChanged?.Invoke();
        }

        // ------------------------------------------------------------------ Durabilité

        /// <summary>Appelé par PlayerCombat quand un coup touche quelque chose.</summary>
        public void WearMainHand(int amount = 1) => Wear(MainHandIndex, amount);

        private void OnDamaged(float amount, GameObject source) => Wear(ArmorIndex, 1);

        private void Wear(int index, int amount)
        {
            if (index < 0) return;
            InventorySlot slot = inventory.Slots[index];
            if (slot.IsEmpty || !slot.item.HasDurability) return;

            int before = slot.durability;
            slot.durability -= amount;

            if (slot.durability <= 0)
            {
                string name = slot.item.displayName;
                inventory.TakeSlot(index); // l'objet disparaît → ValidateEquipment le déséquipe
                MessageLog.Add($"{name} s'est brisé(e) !", MessageLog.Bad);
                return;
            }

            int warnAt = Mathf.CeilToInt(slot.item.maxDurability * 0.15f);
            if (before > warnAt && slot.durability <= warnAt)
                MessageLog.Add($"{slot.item.displayName} est presque cassé(e) !", MessageLog.Warning);
            inventory.NotifyChanged();
        }
    }
}
