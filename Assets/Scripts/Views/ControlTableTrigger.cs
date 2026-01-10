using UnityEngine;
using UnityEngine.SceneManagement;

public class ControlTableTrigger : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private Transform player; // DRAG YOUR PLAYER HERE ⚠️
    [SerializeField] private float interactionDistance = 3f;

    [Header("UI")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TMPro.TextMeshProUGUI promptText;

    private bool playerInRange = false;

    void Start()
    {
        // Start HIDDEN
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    void Update()
    {
        CheckPlayerProximity();
    }

    void CheckPlayerProximity()
    {
        if (player == null)
        {
            Debug.LogError("❌ Player not assigned to ControlTableTrigger!");
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);
        bool inRangeThisFrame = distance <= interactionDistance;

        // Show/hide ONLY when state CHANGES
        if (inRangeThisFrame != playerInRange)
        {
            playerInRange = inRangeThisFrame;

            if (playerInRange)
            {
                ShowPrompt();
            }
            else
            {
                HidePrompt();
            }
        }

        // C key ONLY when in range
        if (playerInRange && Input.GetKeyDown(KeyCode.C))
        {
            Debug.Log($"✅ Switching to ControlTableScene (distance: {distance:F1}m)");
            SceneManager.LoadScene("ControlTableScene");
        }
    }

    void ShowPrompt()
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(true);
        if (promptText != null) promptText.text = "Press C to Control Table";
        Debug.Log("📍 Player entered interaction range");
    }

    void HidePrompt()
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(false);
        Debug.Log("📍 Player left interaction range");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = playerInRange ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
