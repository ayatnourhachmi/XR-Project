using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// DataManager now acts as an initializer and simulator
/// The actual data lives in the static BuildingData class
/// </summary>
public class DataManager : MonoBehaviour
{
    [Header("Rooms Configuration")]
    [SerializeField] private List<RoomData> rooms = new List<RoomData>();

    [Header("Simulation Settings")]
    [SerializeField] private bool simulate = true;
    [SerializeField] private float tickIntervalSeconds = 2f;
    [SerializeField] private float temperatureDrift = 0.5f;
    [SerializeField] private float powerDrift = 0.2f;

    private float _timer;

    private void Awake()
    {
        Debug.Log("🏢 DataManager: Initializing BuildingData...");

        // Initialize the static BuildingData class
        BuildingData.Initialize(rooms);

        // Apply simulation settings
        BuildingData.SimulateEnabled = simulate;
        BuildingData.TickInterval = tickIntervalSeconds;
        BuildingData.TemperatureDrift = temperatureDrift;
        BuildingData.PowerDrift = powerDrift;

        if (BuildingData.IsInitialized())
        {
            Debug.Log($"✅ BuildingData ready with {BuildingData.GetRoomCount()} rooms");
        }
        else
        {
            Debug.LogError("❌ BuildingData failed to initialize! Check rooms list in Inspector.");
        }
    }

    private void Update()
    {
        if (!simulate || !BuildingData.IsInitialized())
            return;

        _timer += Time.deltaTime;
        if (_timer >= tickIntervalSeconds)
        {
            _timer = 0f;
            BuildingData.SimulateTick();
        }
    }

    // Optional: Expose settings changes at runtime
    public void SetSimulationEnabled(bool enabled)
    {
        simulate = enabled;
        BuildingData.SimulateEnabled = enabled;
        Debug.Log($"🔧 Simulation {(enabled ? "ENABLED" : "DISABLED")}");
    }
}