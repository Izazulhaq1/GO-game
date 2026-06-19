using UnityEngine;

/// <summary>
/// Creates and caches all materials used in the game.
/// Uses simple shaders that work in ALL render pipelines.
/// </summary>
public class MaterialFactory : MonoBehaviour
{
    private const string RuntimeColorShaderPath = "Shaders/RuntimeColor";

    public static MaterialFactory Instance { get; private set; }

    public Material BoardMaterial { get; private set; }
    public Material BoardBorderMaterial { get; private set; }
    public Material BlackStoneMaterial { get; private set; }
    public Material WhiteStoneMaterial { get; private set; }
    public Material GridLineMaterial { get; private set; }
    public Material StarPointMaterial { get; private set; }
    public Material HoverValidMaterial { get; private set; }
    public Material HoverInvalidMaterial { get; private set; }
    public Material BlackTerritoryMaterial { get; private set; }
    public Material WhiteTerritoryMaterial { get; private set; }
    public Material TableMaterial { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            CreateAllMaterials();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Cached reference to the default shader that works in the current pipeline.
    /// </summary>
    private Shader cachedDefaultShader;

    /// <summary>
    /// Get a shader that is guaranteed to work in both editor and builds.
    /// Loads the project-owned shader from Resources so Unity includes it in builds.
    /// </summary>
    private Shader GetWorkingShader()
    {
        if (cachedDefaultShader != null)
            return cachedDefaultShader;

        cachedDefaultShader = Resources.Load<Shader>(RuntimeColorShaderPath);

        if (cachedDefaultShader != null)
        {
            Debug.Log($"MaterialFactory: Loaded runtime shader: {cachedDefaultShader.name}");
            return cachedDefaultShader;
        }

        Debug.LogWarning($"MaterialFactory: Resources shader '{RuntimeColorShaderPath}' not found, trying Shader.Find fallback");
        string[] shaderNames = new string[]
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Standard",
            "Legacy Shaders/Diffuse",
            "Sprites/Default"
        };

        foreach (string name in shaderNames)
        {
            Shader s = Shader.Find(name);
            if (s != null)
            {
                cachedDefaultShader = s;
                Debug.Log($"MaterialFactory: Fallback shader: {name}");
                return s;
            }
        }

        Debug.LogError("MaterialFactory: No shader found at all!");
        return Shader.Find("Hidden/Internal-Colored");
    }

    /// <summary>
    /// Get a shader for transparent materials.
    /// Uses the same shader as opaque but configured for transparency.
    /// </summary>
    private Shader GetTransparentShader()
    {
        // In URP, the same Lit shader handles both opaque and transparent
        // Just use the same working shader - transparency is configured via material properties
        return GetWorkingShader();
    }

    /// <summary>
    /// Create all materials.
    /// </summary>
    private void CreateAllMaterials()
    {
        Shader mainShader = GetWorkingShader();
        if (mainShader == null)
        {
            Debug.LogError("MaterialFactory: Cannot create materials because no compatible shader was found.");
            return;
        }

        bool isRuntimeColor = mainShader.name == "Go/RuntimeColor";
        bool isURP = mainShader.name.Contains("Universal");
        bool isStandard = mainShader.name == "Standard";

        Debug.Log($"MaterialFactory: Creating materials with shader: {mainShader.name}");

        // Board - warm wooden color
        BoardMaterial = MakeMaterial("Board", mainShader,
            new Color(0.86f, 0.72f, 0.47f), isRuntimeColor, isURP, isStandard, 0.7f);

        // Board border
        BoardBorderMaterial = MakeMaterial("BoardBorder", mainShader,
            new Color(0.65f, 0.50f, 0.30f), isRuntimeColor, isURP, isStandard, 0.8f);

        // Black stone
        BlackStoneMaterial = MakeMaterial("BlackStone", mainShader,
            new Color(0.08f, 0.08f, 0.1f), isRuntimeColor, isURP, isStandard, 0.2f);

        // White stone
        WhiteStoneMaterial = MakeMaterial("WhiteStone", mainShader,
            new Color(0.95f, 0.93f, 0.88f), isRuntimeColor, isURP, isStandard, 0.3f);

        // Grid lines
        GridLineMaterial = MakeMaterial("GridLine", mainShader,
            new Color(0.05f, 0.02f, 0.0f), isRuntimeColor, isURP, isStandard, 0.9f);

        // Star points
        StarPointMaterial = MakeMaterial("StarPoint", mainShader,
            new Color(0.05f, 0.02f, 0.0f), isRuntimeColor, isURP, isStandard, 0.9f);

        // Table
        TableMaterial = MakeMaterial("Table", mainShader,
            new Color(0.35f, 0.22f, 0.12f), isRuntimeColor, isURP, isStandard, 0.85f);

        // Transparent materials
        HoverValidMaterial = MakeTransparentMaterial("HoverValid",
            new Color(0.2f, 0.9f, 0.2f, 0.4f), isRuntimeColor, isURP, isStandard);

        HoverInvalidMaterial = MakeTransparentMaterial("HoverInvalid",
            new Color(0.9f, 0.2f, 0.2f, 0.3f), isRuntimeColor, isURP, isStandard);

        BlackTerritoryMaterial = MakeTransparentMaterial("BlackTerritory",
            new Color(0f, 0f, 0f, 0.3f), isRuntimeColor, isURP, isStandard);

        WhiteTerritoryMaterial = MakeTransparentMaterial("WhiteTerritory",
            new Color(1f, 1f, 1f, 0.3f), isRuntimeColor, isURP, isStandard);

        Debug.Log("MaterialFactory: All materials created successfully!");
    }

    /// <summary>
    /// Create an opaque material that works with any shader.
    /// </summary>
    private Material MakeMaterial(string name, Shader shader, Color color,
        bool isRuntimeColor, bool isURP, bool isStandard, float roughness)
    {
        Material mat = new Material(shader);
        mat.name = name;

        // Set color for all possible property names
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);

        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        mat.color = color;

        // Set smoothness/roughness
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 1f - roughness);

        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", 1f - roughness);

        // Set metallic
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0f);

        // URP specific - make sure it's opaque
        if (isRuntimeColor)
        {
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = -1;
        }

        if (isURP)
        {
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 0);
        }

        return mat;
    }

    /// <summary>
    /// Create a transparent material that works with any shader.
    /// </summary>
    private Material MakeTransparentMaterial(string name, Color color,
        bool isRuntimeColor, bool isURP, bool isStandard)
    {
        Shader shader = GetTransparentShader();
        Material mat = new Material(shader);
        mat.name = name;

        // Set color
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);

        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        mat.color = color;

        if (isRuntimeColor)
        {
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
        }
        else if (isURP)
        {
            // URP transparent
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1); // Transparent

            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0); // Alpha

            if (mat.HasProperty("_AlphaClip"))
                mat.SetFloat("_AlphaClip", 0);

            mat.SetOverrideTag("RenderType", "Transparent");

            try
            {
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            catch { }

            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
        }
        else if (isStandard)
        {
            // Standard shader transparent
            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }
        else
        {
            // Legacy transparent - just set render queue
            mat.renderQueue = 3000;
        }

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.5f);

        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", 0.5f);

        return mat;
    }

    /// <summary>
    /// Get the stone material for the specified color.
    /// </summary>
    public Material GetStoneMaterial(StoneColor color)
    {
        return color == StoneColor.Black ? BlackStoneMaterial : WhiteStoneMaterial;
    }
}
