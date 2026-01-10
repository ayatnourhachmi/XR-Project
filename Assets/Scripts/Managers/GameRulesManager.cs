using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages game rules, scoring, and win/lose conditions
/// This is a static class that tracks room status changes and applies game logic
/// </summary>
public static class GameRulesManager
{
    // Game state
    private static int _score = 0;
    private static bool _gameOver = false;
    private static bool _gameWon = false;
    private static float _allRoomsOkTimer = 0f; // Timer for win condition
    private static Dictionary<string, RoomStatusTracker> _roomTrackers = new Dictionary<string, RoomStatusTracker>();

    // Game rules configuration
    [System.Serializable]
    public class GameRules
    {
        [Header("Win Condition")]
        public bool enableWinCondition = true;
        public float allRoomsOkDuration = 60f;  // Keep all rooms OK for 60s to win

        [Header("Time Limits (seconds)")]
        public float criticalResolveTime = 30f;  // Time to fix Critical before penalty
        public float alertResolveTime = 60f;     // Time to fix Alert before penalty

        [Header("Score Rewards")]
        public int fixCriticalPoints = 100;      // Points for fixing Critical → OK/Alert
        public int fixAlertPoints = 50;          // Points for fixing Alert → OK
        public int preventCriticalPoints = 75;   // Points for fixing Alert before it becomes Critical

        [Header("Score Penalties")]
        public int criticalTimeoutPenalty = -50; // Penalty for not fixing Critical in time
        public int alertTimeoutPenalty = -25;    // Penalty for not fixing Alert in time

        [Header("Lose Conditions")]
        public bool criticalTimeoutCausesGameOver = true; // Critical room > 30s = GAME OVER
        public int maxSimultaneousCritical = 2;  // Lose if this many rooms are Critical at once
        public int minScore = -200;              // Lose if score drops below this
    }

    private static GameRules _rules = new GameRules();

    // Events for UI updates
    public static event System.Action<int> OnScoreChanged;
    public static event System.Action<string, int> OnPointsEarned; // message, points
    public static event System.Action<string> OnGameOver; // reason
    public static event System.Action<string> OnGameWon; // win message
    public static event System.Action<float, float> OnWinProgressChanged; // current time, target time

    /// <summary>
    /// Room status tracker to monitor time spent in each status
    /// </summary>
    private class RoomStatusTracker
    {
        public string roomId;
        public RoomStatus currentStatus;
        public float timeInStatus;
        public bool warningShown;

        public RoomStatusTracker(string id, RoomStatus status)
        {
            roomId = id;
            currentStatus = status;
            timeInStatus = 0f;
            warningShown = false;
        }
    }

    /// <summary>
    /// Initialize or reset the game
    /// </summary>
    public static void Initialize(GameRules customRules = null)
    {
        _score = 0;
        _gameOver = false;
        _gameWon = false;
        _allRoomsOkTimer = 0f;
        _roomTrackers.Clear();

        if (customRules != null)
            _rules = customRules;

        // Initialize trackers for all rooms
        foreach (var room in BuildingData.GetAllRooms())
        {
            if (room != null)
            {
                _roomTrackers[room.roomId] = new RoomStatusTracker(room.roomId, room.status);
            }
        }

        Debug.Log("🎮 GameRulesManager initialized");
        Debug.Log($"🏆 WIN: Keep all rooms OK for {_rules.allRoomsOkDuration}s");
        Debug.Log($"❌ LOSE: Critical room > {_rules.criticalResolveTime}s OR {_rules.maxSimultaneousCritical}+ critical at once");
        OnScoreChanged?.Invoke(_score);
    }

