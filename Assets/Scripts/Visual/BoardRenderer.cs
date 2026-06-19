using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Renders the 3D Go board including the wooden surface, grid lines, 
/// star points, and the table/base beneath it.
/// All geometry is created programmatically from Unity primitives.
/// </summary>
public class BoardRenderer : MonoBehaviour
{
    private const string RuntimeColorShaderPath = "Shaders/RuntimeColor";

    public static BoardRenderer Instance { get; private set; }

    private GameObject boardParent;
    private int currentBoardSize;
    private float cellSize = 1.0f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    /// <summary>
    /// Wait for GameManager to be ready and subscribe.
    /// </summary>
    private System.Collections.IEnumerator SubscribeWhenReady()
    {
        yield return null; // Wait one frame for all managers to initialize

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStarted += CreateBoard;
            GameManager.Instance.OnGameReset += DestroyBoard;
        }
        else
        {
            Debug.LogError("BoardRenderer: GameManager.Instance is null!");
        }
    }

    /// <summary>
    /// Get a fallback material that works in any render pipeline.
    /// Uses the same Resources shader as MaterialFactory so builds keep the shader.
    /// </summary>
    private Material GetFallbackMaterial(Color color)
    {
        Shader shader = null;

        shader = Resources.Load<Shader>(RuntimeColorShaderPath);

        // Last resort fallback
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            Debug.LogError($"BoardRenderer: Could not load fallback shader '{RuntimeColorShaderPath}'.");
            return null;
        }

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", 0f);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0f);
        return mat;
    }

    /// <summary>
    /// Create the complete 3D board.
    /// </summary>
    public void CreateBoard()
    {
        DestroyBoard();

        currentBoardSize = GameManager.Instance.Logic.BoardSize;
        boardParent = new GameObject("BoardParent");

        float boardWorldSize = (currentBoardSize - 1) * cellSize;
        float boardPadding = cellSize * 0.8f;
        float totalSize = boardWorldSize + boardPadding * 2;

        CreateBoardSurface(totalSize);
        CreateBoardBase(totalSize);
        CreateTable(totalSize);
        CreateGridLines(boardWorldSize);
        CreateStarPoints(boardWorldSize);
        CreateBoardEdgeLabels(boardWorldSize);

        // Force depth offset to prevent z-fighting
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.nearClipPlane = 0.3f;
        }
    }

    /// <summary>
    /// Create the top surface of the board (wooden playing surface).
    /// </summary>
    private void CreateBoardSurface(float totalSize)
    {
        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surface.name = "BoardSurface";
        surface.transform.parent = boardParent.transform;
        surface.transform.localScale = new Vector3(totalSize, 0.3f, totalSize);
        surface.transform.position = new Vector3(0f, 0f, 0f);

        Renderer rend = surface.GetComponent<Renderer>();
        if (rend != null)
        {
            if (MaterialFactory.Instance != null && MaterialFactory.Instance.BoardMaterial != null)
            {
                rend.material = MaterialFactory.Instance.BoardMaterial;
            }
            else
            {
                rend.material = GetFallbackMaterial(new Color(0.86f, 0.72f, 0.47f));
            }

            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rend.receiveShadows = true;
        }

        Destroy(surface.GetComponent<Collider>());
    }

    /// <summary>
    /// Create the sides/base of the board (darker wood edge).
    /// </summary>
    private void CreateBoardBase(float totalSize)
    {
        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObj.name = "BoardBase";
        baseObj.transform.parent = boardParent.transform;
        baseObj.transform.localScale = new Vector3(totalSize + 0.1f, 0.5f, totalSize + 0.1f);
        baseObj.transform.position = new Vector3(0f, -0.55f, 0f);
        
        Renderer rend = baseObj.GetComponent<Renderer>();
        if (rend != null)
        {
            if (MaterialFactory.Instance != null && MaterialFactory.Instance.BoardBorderMaterial != null)
                rend.material = MaterialFactory.Instance.BoardBorderMaterial;
            else
                rend.material = GetFallbackMaterial(new Color(0.65f, 0.50f, 0.30f));
            rend.receiveShadows = true;
        }

        Destroy(baseObj.GetComponent<Collider>());
    }

    /// <summary>
    /// Create a table/surface underneath the board.
    /// </summary>
    private void CreateTable(float boardTotalSize)
    {
        float tableSize = boardTotalSize * 1.8f;
        
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "Table";
        table.transform.parent = boardParent.transform;
        table.transform.localScale = new Vector3(tableSize, 0.15f, tableSize);
        table.transform.position = new Vector3(0f, -0.88f, 0f);
        
        Renderer rend = table.GetComponent<Renderer>();
        if (rend != null)
        {
            if (MaterialFactory.Instance != null && MaterialFactory.Instance.TableMaterial != null)
                rend.material = MaterialFactory.Instance.TableMaterial;
            else
                rend.material = GetFallbackMaterial(new Color(0.35f, 0.22f, 0.12f));
            rend.receiveShadows = true;
        }

        Destroy(table.GetComponent<Collider>());
    }

    /// <summary>
    /// Create the grid lines on the board surface.
    /// Uses thin cubes (stretched in one direction) as line segments.
    /// </summary>
    private void CreateGridLines(float boardWorldSize)
    {
        GameObject gridParent = new GameObject("GridLines");
        gridParent.transform.parent = boardParent.transform;

        float halfBoard = boardWorldSize / 2f;

        // Use MaterialFactory material if available, otherwise create fallback
        Material lineMat;
        if (MaterialFactory.Instance != null && MaterialFactory.Instance.GridLineMaterial != null)
        {
            lineMat = MaterialFactory.Instance.GridLineMaterial;
        }
        else
        {
            lineMat = GetFallbackMaterial(new Color(0.05f, 0.02f, 0.0f));
        }

        // Line width - adjust this to make lines thicker or thinner
        float lineWidth = 0.04f;

        // Create ONE mesh for all horizontal lines
        for (int i = 0; i < currentBoardSize; i++)
        {
            float zPos = -halfBoard + i * cellSize;

            // Create a quad (flat plane) for each line
            GameObject line = CreateLineQuad(
                $"HLine_{i}",
                new Vector3(0f, 0.152f, zPos),           // Position above board
                new Vector3(boardWorldSize, lineWidth, 1f) // Stretch along X
            );

            line.transform.parent = gridParent.transform;
            line.GetComponent<Renderer>().material = lineMat;
        }

        // Create ONE mesh for all vertical lines
        for (int i = 0; i < currentBoardSize; i++)
        {
            float xPos = -halfBoard + i * cellSize;

            GameObject line = CreateLineQuad(
                $"VLine_{i}",
                new Vector3(xPos, 0.153f, 0f),            // Slightly above horizontal
                new Vector3(lineWidth, boardWorldSize, 1f) // Stretch along Z
            );

            line.transform.parent = gridParent.transform;
            line.GetComponent<Renderer>().material = lineMat;
        }

        // Create border lines (thicker outer edge)
        float borderWidth = 0.06f;

        // Top border
        GameObject topBorder = CreateLineQuad("BorderTop",
            new Vector3(0f, 0.154f, halfBoard),
            new Vector3(boardWorldSize + borderWidth, borderWidth, 1f));
        topBorder.transform.parent = gridParent.transform;
        topBorder.GetComponent<Renderer>().material = lineMat;

        // Bottom border
        GameObject bottomBorder = CreateLineQuad("BorderBottom",
            new Vector3(0f, 0.154f, -halfBoard),
            new Vector3(boardWorldSize + borderWidth, borderWidth, 1f));
        bottomBorder.transform.parent = gridParent.transform;
        bottomBorder.GetComponent<Renderer>().material = lineMat;

        // Left border
        GameObject leftBorder = CreateLineQuad("BorderLeft",
            new Vector3(-halfBoard, 0.154f, 0f),
            new Vector3(borderWidth, boardWorldSize + borderWidth, 1f));
        leftBorder.transform.parent = gridParent.transform;
        leftBorder.GetComponent<Renderer>().material = lineMat;

        // Right border
        GameObject rightBorder = CreateLineQuad("BorderRight",
            new Vector3(halfBoard, 0.154f, 0f),
            new Vector3(borderWidth, boardWorldSize + borderWidth, 1f));
        rightBorder.transform.parent = gridParent.transform;
        rightBorder.GetComponent<Renderer>().material = lineMat;
    }

