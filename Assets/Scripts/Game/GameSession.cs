using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public static int Tries = 1;
    public static void ResetTries() { Tries = 1; }

    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text triesText;
    [SerializeField] TMP_Text timeText;
    [SerializeField] GameObject victoryPanel;
    [SerializeField] TMP_Text victoryText;
    [SerializeField] float restartDelay = 1.2f;
    [SerializeField] float victoryDelay = 3f;
    [SerializeField] float reviveDelay = 0.8f;
    [SerializeField] float reviveBonusTime = 30f;
    [SerializeField] float maxAdWait = 60f;
    [SerializeField] string menuScene = "MainMenu";

    int score;
    bool levelOver;
    bool revived;

    public bool IsLevelOver => levelOver;
    float timeLeft;
    bool timerRunning;
    int levelIndex;
    int levelCount = 1;
    string levelName = "";
    int levelNumber = 1;

    void Awake()
    {
        Instance = this;

        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0 && enemyLayer >= 0)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
    }

    void Start()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        UpdateHud();
    }

    public void StartLevel(LevelData data, int index, int count)
    {
        levelIndex = index;
        levelCount = count;
        levelName = data.displayName;
        levelNumber = data.levelNumber;
        timeLeft = data.timeLimit;
        timerRunning = data.timeLimit > 0f;
        UpdateHud();
    }

    void Update()
    {
        if (!timerRunning || levelOver) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            timerRunning = false;
            PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
            if (player != null) player.Kill();
        }
        UpdateTime();
    }

    public void AddScore(int amount)
    {
        score += amount;
        UpdateHud();
    }

    public void PlayerDied()
    {
        if (levelOver) return;
        levelOver = true;
        Sfx.Play(Sound.Lose, 1f, 0.5f);
        bool canRevive = !revived && AdsManager.Instance != null && AdsManager.Instance.HasRewarded;
        StartCoroutine(canRevive ? OfferRevive() : RestartAfterDelay());
    }

    IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(restartDelay);
        Retry();
    }

    IEnumerator OfferRevive()
    {
        yield return new WaitForSeconds(reviveDelay);
        Time.timeScale = 0f;
        RevivePanel.Show(WatchAdToRevive, Retry);
    }

    void WatchAdToRevive()
    {
        AdsManager.Instance.ShowRewarded(earned =>
        {
            if (earned) Revive();
            else Retry();
        });
    }

    void Revive()
    {
        revived = true;
        levelOver = false;
        Time.timeScale = 1f;
        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        if (player != null) player.Revive();
        if (timeLeft <= 0f && reviveBonusTime > 0f)
        {
            timeLeft = reviveBonusTime;
            timerRunning = true;
        }
    }

    void Retry()
    {
        RevivePanel.Hide();
        Time.timeScale = 1f;
        Tries++;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LevelComplete()
    {
        if (levelOver) return;
        levelOver = true;
        if (victoryPanel != null) victoryPanel.SetActive(true);
        timerRunning = false;
        Sfx.Play(Sound.Win);
        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        if (player != null) Juice.Win(player.transform.position + Vector3.up);
        SaveSystem.CompleteLevel(levelNumber, score, levelCount);
        if (victoryText != null) victoryText.text = $"{LevelLabel()} {Loc.Get("complete")}\n{Loc.Get("tries")}: {Tries}   {Loc.Get("score")}: {score}\n{Loc.Get("best")}: {SaveSystem.GetLevelBest(levelNumber)}";
        Debug.Log($"{levelName} complete in {Tries} tries");
        StartCoroutine(NextLevel());
    }

    IEnumerator NextLevel()
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(victoryDelay);

        bool adClosed = AdsManager.Instance == null;
        if (!adClosed) AdsManager.Instance.ShowInterstitial(() => adClosed = true);
        float giveUpAt = Time.realtimeSinceStartup + maxAdWait;
        while (!adClosed && Time.realtimeSinceStartup < giveUpAt) yield return null;

        Time.timeScale = 1f;
        ResetTries();
        if (levelIndex + 1 < levelCount)
        {
            LevelSelection.Index = levelIndex + 1;
            string nextScene = "Level" + (levelIndex + 2);
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else
        {
            SceneManager.LoadScene(menuScene);
        }
    }

    void UpdateHud()
    {
        if (scoreText != null) scoreText.text = $"{Loc.Get("score")} {score}";
        if (triesText != null) triesText.text = $"{LevelLabel()}   {Loc.Get("try")} {Tries}".Trim();
        UpdateTime();
    }

    string LevelLabel()
    {
        return string.IsNullOrEmpty(levelName) ? "" : $"{Loc.Get("level")} {levelNumber}";
    }

    void UpdateTime()
    {
        if (timeText == null) return;
        int seconds = Mathf.CeilToInt(timeLeft);
        timeText.text = $"{Loc.Get("time")} {seconds / 60}:{seconds % 60:00}";
    }
}
