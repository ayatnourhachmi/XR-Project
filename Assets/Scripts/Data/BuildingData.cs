using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static class for managing building room data across scenes
/// No need for DontDestroyOnLoad or singleton pattern
/// </summary>
public static class BuildingData
{
    private static List<RoomData> _rooms = new List<RoomData>();
    private static Dictionary<string, RoomData> _roomsById = new Dictionary<string, RoomData>();
    private static bool _isInitialized = false;

    // Simulation settings
    public static bool SimulateEnabled { get; set; } = true;
    public static float TickInterval { get; set; } = 2f;
    public static float TemperatureDrift { get; set; } = 0.5f;
    public static float PowerDrift { get; set; } = 0.2f;

    // Status thresholds
    public const float TEMP_CRITICAL = 30f;
    public const float TEMP_ALERT = 26f;
    public const float POWER_CRITICAL = 15f;
    public const float POWER_ALERT = 10f;

    /// <summary>
    /// Initialize the building data with room configurations
    /// Call this from your MainScene's DataManager or GameManager
    /// </summary>
    public static void Initialize(List<RoomData> rooms)
    {
        if (_isInitialized)
        {
            Debug.LogWarning("⚠️ BuildingData already initialized. Skipping...");
            return;
        }

        _rooms.Clear();
        _roomsById.Clear();

        if (rooms == null || rooms.Count == 0)
        {
            Debug.LogError("❌ BuildingData.Initialize called with NULL or empty rooms list!");
            return;
        }

        foreach (var room in rooms)
        {
            if (room == null || string.IsNullOrEmpty(room.roomId))
            {
                Debug.LogWarning("⚠️ Skipping NULL or invalid room in initialization");
                continue;
            }

            if (_roomsById.ContainsKey(room.roomId))
            {
                Debug.LogWarning($"⚠️ Duplicate roomId '{room.roomId}' - skipping");
                continue;
            }

            _rooms.Add(room);
            _roomsById.Add(room.roomId, room);
        }

        _isInitialized = true;
        Debug.Log($"✅ BuildingData initialized with {_rooms.Count} rooms");
        Debug.Log($"📊 Status Thresholds: OK ≤26°C/10kW | ALERT >26°C/10kW | CRITICAL >30°C/15kW");

        // Log each room for verification
        foreach (var room in _rooms)
        {
            Debug.Log($"  📍 Room: '{room.displayName}' [ID: {room.roomId}] - Temp: {room.temperature}°C, Power: {room.powerUsage}kW");
        }
    }

    /// <summary>
    /// Get a specific room by ID
    /// </summary>
    public static RoomData GetRoom(string roomId)
    {
        if (!_isInitialized)
        {
            Debug.LogWarning("⚠️ BuildingData not initialized! Call Initialize() first.");
            return null;
        }

        if (_roomsById.TryGetValue(roomId, out var room))
        {
            return room;
        }

        Debug.LogWarning($"⚠️ Room '{roomId}' not found");
        return null;
    }

    /// <summary>
    /// Get all rooms
    /// </summary>
    public static IReadOnlyList<RoomData> GetAllRooms()
    {
        if (!_isInitialized)
        {
            Debug.LogWarning("⚠️ BuildingData not initialized! Call Initialize() first.");
            return new List<RoomData>();
        }

        return _rooms.AsReadOnly();
    }

    /// <summary>
    /// Calculate status based on temperature and power values
    /// </summary>
    private static RoomStatus CalculateStatus(float temperature, float powerUsage)
    {
        // Critical if either value is in critical range
        if (temperature > TEMP_CRITICAL || powerUsage > POWER_CRITICAL)
        {
            return RoomStatus.Critical;
        }
        // Alert if either value is in alert range
        else if (temperature > TEMP_ALERT || powerUsage > POWER_ALERT)
        {
            return RoomStatus.Alert;
        }
        // Otherwise OK
        else
        {
            return RoomStatus.OK;
        }
    }