/// <summary>
/// Create a flat quad that acts as a solid line.
/// Uses a custom mesh instead of a cube to avoid rendering issues.
/// size.x = width along X axis
/// size.y = width along Z axis
/// </summary>
private GameObject CreateLineQuad(string name, Vector3 position, Vector3 size)
{
    GameObject lineObj = new GameObject(name);
    lineObj.transform.position = position;

    // Create mesh
    MeshFilter meshFilter = lineObj.AddComponent<MeshFilter>();
    MeshRenderer meshRenderer = lineObj.AddComponent<MeshRenderer>();

    Mesh mesh = new Mesh();
    mesh.name = name + "_mesh";

    float halfX = size.x / 2f;
    float halfZ = size.y / 2f;

    // 4 corners of the quad - flat on the Y plane
    Vector3[] vertices = new Vector3[]
    {
        new Vector3(-halfX, 0f, -halfZ),  // bottom-left
        new Vector3( halfX, 0f, -halfZ),  // bottom-right
        new Vector3(-halfX, 0f,  halfZ),  // top-left
        new Vector3( halfX, 0f,  halfZ)   // top-right
    };

    // Two triangles to make a quad
    int[] triangles = new int[]
    {
        0, 2, 1,  // first triangle
        2, 3, 1   // second triangle
    };

    // Normals pointing up
    Vector3[] normals = new Vector3[]
    {
        Vector3.up,
        Vector3.up,
        Vector3.up,
        Vector3.up
    };

    mesh.vertices = vertices;
    mesh.triangles = triangles;
    mesh.normals = normals;

    meshFilter.mesh = mesh;

    // Renderer settings
    meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    meshRenderer.receiveShadows = false;

    return lineObj;
}

    /// <summary>
    /// Create star points (hoshi) on the board.
    /// Star points are traditional reference markers on Go boards.
    /// </summary>
    private void CreateStarPoints(float boardWorldSize)
    {
        GameObject starParent = new GameObject("StarPoints");
        starParent.transform.parent = boardParent.transform;

        List<BoardPosition> starPositions = GetStarPointPositions(currentBoardSize);
        float halfBoard = boardWorldSize / 2f;

        // Use MaterialFactory material if available, otherwise create fallback
        Material starMat;
        if (MaterialFactory.Instance != null && MaterialFactory.Instance.StarPointMaterial != null)
        {
            starMat = MaterialFactory.Instance.StarPointMaterial;
        }
        else
        {
            starMat = GetFallbackMaterial(new Color(0.05f, 0.02f, 0.0f));
        }

        foreach (BoardPosition pos in starPositions)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dot.name = $"Star_{pos.X}_{pos.Y}";
            dot.transform.parent = starParent.transform;

            float xPos = -halfBoard + pos.X * cellSize;
            float zPos = -halfBoard + pos.Y * cellSize;
            dot.transform.position = new Vector3(xPos, 0.155f, zPos);
            dot.transform.localScale = new Vector3(0.18f, 0.01f, 0.18f);

            Renderer rend = dot.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = starMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            Destroy(dot.GetComponent<Collider>());
        }
    }

    /// <summary>
    /// Get the traditional star point positions for a given board size.
    /// </summary>
    private List<BoardPosition> GetStarPointPositions(int size)
    {
        List<BoardPosition> positions = new List<BoardPosition>();

        if (size == 9)
        {
            // 9x9: star points at (2,2), (2,6), (4,4), (6,2), (6,6)
            int[] coords = { 2, 4, 6 };
            foreach (int x in coords)
                foreach (int y in coords)
                    positions.Add(new BoardPosition(x, y));
        }
        else if (size == 13)
        {
            // 13x13: star points at corners(3,3), sides(3,6), center(6,6)
            int[] coords = { 3, 6, 9 };
            foreach (int x in coords)
                foreach (int y in coords)
                    positions.Add(new BoardPosition(x, y));
        }
        else if (size == 19)
        {
            // 19x19: standard 9 star points
            int[] coords = { 3, 9, 15 };
            foreach (int x in coords)
                foreach (int y in coords)
                    positions.Add(new BoardPosition(x, y));
        }

        return positions;
    }

    /// <summary>
    /// Create coordinate labels around the board edges.
    /// Letters (A-T) on x-axis, Numbers (1-19) on y-axis.
    /// </summary>
    private void CreateBoardEdgeLabels(float boardWorldSize)
    {
        // Labels are optional visual polish.
        // We'll create simple 3D text using TextMesh for coordinate markers.
        GameObject labelsParent = new GameObject("BoardLabels");
        labelsParent.transform.parent = boardParent.transform;

        float halfBoard = boardWorldSize / 2f;
        float offset = cellSize * 0.7f;
        float fontSize = 0.25f;

        // X-axis labels (letters) - skip 'I' per Go convention
        string letters = "ABCDEFGHJKLMNOPQRST";
        for (int i = 0; i < currentBoardSize; i++)
        {
            string label = letters[i].ToString();
            float xPos = -halfBoard + i * cellSize;

            // Bottom label
            CreateTextLabel(labelsParent, label, new Vector3(xPos, 0.01f, -halfBoard - offset), fontSize);
            // Top label
            CreateTextLabel(labelsParent, label, new Vector3(xPos, 0.01f, halfBoard + offset), fontSize);
        }

        // Y-axis labels (numbers)
        for (int i = 0; i < currentBoardSize; i++)
        {
            string label = (i + 1).ToString();
            float zPos = -halfBoard + i * cellSize;

            // Left label
            CreateTextLabel(labelsParent, label, new Vector3(-halfBoard - offset, 0.01f, zPos), fontSize);
            // Right label
            CreateTextLabel(labelsParent, label, new Vector3(halfBoard + offset, 0.01f, zPos), fontSize);
        }
    }

    /// <summary>
    /// Create a 3D text label at the specified position.
    /// </summary>
    private void CreateTextLabel(GameObject parent, string text, Vector3 position, float size)
    {
        GameObject labelObj = new GameObject($"Label_{text}");
        labelObj.transform.parent = parent.transform;
        labelObj.transform.position = position;
        labelObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        TextMesh textMesh = labelObj.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = 40;
        textMesh.characterSize = size;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = new Color(0.3f, 0.2f, 0.1f);
        textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        // Set the font material
        MeshRenderer meshRend = labelObj.GetComponent<MeshRenderer>();
        if (meshRend != null)
        {
            meshRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>
    /// Remove the board from the scene.
    /// </summary>
    public void DestroyBoard()
    {
        if (boardParent != null)
        {
            Destroy(boardParent);
            boardParent = null;
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from events safely
        GameObject gm = GameObject.Find("GameManager");
        if (gm != null)
        {
            GameManager manager = gm.GetComponent<GameManager>();
            if (manager != null)
            {
                manager.OnGameStarted -= CreateBoard;
                manager.OnGameReset -= DestroyBoard;
            }
        }
    }
}
