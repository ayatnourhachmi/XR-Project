using UnityEngine;
using TMPro;

public class RoomUIManager : MonoBehaviour
{
    public static RoomUIManager Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI tempText;
    [SerializeField] private TextMeshProUGUI powerText;
    [SerializeField] private TextMeshProUGUI statusText;

    private RoomView _currentRoom;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        panelRoot.SetActive(false);
    }

    private void Update()
    {
        // ESC to close
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
            return;
        }

        // I key to show (only if we have a valid room but panel is hidden)
        if (Input.GetKeyDown(KeyCode.I) && _currentRoom != null && !panelRoot.activeInHierarchy)
        {
            panelRoot.SetActive(true);
            UpdatePanelInstant();
            return;
        }

        // Existing update logic
        if (_currentRoom == null) return;

        var data = _currentRoom.Data;
        if (data == null) return;

        nameText.text = data.displayName;
        tempText.text = $"{data.temperature:0.0} °C";
        powerText.text = $"{data.powerUsage:0.0} kW";
        statusText.text = data.status.ToString();
    }

    public void ShowRoomPanel(RoomView roomView)
    {
        _currentRoom = roomView;
        panelRoot.SetActive(true);
        UpdatePanelInstant();
    }

    public void HideRoomPanel(RoomView roomView)
    {
        if (_currentRoom == roomView)
        {
            _currentRoom = null;
            panelRoot.SetActive(false);
        }
    }

    private void UpdatePanelInstant()
    {
        if (_currentRoom == null) return;

        var data = _currentRoom.Data;
        if (data == null) return;

        nameText.text = data.displayName;
        tempText.text = $"{data.temperature:0.0} °C";
        powerText.text = $"{data.powerUsage:0.0} kW";
        statusText.text = data.status.ToString();
    }

    public void ClosePanel()
    {
        _currentRoom = null;
        panelRoot.SetActive(false);
    }
}
