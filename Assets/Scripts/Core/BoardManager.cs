using UnityEngine;

/// <summary>
/// Manages the physical board interaction layer.
/// Handles raycasting from mouse to board, detecting clicks and hovers.
/// Bridges between Unity input and GameManager.
/// </summary>
public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance { get; private set; }

    // Board dimensions and positioning
    private float boardWorldSize;
    private float cellSize;
    private int boardSize;
    private Vector3 boardOrigin;
    private bool boardReady = false;

    // Reference to the board collider
    private GameObject boardCollider;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Subscribe to game events after managers are initialized
        StartCoroutine(SubscribeWhenReady());
    }

    /// <summary>
    /// Wait for GameManager to be ready and subscribe.
    /// </summary>
    private System.Collections.IEnumerator SubscribeWhenReady()
    {
        yield return null; // Wait one frame

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStarted += OnGameStarted;
            GameManager.Instance.OnGameReset += OnGameReset;
        }
        else
        {
            Debug.LogError("BoardManager: GameManager.Instance is null!");
        }
    }

    /// <summary>
    /// Called when a new game starts. Sets up the input collider.
    /// </summary>
    private void OnGameStarted()
    {
        boardSize = GameManager.Instance.Logic.BoardSize;
        
        // Calculate board dimensions
        // The visual board occupies a square area. Each cell is 1 unit.
        cellSize = 1.0f;
        boardWorldSize = (boardSize - 1) * cellSize;
        boardOrigin = new Vector3(-boardWorldSize / 2f, 0f, -boardWorldSize / 2f);

        CreateBoardCollider();
        boardReady = true;
    }

    /// <summary>
    /// Called when the game is reset or returned to menu.
    /// </summary>
    private void OnGameReset()
    {
        boardReady = false;
        if (boardCollider != null)
        {
            Destroy(boardCollider);
        }
    }

    /// <summary>
    /// Creates an invisible collider over the board for mouse input detection.
    /// </summary>
    private void CreateBoardCollider()
    {
        if (boardCollider != null) Destroy(boardCollider);

        boardCollider = new GameObject("BoardInputCollider");
        boardCollider.transform.position = new Vector3(0f, 0.01f, 0f);
        
        BoxCollider collider = boardCollider.AddComponent<BoxCollider>();
        float margin = cellSize * 0.6f;
        collider.size = new Vector3(boardWorldSize + margin * 2, 0.1f, boardWorldSize + margin * 2);
        collider.center = Vector3.zero;
        
        // Set to a specific layer for raycasting
        boardCollider.layer = 0;
    }

    private void Update()
    {
        if (!boardReady || !GameManager.Instance.IsGameActive) return;

        HandleMouseInput();
    }

    /// <summary>
    /// Handle mouse input for hovering and clicking on the board.
    /// </summary>
    private void HandleMouseInput()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            // Convert world position to board coordinates
            Vector3 localPos = hit.point;
            
            float fx = (localPos.x - boardOrigin.x) / cellSize;
            float fy = (localPos.z - boardOrigin.z) / cellSize;

            int x = Mathf.RoundToInt(fx);
            int y = Mathf.RoundToInt(fy);

            // Check if within bounds
            if (x >= 0 && x < boardSize && y >= 0 && y < boardSize)
            {
                GameManager.Instance.SetHoverPosition(x, y);

                if (Input.GetMouseButtonDown(0))
                {
                    GameManager.Instance.HandleBoardClick(x, y);
                }
            }
            else
            {
                GameManager.Instance.ClearHover();
            }
        }
        else
        {
            GameManager.Instance.ClearHover();
        }
    }

    /// <summary>
    /// Convert board coordinates (grid indices) to world position.
    /// </summary>
    public Vector3 BoardToWorldPosition(int x, int y, float heightOffset = 0f)
    {
        return new Vector3(
            boardOrigin.x + x * cellSize,
            heightOffset,
            boardOrigin.z + y * cellSize
        );
    }

    /// <summary>
    /// Get the cell size for this board configuration.
    /// </summary>
    public float GetCellSize()
    {
        return cellSize;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStarted -= OnGameStarted;
            GameManager.Instance.OnGameReset -= OnGameReset;
        }
    }
}