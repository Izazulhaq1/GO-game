using UnityEngine;

/// <summary>
/// Controls the main camera to provide a nice 3D viewing angle.
/// </summary>
public class CameraController : MonoBehaviour
{
    private float orbitSpeed = 2f;
    private float orbitAngle = 0f;
    private float orbitRadius = 12f;
    private float orbitHeight = 14f;
    private float maxOrbitAmplitude = 8f;

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private float transitionSpeed = 3f;

    private bool isGameMode = false;
    private bool isTransitioning = false;

    private void Start()
    {
        // Fix camera rendering settings
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.18f, 0.22f);
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            // Remove any post processing
            RemovePostProcessing();
        }

        // Subscribe to game events
        StartCoroutine(SubscribeWhenReady());

        SetMenuPosition();
    }

    /// <summary>
    /// Wait for GameManager and subscribe.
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
            }
        }
    }

    /// <summary>
    /// Remove any post processing components that cause blur.
    /// </summary>
    private void RemovePostProcessing()
    {
        // Remove all components that can cause blur
        Component[] allComponents = GetComponents<Component>();
        foreach (Component comp in allComponents)
        {
            if (comp == null) continue;
            string typeName = comp.GetType().Name.ToLower();

            if (typeName.Contains("postprocess") ||
                typeName.Contains("bloom") ||
                typeName.Contains("blur") ||
                typeName.Contains("depthoffield") ||
                typeName.Contains("volume"))
            {
                Destroy(comp);
            }
        }
    }

    private void SetMenuPosition()
    {
        isGameMode = false;
        transform.position = new Vector3(0f, 12f, -8f);
        transform.LookAt(new Vector3(0f, 0f, 0f));
    }

    private void OnGameStarted()
{
    isGameMode = true;

    // Find board size safely
    int boardSize = 9;
    GameObject gm = GameObject.Find("GameManager");
    if (gm != null)
    {
        GameManager manager = gm.GetComponent<GameManager>();
        if (manager != null && manager.Logic != null)
        {
            boardSize = manager.Logic.BoardSize;
        }
    }

    // CHANGED: Made camera farther away so full board is visible
    float scaleFactor = boardSize / 9f;
    orbitRadius = 10f * scaleFactor;    // Was 8f, now 10f (farther back)
    orbitHeight = 13f * scaleFactor;    // Was 10f, now 13f (higher up)
    orbitAngle = 0f;

    isTransitioning = true;
}

    private void OnGameReset()
    {
        isGameMode = false;
        isTransitioning = true;
    }

    private void Update()
    {
        if (isGameMode)
        {
            orbitAngle += orbitSpeed * Time.deltaTime;
            float oscillation = Mathf.Sin(orbitAngle * Mathf.Deg2Rad * 0.5f) * maxOrbitAmplitude;

            float baseAngle = 220f;
            float currentAngle = (baseAngle + oscillation) * Mathf.Deg2Rad;

            targetPosition = new Vector3(
                Mathf.Cos(currentAngle) * orbitRadius * 0.3f,
                orbitHeight,
                Mathf.Sin(currentAngle) * orbitRadius * 0.3f - orbitRadius * 0.5f
            );

            targetRotation = Quaternion.LookRotation(-targetPosition + new Vector3(0f, -2f, 0f));
        }
        else
        {
            targetPosition = new Vector3(0f, 12f, -8f);
            targetRotation = Quaternion.LookRotation(new Vector3(0f, -12f, 8f).normalized);
        }

        if (isTransitioning)
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * transitionSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * transitionSpeed);

            if (Vector3.Distance(transform.position, targetPosition) < 0.05f)
            {
                isTransitioning = false;
            }
        }
        else if (isGameMode)
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * 2f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 2f);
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
            }
        }
    }
}