using UnityEngine;

public enum RoomStatus
{
    OK,
    Alert,
    Critical
}

[CreateAssetMenu(
    fileName = "RoomData",
    menuName = "Building/Room Data",
    order = 0)]
public class RoomData : ScriptableObject
{
    [Header("Identity")]
    public string roomId;         // e.g. "server"
    public string displayName;    // e.g. "Server Room"

    [Header("Live values")]
    public float temperature;     // °C
    public float powerUsage;      // kW

    [Header("Status")]
    public RoomStatus status;     // OK / Alert / Critical
}
