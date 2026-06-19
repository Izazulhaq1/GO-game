using UnityEngine;

/// <summary>
/// Runtime project setup helper.
/// Can be used to validate that all required systems are present.
/// </summary>
public class ProjectSetup : MonoBehaviour
{
    /// <summary>
    /// Validate that all singleton managers exist.
    /// </summary>
    public static bool ValidateSetup()
    {
        bool valid = true;
        
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager not found!");
            valid = false;
        }
        if (BoardManager.Instance == null)
        {
            Debug.LogError("BoardManager not found!");
            valid = false;
        }
        if (MaterialFactory.Instance == null)
        {
            Debug.LogError("MaterialFactory not found!");
            valid = false;
        }
        if (AudioManager.Instance == null)
        {
            Debug.LogError("AudioManager not found!");
            valid = false;
        }
        if (UIManager.Instance == null)
        {
            Debug.LogError("UIManager not found!");
            valid = false;
        }
        if (BoardRenderer.Instance == null)
        {
            Debug.LogError("BoardRenderer not found!");
            valid = false;
        }
        if (StoneRenderer.Instance == null)
        {
            Debug.LogError("StoneRenderer not found!");
            valid = false;
        }
        if (StoneAnimator.Instance == null)
        {
            Debug.LogError("StoneAnimator not found!");
            valid = false;
        }
        if (AIPlayer.Instance == null)
        {
            Debug.LogError("AIPlayer not found!");
            valid = false;
        }
        if (ScoreCalculator.Instance == null)
        {
            Debug.LogError("ScoreCalculator not found!");
            valid = false;
        }

        if (valid)
            Debug.Log("All systems validated successfully!");
        
        return valid;
    }
}