using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public TMP_Text birdsText;
    public TMP_Text enemiesText;

    [Header("Панели конца уровня")]
    public GameObject winPanel;           // на ней кнопка «Следующий уровень»
    public GameObject losePanel;          // на ней кнопка «Заново»
    public GameObject nextLevelButton;    // сама кнопка (скроется, если уровень последний)

    void Start()
    {
        var gm = GameManager.Instance;
        gm.OnStatsChanged += Refresh;
        gm.OnGameEnded += ShowEnd;

        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
        Refresh();
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnStatsChanged -= Refresh;
        GameManager.Instance.OnGameEnded -= ShowEnd;
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (birdsText != null) birdsText.text = "Птицы: " + gm.BirdsLeft;
        if (enemiesText != null) enemiesText.text = "Враги: " + gm.EnemiesLeft;
    }

    void ShowEnd(GameState state)
    {
        if (state == GameState.Won)
        {
            if (winPanel != null) winPanel.SetActive(true);

            // На последнем уровне кнопка «дальше» не нужна
            if (nextLevelButton != null)
                nextLevelButton.SetActive(GameManager.Instance.HasNextLevel);
        }
        else if (losePanel != null)
        {
            losePanel.SetActive(true);
        }
    }

    // Привяжите к кнопкам в OnClick()
    public void OnRestartClicked() => GameManager.Instance.RestartLevel();
    public void OnNextClicked() => GameManager.Instance.NextLevel();
}
