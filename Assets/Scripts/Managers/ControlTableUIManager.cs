using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class ControlTableUIManager : MonoBehaviour
{
    public static ControlTableUIManager Instance { get; private set; }

    [Header("UI Toolkit")]
    [SerializeField] private UIDocument uiDocument;

    private VisualElement root;
    private VisualElement roomSelectPanel;
    private VisualElement selectedRoomPanel;
    private VisualElement globalPanel;
    private Label selectedRoomLabel;
    private Label tempLabel, powerLabel, statusLabel;

    private Button tempPlusBtn, tempMinusBtn, powerPlusBtn, powerMinusBtn, emergencyButton;
    private Slider tempSlider, powerSlider;
    private Toggle autoToggle;
    private Button lightsButton, masterButton, alertsButton;

    private string _selectedRoomId = "";
    private List<string> _roomIds = new List<string>();
    private List<Button> _roomButtons = new List<Button>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        Debug.Log("🎮 ControlTable: Cursor unlocked");

        // Check if BuildingData is ready
        if (BuildingData.IsInitialized())
        {
            Debug.Log($"✅ BuildingData ready! {BuildingData.GetRoomCount()} rooms available");
            InitializeUI();
            BuildRoomList();
        }
        else
        {
            Debug.LogError("❌ BuildingData NOT initialized! Make sure DataManager runs in MainScene first.");
            StartCoroutine(WaitForBuildingData());
        }
    }

    private IEnumerator WaitForBuildingData()
    {
        Debug.Log("⏳ Waiting for BuildingData to initialize...");
        float timeout = 3f;

        while (timeout > 0f)
        {
            if (BuildingData.IsInitialized())
            {
                Debug.Log($"✅ BuildingData ready! {BuildingData.GetRoomCount()} rooms");
                InitializeUI();
                BuildRoomList();
                yield break;
            }
            timeout -= Time.deltaTime;
            yield return null;
        }

        Debug.LogError("❌ TIMEOUT: BuildingData never initialized!");
        Debug.LogError("❌ Make sure MainScene has a DataManager with rooms assigned!");
    }

    private void InitializeUI()
    {
        root = uiDocument.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("❌ UIDocument missing!");
            return;
        }

        Debug.Log("📋 Finding UI elements...");

        roomSelectPanel = root.Q<VisualElement>("RoomSelect");
        selectedRoomPanel = root.Q<VisualElement>("SelectedRoom");
        globalPanel = root.Q<VisualElement>("Global");
        selectedRoomLabel = root.Q<Label>("SelectedRoomLabel");
        tempLabel = root.Q<Label>("TempValue");
        powerLabel = root.Q<Label>("PowerValue");
        statusLabel = root.Q<Label>("StatusValue");
        emergencyButton = root.Q<Button>("EmergencyButton");

        tempPlusBtn = root.Q<Button>("TempPlusBtn");
        tempMinusBtn = root.Q<Button>("TempMinusBtn");
        powerPlusBtn = root.Q<Button>("PowerPlusBtn");
        powerMinusBtn = root.Q<Button>("PowerMinusBtn");
        tempSlider = root.Q<Slider>("TempSlider");
        powerSlider = root.Q<Slider>("PowerSlider");
        autoToggle = root.Q<Toggle>("AutoButton");

        lightsButton = root.Q<Button>("LightsButton");
        masterButton = root.Q<Button>("MasterButton");
        alertsButton = root.Q<Button>("AlertsButton");

        if (emergencyButton != null) emergencyButton.clicked += OnEmergencyShutdown;
        if (tempPlusBtn != null) tempPlusBtn.clicked += () => AdjustTemp(1f);
        if (tempMinusBtn != null) tempMinusBtn.clicked += () => AdjustTemp(-1f);
        if (powerPlusBtn != null) powerPlusBtn.clicked += () => AdjustPower(2f);
        if (powerMinusBtn != null) powerMinusBtn.clicked += () => AdjustPower(-2f);
        if (lightsButton != null) lightsButton.clicked += ToggleAllLights;
        if (masterButton != null) masterButton.clicked += OnMasterShutdown;
        if (alertsButton != null) alertsButton.clicked += ShowAlertsLog;

        if (tempSlider != null) tempSlider.RegisterValueChangedCallback(OnTempSliderChanged);
        if (powerSlider != null) powerSlider.RegisterValueChangedCallback(OnPowerSliderChanged);
        if (autoToggle != null) autoToggle.RegisterValueChangedCallback(OnAutoToggleChanged);

        Debug.Log("✅ UI elements initialized");
    }

    private void BuildRoomList()
    {
        _roomIds.Clear();
        var allRooms = BuildingData.GetAllRooms();

        Debug.Log($"🏠 Building room list from {allRooms.Count} rooms");

        foreach (var room in allRooms)
        {
            if (room != null && !string.IsNullOrEmpty(room.roomId))
            {
                _roomIds.Add(room.roomId);
                Debug.Log($"✅ Added room: '{room.displayName}' [ID: {room.roomId}]");
            }
        }

        Debug.Log($"🏠 Total rooms added: {_roomIds.Count}");
        RefreshRoomButtons();
    }

    private void RefreshRoomButtons()
    {
        if (roomSelectPanel == null)
        {
            Debug.LogError("❌ RoomSelect panel NULL!");
            return;
        }

        roomSelectPanel.Clear();
        _roomButtons.Clear();

        if (_roomIds.Count == 0)
        {
            var errorLabel = new Label("NO ROOMS AVAILABLE");
            errorLabel.style.color = Color.red;
            errorLabel.style.fontSize = 20;
            errorLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            roomSelectPanel.Add(errorLabel);
            Debug.LogWarning("⚠️ No rooms to display");
            return;
        }

        Debug.Log($"🔄 Creating {_roomIds.Count} room buttons...");

        foreach (var roomId in _roomIds)
        {
            var roomData = BuildingData.GetRoom(roomId);
            if (roomData == null) continue;

            var button = new Button(() => SelectRoom(roomId));
            button.text = roomData.displayName ?? "Unknown";
            button.name = $"RoomButton_{roomId}";
            button.style.width = 200;
            button.style.height = 40;
            UpdateButtonStatus(button, roomData.status);

            roomSelectPanel.Add(button);
            _roomButtons.Add(button);

            Debug.Log($"✅ Button created: '{roomData.displayName}'");
        }

        Debug.Log($"🎉 {_roomButtons.Count} room buttons created!");
    }

    private void UpdateAllRoomButtons()
    {
        foreach (var button in _roomButtons)
        {
            if (button != null && button.name.StartsWith("RoomButton_"))
            {
                var roomId = button.name.Replace("RoomButton_", "");
                var roomData = BuildingData.GetRoom(roomId);
                if (roomData != null)
                {
                    UpdateButtonStatus(button, roomData.status);
                }
            }
        }
    }

    private void UpdateButtonStatus(Button button, RoomStatus status)
    {
        button.style.backgroundColor = status switch
        {
            RoomStatus.OK => new Color(0.2f, 0.8f, 0.2f),
            RoomStatus.Alert => new Color(0.9f, 0.9f, 0.2f),
            RoomStatus.Critical => new Color(0.9f, 0.2f, 0.2f),
            _ => Color.white
        };
    }

    private void SelectRoom(string roomId)
    {
        _selectedRoomId = roomId;
        var roomData = BuildingData.GetRoom(roomId);
        if (roomData == null) return;

        Debug.Log($"📍 Selected room: {roomData.displayName}");

        if (selectedRoomLabel != null)
            selectedRoomLabel.text = $"{roomData.displayName} [{roomData.status}]";

        UpdateSelectedRoomDisplay(roomData);
        UpdateSliders(roomData);
    }

    private void UpdateSelectedRoomDisplay(RoomData data)
    {
        if (tempLabel != null) tempLabel.text = $"{data.temperature:F1}°C";
        if (powerLabel != null) powerLabel.text = $"{data.powerUsage:F1}kW";
        if (statusLabel != null) statusLabel.text = data.status.ToString();
    }

    private void UpdateSliders(RoomData data)
    {
        if (tempSlider != null) tempSlider.value = data.temperature;
        if (powerSlider != null) powerSlider.value = data.powerUsage;
    }

    private void AdjustTemp(float delta)
    {
        if (string.IsNullOrEmpty(_selectedRoomId)) return;

        var roomData = BuildingData.GetRoom(_selectedRoomId);
        if (roomData != null)
        {
            float newTemp = Mathf.Clamp(roomData.temperature + delta, 15f, 35f);
            BuildingData.UpdateRoomStatus(_selectedRoomId, temperature: newTemp);
        }
    }

    private void AdjustPower(float delta)
    {
        if (string.IsNullOrEmpty(_selectedRoomId)) return;

        var roomData = BuildingData.GetRoom(_selectedRoomId);
        if (roomData != null)
        {
            float newPower = Mathf.Clamp(roomData.powerUsage + delta, 0f, 20f);
            BuildingData.UpdateRoomStatus(_selectedRoomId, powerUsage: newPower);
        }
    }

    private void OnTempSliderChanged(ChangeEvent<float> evt)
    {
        if (string.IsNullOrEmpty(_selectedRoomId)) return;
        BuildingData.UpdateRoomStatus(_selectedRoomId, temperature: evt.newValue);
    }

    private void OnPowerSliderChanged(ChangeEvent<float> evt)
    {
        if (string.IsNullOrEmpty(_selectedRoomId)) return;
        BuildingData.UpdateRoomStatus(_selectedRoomId, powerUsage: evt.newValue);
    }

    private void OnAutoToggleChanged(ChangeEvent<bool> evt)
    {
        BuildingData.SimulateEnabled = evt.newValue;
        Debug.Log($"🔧 Auto mode: {(evt.newValue ? "ON" : "OFF")}");
    }

    private void ToggleAllLights()
    {
        Debug.Log("🌟 All building lights toggled");
    }

    private void OnMasterShutdown()
    {
        BuildingData.MasterShutdown();
    }

    private int GetActiveAlertCount()
    {
        int count = 0;
        foreach (var room in BuildingData.GetAllRooms())
        {
            if (room.status == RoomStatus.Alert || room.status == RoomStatus.Critical)
                count++;
        }
        return count;
    }

    private void UpdateAlertsButton()
    {
        if (alertsButton != null)
        {
            int count = GetActiveAlertCount();
            alertsButton.text = $"Alerts ({count})";
            alertsButton.style.backgroundColor = count > 0 ?
                new Color(0.9f, 0.3f, 0.3f) : new Color(0.4f, 0.4f, 0.5f);
        }
    }

    private void ShowAlertsLog()
    {
        int count = GetActiveAlertCount();
        string alerts = "";
        foreach (var room in BuildingData.GetAllRooms())
        {
            if (room.status == RoomStatus.Alert || room.status == RoomStatus.Critical)
                alerts += $"- {room.displayName}: {room.status}\n";
        }
        Debug.Log($"🚨 ACTIVE ALERTS ({count}):\n{alerts}");
    }

    private void OnEmergencyShutdown()
    {
        BuildingData.EmergencyShutdown();
        _selectedRoomId = "";
        Debug.Log("🚨 Emergency shutdown complete");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("🔙 ESC pressed - Returning to Main scene...");
            SceneManager.LoadScene("MainScene");
            return;
        }

        // TEST: Press T for diagnostics
        if (Input.GetKeyDown(KeyCode.T))
        {
            Debug.Log("=== DIAGNOSTICS (Press T) ===");
            Debug.Log($"BuildingData Initialized: {BuildingData.IsInitialized()}");
            Debug.Log($"Room Count: {BuildingData.GetRoomCount()}");
            Debug.Log($"Button Count: {_roomButtons.Count}");
            Debug.Log($"Selected Room: {_selectedRoomId}");

            foreach (var room in BuildingData.GetAllRooms())
            {
                Debug.Log($"  - {room.displayName}: {room.temperature:F1}°C, {room.powerUsage:F1}kW [{room.status}]");
            }
            Debug.Log("============================");
        }

        if (!BuildingData.IsInitialized()) return;

        // Update selected room display
        if (!string.IsNullOrEmpty(_selectedRoomId))
        {
            var roomData = BuildingData.GetRoom(_selectedRoomId);
            if (roomData != null)
            {
                UpdateSelectedRoomDisplay(roomData);
                UpdateSliders(roomData);
            }
        }

        UpdateAllRoomButtons();
        UpdateAlertsButton();
    }
}