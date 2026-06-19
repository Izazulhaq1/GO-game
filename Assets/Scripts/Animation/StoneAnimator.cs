using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Handles smooth animations for stone placement and capture.
/// - Placement: stone drops from above and settles into position
/// - Capture: stones shrink and fade out before being destroyed
/// </summary>
public class StoneAnimator : MonoBehaviour
{
    public static StoneAnimator Instance { get; private set; }

    // Animation parameters
    private float placementDuration = 0.3f;
    private float placementDropHeight = 2f;
    private float captureDuration = 0.4f;
    private float bounceIntensity = 0.05f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// Animate a stone being placed on the board.
    /// Stone drops from above with a slight bounce.
    /// </summary>
    public void AnimatePlacement(GameObject stone, float targetY)
    {
        if (stone == null) return;
        StartCoroutine(PlacementCoroutine(stone, targetY));
    }

    /// <summary>
    /// Animate a stone being captured (removed from board).
    /// Stone shrinks and sinks into the board.
    /// </summary>
    public void AnimateCapture(GameObject stone)
    {
        if (stone == null) return;
        StartCoroutine(CaptureCoroutine(stone));
    }

    /// <summary>
    /// Coroutine for smooth stone placement animation.
    /// Uses an ease-out bounce curve for natural feel.
    /// </summary>
    private IEnumerator PlacementCoroutine(GameObject stone, float targetY)
    {
        if (stone == null) yield break;

        Vector3 targetPos = stone.transform.position;
        Vector3 startPos = targetPos + Vector3.up * placementDropHeight;
        Vector3 targetScale = stone.transform.localScale;
        
        stone.transform.position = startPos;
        stone.transform.localScale = targetScale * 0.1f; // Start small

        float elapsed = 0f;

        while (elapsed < placementDuration && stone != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / placementDuration;
            
            // Ease out cubic for smooth deceleration
            float easeT = 1f - Mathf.Pow(1f - t, 3f);
            
            // Position with slight bounce
            float bounceOffset = Mathf.Sin(t * Mathf.PI * 2f) * bounceIntensity * (1f - t);
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, easeT);
            currentPos.y += bounceOffset;
            
            stone.transform.position = currentPos;
            
            // Scale up
            float scaleT = Mathf.Min(1f, t * 2f); // Scale reaches full size halfway through
            stone.transform.localScale = Vector3.Lerp(targetScale * 0.1f, targetScale, EaseOutBack(scaleT));

            yield return null;
        }

        // Ensure final position and scale
        if (stone != null)
        {
            stone.transform.position = targetPos;
            stone.transform.localScale = targetScale;
        }
    }

    /// <summary>
    /// Coroutine for smooth stone capture animation.
    /// Stone shrinks and fades before being destroyed.
    /// </summary>
    private IEnumerator CaptureCoroutine(GameObject stone)
    {
        if (stone == null) yield break;

        Vector3 startScale = stone.transform.localScale;
        Vector3 startPos = stone.transform.position;
        float elapsed = 0f;

        while (elapsed < captureDuration && stone != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / captureDuration;
            
            // Ease in cubic for accelerating shrink
            float easeT = t * t * t;
            
            // Shrink
            stone.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, easeT);
            
            // Sink slightly
            stone.transform.position = startPos + Vector3.down * (easeT * 0.3f);

            // Spin slightly for visual interest
            stone.transform.Rotate(Vector3.up, 360f * Time.deltaTime);

            yield return null;
        }

        // Destroy the stone
        if (stone != null)
        {
            Destroy(stone);
        }
    }

    /// <summary>
    /// Ease-out back easing function (slight overshoot for "pop" effect).
    /// </summary>
    private float EaseOutBack(float t)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}