    /// <summary>
    /// Update room status - automatically calculates status based on values
    /// </summary>
    public static void UpdateRoomStatus(
        string roomId,
        float? temperature = null,
        float? powerUsage = null,
        RoomStatus? status = null)
    {
        var room = GetRoom(roomId);
        if (room == null) return;

        RoomStatus oldStatus = room.status;

        // Update values if provided
        if (temperature.HasValue) room.temperature = temperature.Value;
        if (powerUsage.HasValue) room.powerUsage = powerUsage.Value;

        // ALWAYS calculate new status based on current values (unless explicitly overridden)
        RoomStatus newStatus;
        if (status.HasValue)
        {
            // Explicit status override
            newStatus = status.Value;
        }
        else
        {
            // Auto-calculate based on current temperature and power
            newStatus = CalculateStatus(room.temperature, room.powerUsage);
        }

        room.status = newStatus;

        // Notify GameRulesManager if status changed
        if (oldStatus != newStatus)
        {
            Debug.Log($"🔄 {room.displayName}: Status changed {oldStatus} → {newStatus} (Temp: {room.temperature:F1}°C, Power: {room.powerUsage:F1}kW)");
            GameRulesManager.OnRoomStatusChanged(roomId, oldStatus, newStatus);
        }
        else
        {
            // Debug log even when status doesn't change
            Debug.Log($"📊 {room.displayName}: Updated (Temp: {room.temperature:F1}°C, Power: {room.powerUsage:F1}kW, Status: {room.status})");
        }
    }

    /// <summary>
    /// Simulate one tick of building data changes
    /// Call this from Update() in a MonoBehaviour
    /// </summary>
    public static void SimulateTick()
    {
        if (!_isInitialized || !SimulateEnabled) return;

        foreach (var room in _rooms)
        {
            if (room == null) continue;

            RoomStatus oldStatus = room.status;

            // Random drift
            room.temperature += Random.Range(-TemperatureDrift, TemperatureDrift);
            room.powerUsage += Random.Range(-PowerDrift, PowerDrift);

            // Clamp
            room.temperature = Mathf.Clamp(room.temperature, 15f, 35f);
            room.powerUsage = Mathf.Clamp(room.powerUsage, 0f, 20f);

            // Calculate status based on values
            room.status = CalculateStatus(room.temperature, room.powerUsage);

            // Notify if status changed
            if (oldStatus != room.status)
            {
                GameRulesManager.OnRoomStatusChanged(room.roomId, oldStatus, room.status);
            }
        }
    }

    /// <summary>
    /// Check if BuildingData is ready to use
    /// </summary>
    public static bool IsInitialized()
    {
        return _isInitialized && _rooms.Count > 0;
    }

    /// <summary>
    /// Reset all data (useful for testing or restarting)
    /// </summary>
    public static void Reset()
    {
        _rooms.Clear();
        _roomsById.Clear();
        _isInitialized = false;
        Debug.Log("🔄 BuildingData reset");
    }

    /// <summary>
    /// Get count of rooms
    /// </summary>
    public static int GetRoomCount()
    {
        return _rooms.Count;
    }

    /// <summary>
    /// Get count of rooms by status
    /// </summary>
    public static int GetRoomCountByStatus(RoomStatus status)
    {
        int count = 0;
        foreach (var room in _rooms)
        {
            if (room != null && room.status == status)
                count++;
        }
        return count;
    }

    /// <summary>
    /// TEST: Manually trigger status recalculation for all rooms
    /// Useful for debugging
    /// </summary>
    public static void RecalculateAllStatuses()
    {
        Debug.Log("🔄 Recalculating all room statuses...");
        foreach (var room in _rooms)
        {
            if (room != null)
            {
                RoomStatus oldStatus = room.status;
                RoomStatus newStatus = CalculateStatus(room.temperature, room.powerUsage);

                if (oldStatus != newStatus)
                {
                    room.status = newStatus;
                    Debug.Log($"🔄 {room.displayName}: {oldStatus} → {newStatus} (Temp: {room.temperature:F1}°C, Power: {room.powerUsage:F1}kW)");
                    GameRulesManager.OnRoomStatusChanged(room.roomId, oldStatus, newStatus);
                }
                else
                {
                    Debug.Log($"✓ {room.displayName}: {room.status} (Temp: {room.temperature:F1}°C, Power: {room.powerUsage:F1}kW)");
                }
            }
        }
    }

    /// <summary>
    /// Emergency shutdown - reset all rooms to safe state
    /// </summary>
    public static void EmergencyShutdown()
    {
        Debug.Log("🚨 EMERGENCY SHUTDOWN INITIATED");
        foreach (var room in _rooms)
        {
            if (room != null)
            {
                UpdateRoomStatus(room.roomId, temperature: 20f, powerUsage: 0f);
            }
        }
    }

    /// <summary>
    /// Master shutdown - turn off all power
    /// </summary>
    public static void MasterShutdown()
    {
        Debug.Log("🔴 MASTER SHUTDOWN - All systems OFF");
        foreach (var room in _rooms)
        {
            if (room != null)
            {
                UpdateRoomStatus(room.roomId, powerUsage: 0f);
            }
        }
    }
}