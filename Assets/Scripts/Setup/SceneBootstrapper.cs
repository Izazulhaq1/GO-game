using UnityEngine;

/// <summary>
/// Bootstrap script that initializes the entire game scene programmatically.
/// This is the entry point - it creates all managers, lighting, camera, and UI.
/// Attach this to an empty GameObject in the scene.
/// </summary>
public class SceneBootstrapper : MonoBehaviour
{
    void Awake()
    {
        Debug.Log("SceneBootstrapper: Initializing Go Game...");

        SetupLighting();
        SetupCamera();
        SetupManagers();

        Debug.Log("SceneBootstrapper: Initialization complete.");
    }

    /// <summary>
    /// Creates directional and ambient lighting for the 3D scene.
    /// </summary>
    private void SetupLighting()
    {
        // Main directional light
        GameObject mainLight = new GameObject("Main Light");
        Light light = mainLight.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.6f;
        mainLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Fill light from opposite side
        GameObject fillLight = new GameObject("Fill Light");
        Light fill = fillLight.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.7f, 0.8f, 1f);
        fill.intensity = 0.4f;
        fill.shadows = LightShadows.None;
        fillLight.transform.rotation = Quaternion.Euler(30f, 150f, 0f);

        // Ambient settings
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.6f, 0.65f, 0.75f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.25f, 0.2f);
        RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.45f);
    }

    /// <summary>
    /// Sets up the main camera with CameraController for orbital viewing.
    /// </summary>
    private void SetupCamera()
{
    GameObject camObj = new GameObject("Main Camera");
    camObj.tag = "MainCamera";
    Camera cam = camObj.AddComponent<Camera>();
    cam.clearFlags = CameraClearFlags.SolidColor;
    cam.backgroundColor = new Color(0.15f, 0.18f, 0.22f);
    cam.fieldOfView = 45f;
    cam.nearClipPlane = 0.1f;
    cam.farClipPlane = 100f;

    // Prevent blur and post processing
    cam.allowHDR = false;
    cam.allowMSAA = true;
    cam.allowDynamicResolution = false;

    // Remove any auto-added post processing (but NOT URP camera data)
    Component[] components = camObj.GetComponents<Component>();
    foreach (Component comp in components)
    {
        if (comp == null) continue;
        string name = comp.GetType().Name.ToLower();
        // Only remove volume and post-processing components
        // Do NOT remove "additional" - UniversalAdditionalCameraData is required by URP
        if (name.Contains("volume") || name.Contains("postprocess"))
        {
            Destroy(comp);
        }
    }

    camObj.AddComponent<AudioListener>();

    // Add camera controller safely
    SafeAddComponent(camObj, "CameraController");

    camObj.transform.position = new Vector3(0f, 15f, -10f);
    camObj.transform.LookAt(Vector3.zero);
}

    /// <summary>
    /// Creates all game manager objects and attaches their scripts.
    /// Uses safe adding to prevent errors if a script is missing.
    /// </summary>
    private void SetupManagers()
    {
        // Material Factory (must be first as others depend on it)
        CreateManager("MaterialFactory");

        // Audio Manager
        CreateManager("AudioManager");

        // Game Manager (central controller)
        CreateManager("GameManager");

        // Board Manager
        CreateManager("BoardManager");

        // Board Renderer
        CreateManager("BoardRenderer");

        // Stone Renderer
        CreateManager("StoneRenderer");

        // Stone Animator
        CreateManager("StoneAnimator");

        // AI Player
        CreateManager("AIPlayer");

        // UI Manager (creates all UI)
        CreateManager("UIManager");

        // Score Calculator
        CreateManager("ScoreCalculator");
    }

    /// <summary>
    /// Creates a manager GameObject and adds the component by name.
    /// This avoids compile-time dependency issues.
    /// </summary>
    private void CreateManager(string typeName)
    {
        GameObject obj = new GameObject(typeName);
        bool success = SafeAddComponent(obj, typeName);

        if (!success)
        {
            Debug.LogError($"Failed to add component: {typeName}. Make sure the script exists!");
            Destroy(obj);
        }
    }

    /// <summary>
    /// Safely add a component by type name string.
    /// Returns true if successful, false if type not found.
    /// </summary>
    private bool SafeAddComponent(GameObject obj, string typeName)
    {
        // Try to find the type
        System.Type type = System.Type.GetType(typeName);

        // If not found, search all assemblies
        if (type == null)
        {
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName);
                if (type != null) break;
            }
        }

        if (type != null)
        {
            obj.AddComponent(type);
            return true;
        }
        else
        {
            Debug.LogWarning($"Type '{typeName}' not found. Script may be missing.");
            return false;
        }
    }
}