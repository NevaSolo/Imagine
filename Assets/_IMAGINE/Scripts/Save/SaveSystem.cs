using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Sauvegarde / chargement en JSON (phase 4).
    ///
    ///   [F5] sauvegarder   [F9] charger   + sauvegarde automatique toutes les 2 minutes et en quittant.
    ///
    /// Ce qui est sauvegardé : position, vie, faim, soif, endurance, inventaire (avec l'usure),
    /// équipement, jour et heure, bâtiments construits par le joueur (et le contenu des coffres),
    /// Bonus temporaires du joueur (repas et nuit à l'auberge).
    /// PNJ (stock des marchands, réserve et commandes de la forge, garde-manger et chambres de l'auberge, confiance envers chaque joueur, blessure, voyage prévu).
    /// Ce qui ne l'est pas (volontairement) : monstres, ressources, objets au sol — ils réapparaissent.
    ///
    /// Le fichier est dans Application.persistentDataPath (sous Windows :
    /// C:\Users\TON_NOM\AppData\LocalLow\NOM_SOCIETE\IMAGINE\imagine_save.json).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public const string FileName = "imagine_save.json";
        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public bool loadOnStart = true;
        [Tooltip("Secondes entre deux sauvegardes automatiques (0 = jamais).")]
        public float autosaveInterval = 120f;
        public KeyCode saveKey = KeyCode.F5;
        public KeyCode loadKey = KeyCode.F9;

        /// <summary>En dessous de cette hauteur, le joueur est tombé hors du monde.</summary>
        private const float MinValidHeight = -50f;

        private GameObject player;
        private float nextAutosave;

        // Start en coroutine : on attend une image pour que tous les autres scripts soient prêts.
        private IEnumerator Start()
        {
            yield return null;
            player = GameObject.FindGameObjectWithTag("Player");
            nextAutosave = Time.time + autosaveInterval;

            if (loadOnStart && File.Exists(SavePath)) Load();
        }

        private void Update()
        {
            if (player == null) return;

            if (CharacterCreator.IsOpen) return; // pas de sauvegarde ni de chargement pendant la création du personnage
            if (UI.ImagineUI.BlocksGame) return;  // ni dans les menus (menu principal, pause, options)

            if (Input.GetKeyDown(saveKey)) Save(true);
            if (Input.GetKeyDown(loadKey))
            {
                // Avec l'interface Toolkit : l'écran de chargement (logo, jauge, astuce) ; sinon, tout de suite.
                if (UI.ImagineUI.Instance != null) UI.ImagineUI.Instance.Push(new UI.LoadingScreen(() => Load()));
                else Load();
            }

            if (autosaveInterval > 0f && Time.time >= nextAutosave)
            {
                nextAutosave = Time.time + autosaveInterval;
                Save(false);
            }
        }

        private void OnApplicationQuit()
        {
            if (player != null) Save(false);
        }

        // ================================================================== SAUVEGARDER

        public void Save(bool announce)
        {
            // Personnage pas encore créé : rien à sauvegarder (on garderait sinon un joueur « vide »).
            if (CharacterCreator.IsOpen) return;
            var health = player.GetComponent<Health>();
            if (health != null && health.IsDead) return; // on ne sauvegarde pas pendant la mort
            if (player.transform.position.y < MinValidHeight) return; // tombé hors du monde : on garde l'ancienne sauvegarde

            var data = new SaveData { savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };

            if (DayNightCycle.Instance != null)
            {
                data.day = DayNightCycle.Instance.Day;
                data.hour = DayNightCycle.Instance.Hour;
            }

            // Joueur
            var p = data.player;
            p.position = player.transform.position;
            p.rotationY = player.transform.eulerAngles.y;
            if (health != null) p.health = health.Current;

            var survival = player.GetComponent<SurvivalStats>();
            if (survival != null)
            {
                p.hunger = survival.Hunger;
                p.thirst = survival.Thirst;
                p.stamina = survival.Stamina;
            }

            var buffs = player.GetComponent<PlayerBuffs>();
            if (buffs != null) buffs.Capture(p.buffs);
            var crafting = player.GetComponent<CraftingSystem>();
            if (crafting != null) p.learnedRecipes = crafting.LearnedIds();

            var equipment = player.GetComponent<PlayerEquipment>();
            if (equipment != null)
            {
                p.mainHandSlot = equipment.MainHandIndex;
                p.armorSlot = equipment.ArmorIndex;
            }

            p.inventory = SaveInventory(player.GetComponent<Inventory>());

            // Bâtiments construits par le joueur
            foreach (var placed in FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None))
            {
                if (placed.data == null) continue;
                var b = new BuildingSave
                {
                    buildingId = placed.data.id,
                    position = placed.transform.position,
                    rotationY = placed.transform.eulerAngles.y,
                };
                var chest = placed.GetComponent<StorageChest>();
                if (chest != null) b.storage = SaveInventory(chest.Storage);
                data.buildings.Add(b);
            }

            // PNJ (marchands : stock ; forgeron : réserve et commandes ; tous : confiance, blessure, voyage prévu)
            foreach (var npc in FindObjectsByType<NPCAgent>(FindObjectsSortMode.None))
            {
                var save = new NPCSave();
                npc.CaptureState(save);
                data.npcs.Add(save);
            }

            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                if (announce) MessageLog.Add("Partie sauvegardée.", MessageLog.Good);
            }
            catch (Exception e)
            {
                Debug.LogError("[IMAGINE] Échec de la sauvegarde : " + e);
                MessageLog.Add("Échec de la sauvegarde (voir la Console).", MessageLog.Bad);
            }
        }

        private static List<SlotSave> SaveInventory(Inventory inventory)
        {
            var list = new List<SlotSave>();
            if (inventory == null) return list;
            foreach (var slot in inventory.Slots)
            {
                list.Add(slot.IsEmpty
                    ? new SlotSave { itemId = "" }
                    : new SlotSave { itemId = slot.item.id, amount = slot.amount, durability = slot.durability });
            }
            return list;
        }

        // ================================================================== CHARGER

        public bool Load()
        {
            if (!File.Exists(SavePath))
            {
                MessageLog.Add("Aucune sauvegarde trouvée.", MessageLog.Warning);
                return false;
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogError("[IMAGINE] Sauvegarde illisible : " + e);
                MessageLog.Add("Sauvegarde illisible (voir la Console).", MessageLog.Bad);
                return false;
            }
            if (data == null) return false;

            if (DayNightCycle.Instance != null) DayNightCycle.Instance.SetTime(data.day, data.hour);

            // Joueur
            var p = data.player;
            var movement = player.GetComponent<PlayerMovement>();
            // Position hors du monde (chute sous le sol) : on garde le point de départ.
            if (movement != null && p.position.y > MinValidHeight) movement.Teleport(p.position);
            player.transform.rotation = Quaternion.Euler(0f, p.rotationY, 0f);

            var health = player.GetComponent<Health>();
            if (health != null) health.SetCurrent(p.health > 0f ? p.health : health.Max * 0.5f);

            var survival = player.GetComponent<SurvivalStats>();
            if (survival != null) survival.SetValues(p.hunger, p.thirst, p.stamina);

            var buffs = player.GetComponent<PlayerBuffs>();
            if (buffs != null) buffs.Restore(p.buffs);
            var crafting = player.GetComponent<CraftingSystem>();
            if (crafting != null) crafting.RestoreLearned(p.learnedRecipes);

            // Pendant le chargement, on coupe la surveillance des objets uniques...
            UniqueItemTracker.Suspended = true;
            var identity = player.GetComponent<PlayerIdentity>();
            var playerInventory = player.GetComponent<Inventory>();
            LoadInventory(playerInventory, p.inventory);

            var equipment = player.GetComponent<PlayerEquipment>();
            if (equipment != null) equipment.RestoreEquipped(p.mainHandSlot, p.armorSlot);

            // Bâtiments : on supprime ceux de la partie en cours puis on recrée ceux de la sauvegarde.
            var building = player.GetComponent<BuildingSystem>();
            if (building != null)
            {
                building.ClearPlayerBuildings();
                foreach (var b in data.buildings)
                {
                    BuildingData def = ContentRegistry.GetBuilding(b.buildingId);
                    if (def == null)
                    {
                        Debug.LogWarning($"[IMAGINE] Bâtiment inconnu dans la sauvegarde : « {b.buildingId} » (ignoré)");
                        continue;
                    }
                    GameObject go = building.SpawnPlayerBuilding(def, b.position, Quaternion.Euler(0f, b.rotationY, 0f));
                    var chest = go.GetComponent<StorageChest>();
                    if (chest != null)
                    {
                        LoadInventory(chest.Storage, b.storage);
                        if (identity != null) UniqueItemTracker.PurgeNotOwned(chest.Storage, identity.PlayerId);
                    }
                }
            }

            // ...puis on retire les objets uniques dont ce joueur n'est pas le propriétaire officiel
            // (ex : une vieille sauvegarde d'avant un duel perdu, ou un monde réinitialisé).
            if (identity != null) UniqueItemTracker.PurgeNotOwned(playerInventory, identity.PlayerId);
            UniqueItemTracker.Suspended = false;

            // PNJ
            if (data.npcs != null)
            {
                foreach (var npc in FindObjectsByType<NPCAgent>(FindObjectsSortMode.None))
                {
                    NPCSave save = data.npcs.Find(n => n.npcId == npc.npcId);
                    if (save != null) npc.RestoreState(save);
                }
            }

            MessageLog.Add($"Partie chargée ({data.savedAt}).", MessageLog.Good);
            return true;
        }

        private static void LoadInventory(Inventory inventory, List<SlotSave> saved)
        {
            if (inventory == null) return;
            inventory.ClearAll();
            if (saved == null) return;

            for (int i = 0; i < saved.Count && i < inventory.Size; i++)
            {
                SlotSave s = saved[i];
                if (string.IsNullOrEmpty(s.itemId)) continue;

                ItemData item = ContentRegistry.GetItem(s.itemId);
                if (item == null)
                {
                    Debug.LogWarning($"[IMAGINE] Objet inconnu dans la sauvegarde : « {s.itemId} » (ignoré)");
                    continue;
                }
                inventory.SetSlot(i, item, s.amount, s.durability);
            }
        }

        /// <summary>Supprime le fichier de sauvegarde (nouvelle partie).</summary>
        public static void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
