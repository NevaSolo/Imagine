using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Imagine.EditorTools
{
    /// <summary>
    /// Ajoute un menu "IMAGINE" dans la barre de menus d'Unity.
    /// Ce fichier est dans un dossier "Editor" : il n'est utilisé QUE dans l'éditeur,
    /// jamais dans le jeu final.
    /// </summary>
    public static class ImagineEditorMenu
    {
        private const string Root = "Assets/_IMAGINE";
        private const string ScenePath = Root + "/Scenes/TestScene.unity";

        private static readonly string[] Folders =
        {
            "Art/Materials", "Art/Models", "Art/Textures", "Art/Animations",
            "Audio/Music", "Audio/SFX",
            "Prefabs/Player", "Prefabs/Monsters", "Prefabs/Buildings", "Prefabs/Items", "Prefabs/Environment",
            "ScriptableObjects/Items", "ScriptableObjects/Recipes", "ScriptableObjects/Buildings",
            "Scenes", "UI",
        };

        [MenuItem("IMAGINE/1. Créer les dossiers du projet", priority = 1)]
        public static void CreateFolders()
        {
            foreach (var folder in Folders) EnsureFolder(Root + "/" + folder);
            AssetDatabase.Refresh();
            Debug.Log("[IMAGINE] Dossiers créés dans " + Root);
        }

        [MenuItem("IMAGINE/2. Créer la scène de test", priority = 2)]
        public static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("IMAGINE", "La scène de test existe déjà. La remplacer ?", "Remplacer", "Annuler"))
                return;

            BuildTestScene();

            EditorUtility.DisplayDialog("IMAGINE",
                "Scène de test créée !\n\n" + ScenePath + "\n\nAppuie sur Play (▶) en haut de l'écran pour jouer.",
                "Super !");
        }

        /// <summary>
        /// Crée la scène de test sans aucune boîte de dialogue, et l'ajoute aux scènes du build.
        /// Utilisable en ligne de commande :
        ///   Unity.exe -batchmode -projectPath . -executeMethod Imagine.EditorTools.ImagineEditorMenu.BuildTestScene -quit
        /// </summary>
        public static void BuildTestScene()
        {
            foreach (var folder in Folders) EnsureFolder(Root + "/" + folder);

            // Scène neuve avec la caméra et la lumière par défaut.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("Générateur de scène de test").AddComponent<TestSceneBuilder>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            // La scène de test devient la première scène du jeu (celle lancée dans un build).
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[IMAGINE] Scène de test créée : " + ScenePath);
        }

        [MenuItem("IMAGINE/3. Ouvrir la scène de test", priority = 3)]
        public static void OpenTestScene()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("IMAGINE", "La scène n'existe pas encore : utilise d'abord « Créer la scène de test ».", "OK");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("IMAGINE/Sauvegarde/Supprimer la sauvegarde (nouvelle partie)", priority = 20)]
        public static void DeleteSave()
        {
            if (!File.Exists(SaveSystem.SavePath))
            {
                EditorUtility.DisplayDialog("IMAGINE", "Aucune sauvegarde à supprimer.", "OK");
                return;
            }
            if (EditorUtility.DisplayDialog("IMAGINE", "Supprimer définitivement la sauvegarde ?\n\n" + SaveSystem.SavePath, "Supprimer", "Annuler"))
            {
                SaveSystem.DeleteSave();
                Debug.Log("[IMAGINE] Sauvegarde supprimée.");
            }
        }

        [MenuItem("IMAGINE/Sauvegarde/Réinitialiser le monde (monstres et objets uniques)", priority = 22)]
        public static void ResetWorld()
        {
            if (!EditorUtility.DisplayDialog("IMAGINE",
                    "Réinitialiser l'état du monde ?\n\nLes monstres uniques vaincus reviendront et les objets uniques " +
                    "seront à nouveau libres (ceux présents dans les sauvegardes de joueurs seront retirés au chargement).\n\n" +
                    WorldState.FilePath,
                    "Réinitialiser", "Annuler"))
                return;
            WorldState.DeleteFile();
            Debug.Log("[IMAGINE] État du monde réinitialisé.");
        }

        [MenuItem("IMAGINE/Sauvegarde/Recréer mon personnage (pseudo, race, apparence)", priority = 23)]
        public static void RecreateCharacter()
        {
            if (!ProfileStore.Exists)
            {
                EditorUtility.DisplayDialog("IMAGINE", "Aucun personnage créé : l'écran de création s'affichera au prochain lancement.", "OK");
                return;
            }

            // 0 = personnage seulement, 1 = annuler, 2 = personnage + partie
            int choice = EditorUtility.DisplayDialogComplex("IMAGINE",
                "Supprimer le personnage ? L'écran de création s'affichera au prochain lancement.\n\n" +
                "Garder la partie (inventaire, position, constructions) ou repartir de zéro ?\n\n" + ProfileStore.FilePath,
                "Personnage seulement", "Annuler", "Personnage + partie");
            if (choice == 1) return;

            ProfileStore.Delete();
            if (choice == 2 && File.Exists(SaveSystem.SavePath)) SaveSystem.DeleteSave();
            Debug.Log("[IMAGINE] Personnage supprimé" + (choice == 2 ? " (et partie supprimée)." : "."));
        }

        [MenuItem("IMAGINE/Sauvegarde/Ouvrir le dossier des sauvegardes", priority = 21)]
        public static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        // ------------------------------------------------------------------ Décor Book of the Dead

        private const string BotdTrees = "Assets/Art/Environment/Vegetation/Trees/Pines/";
        private const string BotdLayers = "Assets/_TerrainAutoUpgrade/";

        /// <summary>
        /// Remplit Assets/_IMAGINE/Resources/EnvironmentPalette.asset avec les textures de sol et les pins
        /// du pack Book of the Dead (à importer depuis l'Asset Store). Sans le pack, les cases restent vides
        /// et la scène de test utilise les formes simples.
        /// </summary>
        [MenuItem("IMAGINE/4. Relier le décor Book of the Dead", priority = 4)]
        public static void LinkBookOfTheDead()
        {
            string report = LinkBookOfTheDeadSilently();
            EditorUtility.DisplayDialog("IMAGINE", report, "OK");
        }

        public static string LinkBookOfTheDeadSilently()
        {
            EnsureFolder("Assets/_IMAGINE/Resources");
            const string path = "Assets/_IMAGINE/Resources/" + EnvironmentPalette.ResourcePath + ".asset";
            var palette = AssetDatabase.LoadAssetAtPath<EnvironmentPalette>(path);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<EnvironmentPalette>();
                AssetDatabase.CreateAsset(palette, path);
            }

            palette.grass = FindLayer("Grass_pe1jvwp0");
            palette.driedGrass = FindLayer("Grass_Dried_omgra0");
            palette.forestFloor = FindLayer("FloorSticks_olsgr");
            palette.stones = FindLayer("ScatteredStones_rmsih0p");

            palette.harvestTrees = LoadAll(
                "Pine_002_new/Pine_002_M.prefab", "Pine_002_new/Pine_002_M2.prefab", "Pine_002_new/Pine_002_M3.prefab",
                "Pine_002_new/Pine_002_S2.prefab", "Pine_006/pine_006_01.prefab", "Pine_006/pine_006_02.prefab",
                "Pine_006/pine_006_03.prefab", "Pine_006/pine_006_04.prefab");
            palette.backdropTrees = LoadAll(
                "Pine_002_new/Pine_002_L.prefab", "Pine_002_new/Pine_002_XL.prefab", "Pine_004_new/pine_004_3.prefab",
                "Pine_004_new/pine_004_4.prefab", "Pine_005/Pine_005_01.prefab", "Pine_005/Pine_005_02.prefab",
                "PineDead_001/PineDead_02.prefab");

            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();

            int trees = System.Array.FindAll(palette.harvestTrees, t => t != null).Length
                      + System.Array.FindAll(palette.backdropTrees, t => t != null).Length;
            return palette.HasTerrain || trees > 0
                ? $"Décor Book of the Dead relié : terrain {(palette.HasTerrain ? "OK" : "incomplet")}, {trees} arbres."
                : "Pack Book of the Dead introuvable : importe-le depuis l'Asset Store (voir README), puis relance ce menu.";
        }

        private static TerrainLayer FindLayer(string textureName)
        {
            // Le pack contient deux copies de chaque couche : on prend la première trouvée.
            foreach (string guid in AssetDatabase.FindAssets(textureName + " t:TerrainLayer", new[] { BotdLayers.TrimEnd('/') }))
            {
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(AssetDatabase.GUIDToAssetPath(guid));
                if (layer != null && layer.diffuseTexture != null) return layer;
            }
            return null;
        }

        private static GameObject[] LoadAll(params string[] relativePaths)
        {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (string p in relativePaths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(BotdTrees + p);
                if (go != null) list.Add(go);
            }
            return list.ToArray();
        }

        /// <summary>Crée un dossier (et ses parents) dans le projet s'il n'existe pas.</summary>
        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
