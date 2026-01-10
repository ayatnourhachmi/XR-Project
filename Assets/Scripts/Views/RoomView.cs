using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RoomView : MonoBehaviour
{
    [SerializeField] private string roomId;   // e.g. "office"

    public string RoomId => roomId;
    public RoomData Data => BuildingData.GetRoom(roomId);

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"ENTER trigger {roomId} by {other.name}, tag={other.tag}");
        if (!other.CompareTag("Player")) return;

        RoomUIManager.Instance.ShowRoomPanel(this);
    }

    private void OnTriggerExit(Collider other)
    {
        Debug.Log($"EXIT trigger {roomId} by {other.name}, tag={other.tag}");
        if (!other.CompareTag("Player")) return;

        RoomUIManager.Instance.HideRoomPanel(this);
    }

}