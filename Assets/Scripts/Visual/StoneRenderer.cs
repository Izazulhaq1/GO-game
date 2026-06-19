using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the rendering of Go stones on the board.
/// Creates, positions, and removes stone GameObjects.
/// </summary>
public class StoneRenderer : MonoBehaviour
{
    public static StoneRenderer Instance { get; private set; }

    private GameObject stonesParent;
    private Dictionary<BoardPosition, GameObject> stoneObjects;
    private GameObject hoverIndicator;

    // Stone size - made bigger so they are clearly visible
    private float stoneRadius = 0.42f;
    private float stoneHeight = 0.16f;
    private float stoneYPosition = 0.22f;  // Changed: above the lines

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        stoneObjects = new Dictionary<BoardPosition, GameObject>();
    }

    private void Start()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    /// <summary>
    /// Subscribe to events after managers are ready.
    /// </summary>
    private System.Collections.IEnumerator SubscribeWhenReady()
    {
        yield return null;

        GameObject gm = GameObject.Find("GameManager");
        if (gm != null)
        {
            GameManager manager = gm.GetComponent<GameManager>();
            if (manager != null)
            {
                manager.OnGameStarted += OnGameStarted;
                manager.OnGameReset += OnGameReset;
                manager.OnStonePlaced += OnStonePlaced;
                manager.OnStonesCaptured += OnStonesCaptured;
                manager.OnHoverPosition += OnHoverPosition;
            }
        }
    }

    private void OnGameStarted()
    {
        CleanupStones();
        stonesParent = new GameObject("StonesParent");
        CreateHoverIndicator();
    }

    private void OnGameReset()
    {
        CleanupStones();
    }

    private void OnStonePlaced(int x, int y, StoneColor color)
    {
        BoardPosition pos = new BoardPosition(x, y);

        if (stoneObjects.ContainsKey(pos))
        {
            Destroy(stoneObjects[pos]);
            stoneObjects.Remove(pos);
        }

        GameObject stone = CreateStoneObject(x, y, color);
        stoneObjects[pos] = stone;

        // Animate placement
        GameObject animObj = GameObject.Find("StoneAnimator");
        if (animObj != null)
        {
            StoneAnimator animator = animObj.GetComponent<StoneAnimator>();
            if (animator != null)
            {
                animator.AnimatePlacement(stone, stoneYPosition);
            }
        }
    }

    private void OnStonesCaptured(List<BoardPosition> captured)
    {
        foreach (BoardPosition pos in captured)
        {
            if (stoneObjects.ContainsKey(pos))
            {
                GameObject stone = stoneObjects[pos];

                GameObject animObj = GameObject.Find("StoneAnimator");
                if (animObj != null)
                {
                    StoneAnimator animator = animObj.GetComponent<StoneAnimator>();
                    if (animator != null)
                    {
                        animator.AnimateCapture(stone);
                    }
                    else
                    {
                        Destroy(stone);
                    }
                }
                else
                {
                    Destroy(stone);
                }

                stoneObjects.Remove(pos);
            }
        }
    }

    private void OnHoverPosition(int x, int y)
    {
        if (hoverIndicator == null) return;

        GameObject gmObj = GameObject.Find("GameManager");
        if (gmObj == null) { hoverIndicator.SetActive(false); return; }

        GameManager gm = gmObj.GetComponent<GameManager>();
        if (gm == null || gm.Logic == null) { hoverIndicator.SetActive(false); return; }

        if (x < 0 || y < 0)
        {
            hoverIndicator.SetActive(false);
            return;
        }

        if (gm.Logic.Board[x, y] != StoneColor.Empty)
        {
            hoverIndicator.SetActive(false);
            return;
        }

        if (gm.CurrentMode == GameMode.PlayerVsAI &&
            gm.Logic.CurrentPlayer != StoneColor.Black)
        {
            hoverIndicator.SetActive(false);
            return;
        }

        // Get world position
        GameObject bmObj = GameObject.Find("BoardManager");
        if (bmObj == null) { hoverIndicator.SetActive(false); return; }

        BoardManager bm = bmObj.GetComponent<BoardManager>();
        if (bm == null) { hoverIndicator.SetActive(false); return; }

        Vector3 worldPos = bm.BoardToWorldPosition(x, y, stoneYPosition);
        hoverIndicator.transform.position = worldPos;
        hoverIndicator.SetActive(true);

        Renderer rend = hoverIndicator.GetComponent<Renderer>();
        if (rend != null && MaterialFactory.Instance != null)
        {
            BoardPosition pos = new BoardPosition(x, y);
            if (gm.Logic.IsValidMove(pos, gm.Logic.CurrentPlayer))
            {
                rend.material = MaterialFactory.Instance.HoverValidMaterial;
            }
            else
            {
                rend.material = MaterialFactory.Instance.HoverInvalidMaterial;
            }
        }
    }

    /// <summary>
    /// Create a 3D stone at the specified board position.
    /// </summary>
    private GameObject CreateStoneObject(int x, int y, StoneColor color)
    {
        GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stone.name = $"Stone_{color}_{x}_{y}";

        if (stonesParent != null)
            stone.transform.parent = stonesParent.transform;

        // Get world position
        Vector3 worldPos = Vector3.zero;
        GameObject bmObj = GameObject.Find("BoardManager");
        if (bmObj != null)
        {
            BoardManager bm = bmObj.GetComponent<BoardManager>();
            if (bm != null)
            {
                worldPos = bm.BoardToWorldPosition(x, y, stoneYPosition);
            }
        }

        stone.transform.position = worldPos;

        // Scale: flatten sphere to look like a Go stone
        stone.transform.localScale = new Vector3(
            stoneRadius * 2f,
            stoneHeight,
            stoneRadius * 2f
        );

        // Apply material
        Renderer rend = stone.GetComponent<Renderer>();
        if (rend != null && MaterialFactory.Instance != null)
        {
            rend.material = MaterialFactory.Instance.GetStoneMaterial(color);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rend.receiveShadows = true;
        }

        // Remove collider
        Collider col = stone.GetComponent<Collider>();
        if (col != null) Destroy(col);

        return stone;
    }

    /// <summary>
    /// Create the hover indicator.
    /// </summary>
    private void CreateHoverIndicator()
    {
        if (hoverIndicator != null) Destroy(hoverIndicator);

        hoverIndicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hoverIndicator.name = "HoverIndicator";
        hoverIndicator.transform.localScale = new Vector3(
            stoneRadius * 2f,
            stoneHeight,
            stoneRadius * 2f
        );

        Renderer rend = hoverIndicator.GetComponent<Renderer>();
        if (rend != null && MaterialFactory.Instance != null)
        {
            rend.material = MaterialFactory.Instance.HoverValidMaterial;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Collider col = hoverIndicator.GetComponent<Collider>();
        if (col != null) Destroy(col);

        hoverIndicator.SetActive(false);
    }

    private void CleanupStones()
    {
        if (stonesParent != null) Destroy(stonesParent);
        stoneObjects?.Clear();

        if (hoverIndicator != null)
        {
            Destroy(hoverIndicator);
            hoverIndicator = null;
        }
    }

    private void OnDestroy()
    {
        GameObject gm = GameObject.Find("GameManager");
        if (gm != null)
        {
            GameManager manager = gm.GetComponent<GameManager>();
            if (manager != null)
            {
                manager.OnGameStarted -= OnGameStarted;
                manager.OnGameReset -= OnGameReset;
                manager.OnStonePlaced -= OnStonePlaced;
                manager.OnStonesCaptured -= OnStonesCaptured;
                manager.OnHoverPosition -= OnHoverPosition;
            }
        }
    }
}