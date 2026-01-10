using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// MonoBehaviour wrapper for GameRulesManager
/// Attach this to a GameObject in your MainScene
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Rules Configuration")]
    [SerializeField] private GameRulesConfig rulesConfig;

    [Header("UI References (Optional)")]
    [SerializeField] private TMPro.TextMeshProUGUI scoreText;
    [SerializeField] private TMPro.TextMeshProUGUI messageText;
    [SerializeField] private TMPro.TextMeshProUGUI winProgressText;
    [SerializeField] private UnityEngine.UI.Slider winProgressSlider;

    private float messageTimer = 0f;

    [System.Serializable]
    public class GameRulesConfig
    {
        [Header("Win Condition")]
        public bool enableWinCondition = true;
        public float allRoomsOkDuration = 60f;

        [Header("Time Limits (seconds)")]
        public float criticalResolveTime = 30f;
        public float alertResolveTime = 60f;

        [Header("Score Rewards")]
        public int fixCriticalPoints = 100;
        public int fixAlertPoints = 50;
        public int preventCriticalPoints = 75;

        [Header("Score Penalties")]
        public int criticalTimeoutPenalty = -50;
        public int alertTimeoutPenalty = -25;

        [Header("Lose Conditions")]
        public bool criticalTimeoutCausesGameOver = true;
        public int maxSimultaneousCritical = 2;
        public int minScore = -200;

        public GameRulesManager.GameRules ToGameRules()
        {
            return new GameRulesManager.GameRules
            {
                enableWinCondition = enableWinCondition,
                allRoomsOkDuration = allRoomsOkDuration,
                criticalResolveTime = criticalResolveTime,
                alertResolveTime = alertResolveTime,
                fixCriticalPoints = fixCriticalPoints,
                fixAlertPoints = fixAlertPoints,
                preventCriticalPoints = preventCriticalPoints,
                criticalTimeoutPenalty = criticalTimeoutPenalty,
                alertTimeoutPenalty = alertTimeoutPenalty,
                criticalTimeoutCausesGameOver = criticalTimeoutCausesGameOver,
                maxSimultaneousCritical = maxSimultaneousCritical,
                minScore = minScore
            };
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Subscribe to events
        GameRulesManager.OnScoreChanged += UpdateScoreUI;
        GameRulesManager.OnPointsEarned += ShowPointsMessage;
        GameRulesManager.OnGameOver += HandleGameOver;
        GameRulesManager.OnGameWon += HandleGameWon;
        GameRulesManager.OnWinProgressChanged += UpdateWinProgress;
    }

    private void Start()
    {
        // Wait for BuildingData to initialize
        if (BuildingData.IsInitialized())
        {
            InitializeGame();
        }
        else
        {
            Invoke(nameof(InitializeGame), 0.5f);
        }
    }

    private void InitializeGame()
    {
        // Initialize game rules
        var rules = rulesConfig != null ? rulesConfig.ToGameRules() : null;
        GameRulesManager.Initialize(rules);

        Debug.Log("🎮 GameManager: Game initialized!");
        Debug.Log($"🏆 WIN: All rooms OK for {rulesConfig.allRoomsOkDuration}s");
        Debug.Log($"📋 Rules: Fix Critical in {rulesConfig.criticalResolveTime}s = {rulesConfig.fixCriticalPoints} pts");
        Debug.Log($"📋 Rules: Fix Alert in {rulesConfig.alertResolveTime}s = {rulesConfig.fixAlertPoints} pts");
        Debug.Log($"❌ LOSE: Critical > {rulesConfig.criticalResolveTime}s OR {rulesConfig.maxSimultaneousCritical}+ critical at once");
    }

    private void Update()
    {
        // Update game rules manager
        GameRulesManager.Update(Time.deltaTime);

        // Update message timer
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null)
            {
                messageText.text = "";
            }
        }

        // Test controls
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
    }

    private void UpdateScoreUI(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score}";
        }
        Debug.Log($"💰 Current Score: {score}");
    }

    private void ShowPointsMessage(string message, int points)
    {
        if (messageText != null)
        {
            string prefix = points > 0 ? "+" : "";
            messageText.text = $"{prefix}{points} - {message}";
            messageTimer = 3f; // Show for 3 seconds
        }
    }

    private void UpdateWinProgress(float current, float target)
    {
        if (winProgressSlider != null)
        {
            winProgressSlider.maxValue = target;
            winProgressSlider.value = current;
        }

        if (winProgressText != null)
        {
            if (current > 0f)
            {
                winProgressText.text = $"🏆 Win Progress: {current:F1}s / {target:F0}s";
            }
            else
            {
                winProgressText.text = "Keep all rooms OK to win!";
            }
        }
    }

    private void HandleGameWon(string message)
    {
        Debug.Log($"🎉 {message}");

        if (messageText != null)
        {
            messageText.text = message;
        }

        // Show win UI
        Invoke(nameof(ShowWinOptions), 2f);
    }

    private void HandleGameOver(string reason)
    {
        Debug.LogError($"🎮 {reason}");

        if (messageText != null)
        {
            messageText.text = reason;
        }

        // Show game over UI or restart
        Invoke(nameof(ShowGameOverOptions), 2f);
    }

    private void ShowWinOptions()
    {
        // You can show a win panel here
        Debug.Log("🎉 YOU WIN! Press R to play again");
    }

    private void ShowGameOverOptions()
    {
        // You can show a game over panel here
        Debug.Log("Press R to restart");
    }

    public void RestartGame()
    {
        Debug.Log("🔄 Restarting game...");

        // Reset emergency shutdown
        BuildingData.EmergencyShutdown();

        // Reset game rules
        GameRulesManager.Reset();

        Debug.Log("✅ Game restarted!");
    }

    private void OnDestroy()
    {
        // Unsubscribe from events
        GameRulesManager.OnScoreChanged -= UpdateScoreUI;
        GameRulesManager.OnPointsEarned -= ShowPointsMessage;
        GameRulesManager.OnGameOver -= HandleGameOver;
        GameRulesManager.OnGameWon -= HandleGameWon;
        GameRulesManager.OnWinProgressChanged -= UpdateWinProgress;
    }

    // Public methods for external access
    public int GetCurrentScore() => GameRulesManager.GetScore();
    public bool IsGameOver() => GameRulesManager.IsGameOver();
    public bool IsGameWon() => GameRulesManager.IsGameWon();
    public float GetWinProgress() => GameRulesManager.GetWinProgress();
    public float GetWinTarget() => GameRulesManager.GetWinTarget();

    public void ShowGameRules()
    {
        var rules = GameRulesManager.GetRules();
        Debug.Log("=== GAME RULES ===");
        Debug.Log($"🏆 WIN: Keep all rooms OK for {rules.allRoomsOkDuration}s");
        Debug.Log($"Fix Critical in {rules.criticalResolveTime}s = +{rules.fixCriticalPoints} points");
        Debug.Log($"Fix Alert in {rules.alertResolveTime}s = +{rules.fixAlertPoints} points");
        Debug.Log($"Prevent Critical = +{rules.preventCriticalPoints} points");
        Debug.Log($"Critical timeout = {rules.criticalTimeoutPenalty} points");
        Debug.Log($"Alert timeout = {rules.alertTimeoutPenalty} points");
        Debug.Log($"❌ LOSE if Critical > {rules.criticalResolveTime}s OR {rules.maxSimultaneousCritical}+ critical rooms or score < {rules.minScore}");
        Debug.Log("==================");
    }
}