    /// <summary>
    /// Called every frame to update timers
    /// Call this from a MonoBehaviour's Update()
    /// </summary>
    public static void Update(float deltaTime)
    {
        if (_gameOver || _gameWon || !BuildingData.IsInitialized()) return;

        // Check if all rooms are OK
        bool allRoomsOk = true;
        foreach (var room in BuildingData.GetAllRooms())
        {
            if (room.status != RoomStatus.OK)
            {
                allRoomsOk = false;
                break;
            }
        }

        // Update win condition timer
        if (_rules.enableWinCondition)
        {
            if (allRoomsOk)
            {
                _allRoomsOkTimer += deltaTime;
                OnWinProgressChanged?.Invoke(_allRoomsOkTimer, _rules.allRoomsOkDuration);

                // Check win condition
                if (_allRoomsOkTimer >= _rules.allRoomsOkDuration)
                {
                    Win();
                    return;
                }
            }
            else
            {
                // Reset timer if any room is not OK
                if (_allRoomsOkTimer > 0f)
                {
                    Debug.Log($"⚠️ Win progress reset ({_allRoomsOkTimer:F1}s) - Room became Alert/Critical");
                }
                _allRoomsOkTimer = 0f;
                OnWinProgressChanged?.Invoke(0f, _rules.allRoomsOkDuration);
            }
        }

        // Update timers for each room
        foreach (var tracker in _roomTrackers.Values)
        {
            tracker.timeInStatus += deltaTime;

            // Check Critical timeout - GAME OVER if enabled
            if (tracker.currentStatus == RoomStatus.Critical)
            {
                if (tracker.timeInStatus >= _rules.criticalResolveTime)
                {
                    if (_rules.criticalTimeoutCausesGameOver && !tracker.warningShown)
                    {
                        tracker.warningShown = true;
                        GameOver($"ÉCHEC: {GetRoomName(tracker.roomId)} est resté CRITIQUE > {_rules.criticalResolveTime}s sans intervention!");
                        return;
                    }
                    else if (!tracker.warningShown)
                    {
                        tracker.warningShown = true;
                        ApplyPenalty($"Critical room timeout: {GetRoomName(tracker.roomId)}", _rules.criticalTimeoutPenalty);
                    }
                }
            }
            // Check Alert timeout
            else if (tracker.currentStatus == RoomStatus.Alert)
            {
                if (tracker.timeInStatus >= _rules.alertResolveTime && !tracker.warningShown)
                {
                    tracker.warningShown = true;
                    ApplyPenalty($"Alert room timeout: {GetRoomName(tracker.roomId)}", _rules.alertTimeoutPenalty);
                }
            }
        }

        // Check lose conditions
        CheckLoseConditions();
    }

    /// <summary>
    /// Called when a room's status changes
    /// </summary>
    public static void OnRoomStatusChanged(string roomId, RoomStatus oldStatus, RoomStatus newStatus)
    {
        if (_gameOver || _gameWon) return;

        // Get or create tracker
        if (!_roomTrackers.ContainsKey(roomId))
        {
            _roomTrackers[roomId] = new RoomStatusTracker(roomId, newStatus);
            return;
        }

        var tracker = _roomTrackers[roomId];
        float timeSpent = tracker.timeInStatus;

        // Award points based on status change
        string roomName = GetRoomName(roomId);

        // Fixed Critical
        if (oldStatus == RoomStatus.Critical && newStatus != RoomStatus.Critical)
        {
            if (timeSpent < _rules.criticalResolveTime)
            {
                AwardPoints($"Fixed critical room: {roomName} ({timeSpent:F1}s)", _rules.fixCriticalPoints);
            }
            else
            {
                AwardPoints($"Fixed critical room (late): {roomName}", _rules.fixCriticalPoints / 2);
            }
        }
        // Fixed Alert
        else if (oldStatus == RoomStatus.Alert && newStatus == RoomStatus.OK)
        {
            if (timeSpent < _rules.alertResolveTime)
            {
                AwardPoints($"Fixed alert room: {roomName} ({timeSpent:F1}s)", _rules.fixAlertPoints);
            }
            else
            {
                AwardPoints($"Fixed alert room (late): {roomName}", _rules.fixAlertPoints / 2);
            }
        }
        // Prevented Critical (fixed Alert before it became Critical)
        else if (oldStatus == RoomStatus.Alert && newStatus == RoomStatus.OK && timeSpent < _rules.alertResolveTime / 2)
        {
            AwardPoints($"Prevented critical: {roomName}", _rules.preventCriticalPoints);
        }

        // Update tracker
        tracker.currentStatus = newStatus;
        tracker.timeInStatus = 0f;
        tracker.warningShown = false;

        // Reset win timer if room became Alert/Critical
        if (newStatus != RoomStatus.OK && _allRoomsOkTimer > 0f)
        {
            Debug.Log($"⚠️ Win progress reset - {roomName} is now {newStatus}");
            _allRoomsOkTimer = 0f;
            OnWinProgressChanged?.Invoke(0f, _rules.allRoomsOkDuration);
        }

        // Check lose conditions
        CheckLoseConditions();
    }

