using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal UI for the Cannibals & Missionaries game.
/// Assign TextMeshPro / Button references in the Inspector.
/// </summary>
public class LevelUI : MonoBehaviour
{
    public static LevelUI Instance { get; private set; }

    [Header("Counts (optional TextMeshPro)")]
    public TMP_Text leftCountsText;
    public TMP_Text rightCountsText;
    public TMP_Text boatCountsText;

    [Header("Messages")]
    public TMP_Text messageText;

    [Header("Game Over Panel")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverTitleText;
    public Button restartButton;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(() =>
            {
                HideGameOver();
                GameManager.Instance.RestartLevel();
            });
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (GameManager.Instance == null) return;

        var gm = GameManager.Instance;

        if (leftCountsText != null)
        {
            leftCountsText.text = $"Left Bank:\nCannibals: {gm.LeftCannibals}\nMissionaries: {gm.LeftMissionaries}";
        }
        if (rightCountsText != null)
        {
            rightCountsText.text = $"Right Bank:\nCannibals: {gm.RightCannibals}\nMissionaries: {gm.RightMissionaries}";
        }
        var boat = Boat.Boat.Instance;
        if (boatCountsText != null)
        {
            boatCountsText.text = boat != null ? $"Boat: {boat.PassengerCount} / {boat.maxCapacity}" : "Boat: 0 / 0";
        }

        if (messageText != null && gm.isGameActive)
        {
            messageText.text = "Click a shape to load it onto the boat (max 2). Then send the boat.";
        }
    }

    /// <summary>
    /// Show the fail/win popup with a restart button.
    /// </summary>
    public void ShowGameOver(bool won)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (gameOverTitleText != null)
        {
            gameOverTitleText.text = won ? "LEVEL COMPLETE!" : "LEVEL FAILED";
            gameOverTitleText.color = won ? Color.green : Color.red;
        }
    }

    public void HideGameOver()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }
}
