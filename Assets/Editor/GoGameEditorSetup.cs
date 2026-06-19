using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

/// <summary>
/// Editor script that sets up the entire Go Game project structure.
/// Accessible via Tools > Go Game > Setup Project.
/// Creates all folders, scenes, and initial configuration.
/// </summary>
public class GoGameEditorSetup : Editor
{
    [MenuItem("Tools/Go Game/Setup Project")]
    public static void SetupProject()
    {
        CreateFolders();
        CreateMainScene();
        SetupProjectSettings();

        Debug.Log("=== Go Game Project Setup Complete! ===");
        Debug.Log("Open Assets/Scenes/GoGame.unity and press Play.");
    }

    /// <summary>
    /// Creates the complete folder structure for the project.
    /// </summary>
    private static void CreateFolders()
    {
        string[] folders = new string[]
        {
            "Assets/Scenes",
            "Assets/Scripts/Core",
            "Assets/Scripts/AI",
            "Assets/Scripts/UI",
            "Assets/Scripts/Audio",
            "Assets/Scripts/Visual",
            "Assets/Scripts/Animation",
            "Assets/Scripts/Setup",
            "Assets/Materials",
            "Assets/Prefabs",
            "Assets/Audio",
            "Assets/Resources"
        };

        foreach (string folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                Debug.Log($"Created folder: {folder}");
            }
        }

        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Creates the main game scene with the bootstrapper object.
    /// Uses string-based AddComponent to avoid compile dependency.
    /// </summary>
    private static void CreateMainScene()
    {
        // Create a new scene
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Create the bootstrapper GameObject
        GameObject bootstrapper = new GameObject("SceneBootstrapper");

        // Try to add SceneBootstrapper component
        // Use System.Type to avoid hard dependency at compile time
        System.Type bootstrapperType = System.Type.GetType("SceneBootstrapper");
        if (bootstrapperType != null)
        {
            bootstrapper.AddComponent(bootstrapperType);
            Debug.Log("SceneBootstrapper component added successfully.");
        }
        else
        {
            Debug.LogWarning("SceneBootstrapper script not found yet. You need to add it manually:");
            Debug.LogWarning("1. Create all script files first");
            Debug.LogWarning("2. Then run Tools > Go Game > Setup Project again");
            Debug.LogWarning("OR manually add SceneBootstrapper component to the SceneBootstrapper object in the scene.");
        }

        // Save the scene
        string scenePath = "Assets/Scenes/GoGame.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);
        Debug.Log($"Created scene: {scenePath}");

        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Configure project-wide settings.
    /// </summary>
    private static void SetupProjectSettings()
    {
        PlayerSettings.companyName = "GoGameStudio";
        PlayerSettings.productName = "Go Board Game";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;

        // Ensure GoGame scene is in build settings
        string scenePath = "Assets/Scenes/GoGame.unity";
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };

        Debug.Log("Project settings configured. GoGame scene added to build settings.");
    }

    /// <summary>
    /// Separate menu item to add SceneBootstrapper after all scripts exist.
    /// Use this if the first setup ran before scripts were created.
    /// </summary>
    [MenuItem("Tools/Go Game/Fix Scene (Add Bootstrapper)")]
    public static void FixScene()
    {
        // Find or create bootstrapper object
        GameObject bootstrapper = GameObject.Find("SceneBootstrapper");
        if (bootstrapper == null)
        {
            bootstrapper = new GameObject("SceneBootstrapper");
        }

        // Remove existing component if any
        Component existing = bootstrapper.GetComponent("SceneBootstrapper");
        if (existing != null)
        {
            DestroyImmediate(existing);
        }

        // Add component
        System.Type bootstrapperType = System.Type.GetType("SceneBootstrapper");
        if (bootstrapperType != null)
        {
            bootstrapper.AddComponent(bootstrapperType);
            Debug.Log("SceneBootstrapper added successfully! Save the scene and press Play.");

            // Mark scene dirty so user can save
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        else
        {
            Debug.LogError("SceneBootstrapper script still not found! Make sure SceneBootstrapper.cs exists in Assets/Scripts/Setup/");
        }
    }
}