    /// <summary>
    /// Award points to the player
    /// </summary>
    private static void AwardPoints(string message, int points)
    {
        _score += points;
        Debug.Log($"💰 +{points} points: {message}");
        OnScoreChanged?.Invoke(_score);
        OnPointsEarned?.Invoke(message, points);
    }

    /// <summary>
    /// Apply penalty to the player
    /// </summary>
    private static void ApplyPenalty(string message, int penalty)
    {
        _score += penalty; // penalty is already negative
        Debug.Log($"⚠️ {penalty} points: {message}");
        OnScoreChanged?.Invoke(_score);
        OnPointsEarned?.Invoke(message, penalty);
    }

    /// <summary>
    /// Check if lose conditions are met
    /// </summary>
    private static void CheckLoseConditions()
    {
        if (_gameOver || _gameWon) return;

        // Check simultaneous critical rooms
        int criticalCount = BuildingData.GetRoomCountByStatus(RoomStatus.Critical);
        if (criticalCount >= _rules.maxSimultaneousCritical)
        {
            GameOver($"ÉCHEC: {criticalCount} pièces CRITIQUES en même temps!");
            return;
        }

        // Check minimum score
        if (_score <= _rules.minScore)
        {
            GameOver($"ÉCHEC: Score tombé à {_score}!");
            return;
        }
    }

    /// <summary>
    /// Player wins the game
    /// </summary>
    private static void Win()
    {
        _gameWon = true;
        string winMessage = $"🏆 SUCCÈS! Toutes les pièces = OK pendant {_rules.allRoomsOkDuration}s! Score final: {_score}";
        Debug.Log(winMessage);
        OnGameWon?.Invoke(winMessage);
    }

    /// <summary>
    /// End the game
    /// </summary>
    private static void GameOver(string reason)
    {
        _gameOver = true;
        Debug.LogError($"🎮 {reason} - Score final: {_score}");
        OnGameOver?.Invoke(reason);
    }

    /// <summary>
    /// Get room display name by ID
    /// </summary>
    private static string GetRoomName(string roomId)
    {
        var room = BuildingData.GetRoom(roomId);
        return room?.displayName ?? roomId;
    }

    // Public getters
    public static int GetScore() => _score;
    public static bool IsGameOver() => _gameOver;
    public static bool IsGameWon() => _gameWon;
    public static float GetWinProgress() => _allRoomsOkTimer;
    public static float GetWinTarget() => _rules.allRoomsOkDuration;
    public static GameRules GetRules() => _rules;
    public static void SetRules(GameRules rules) => _rules = rules;

    /// <summary>
    /// Get time remaining for a room before timeout
    /// </summary>
    public static float GetTimeRemaining(string roomId)
    {
        if (!_roomTrackers.ContainsKey(roomId)) return 0f;

        var tracker = _roomTrackers[roomId];
        if (tracker.currentStatus == RoomStatus.Critical)
        {
            return Mathf.Max(0, _rules.criticalResolveTime - tracker.timeInStatus);
        }
        else if (tracker.currentStatus == RoomStatus.Alert)
        {
            return Mathf.Max(0, _rules.alertResolveTime - tracker.timeInStatus);
        }
        return 0f;
    }

    /// <summary>
    /// Reset the game
    /// </summary>
    public static void Reset()
    {
        Initialize(_rules);
    }
}