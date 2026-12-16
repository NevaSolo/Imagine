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

        [MenuItem("IMAGINE/Sauvegarde/Ouvrir le dossier des sauvegardes", priority = 21)]
        public static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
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
