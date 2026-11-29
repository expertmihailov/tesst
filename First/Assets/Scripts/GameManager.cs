using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Настройки уровня")]
    public int birdsCount = 3;
    public float loseCheckDelay = 3f;     // ждём, пока всё упадёт, прежде чем засчитать поражение

    public GameState State { get; private set; } = GameState.Playing;
    public int BirdsLeft { get; private set; }
    public int EnemiesLeft => enemies.Count;

    // Есть ли в Build Settings следующий уровень
    public bool HasNextLevel =>
        SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings;

    // Подписывается UI
    public event Action OnStatsChanged;
    public event Action<GameState> OnGameEnded;

    private readonly List<Enemy> enemies = new List<Enemy>();

    void Awake()
    {
        Instance = this;
        BirdsLeft = birdsCount;
        Time.timeScale = 1f;
    }

    void Start()
    {
        OnStatsChanged?.Invoke();
    }

    // ---------- Регистрация врагов ----------
    public void RegisterEnemy(Enemy enemy)
    {
        if (!enemies.Contains(enemy))
            enemies.Add(enemy);
        OnStatsChanged?.Invoke();
    }

    public void UnregisterEnemy(Enemy enemy)
    {
        if (!enemies.Remove(enemy)) return;

        OnStatsChanged?.Invoke();

        if (State == GameState.Playing && enemies.Count == 0)
            Win();
    }

    // ---------- Заряды ----------
    public bool HasBirds => BirdsLeft > 0;

    public void UseBird()
    {
        BirdsLeft = Mathf.Max(0, BirdsLeft - 1);
        OnStatsChanged?.Invoke();
    }

    // Вызывается рогаткой, когда последняя птица улетела и остановилась
    public void OnOutOfBirds()
    {
        if (State == GameState.Playing)
            StartCoroutine(LoseCheck());
    }

    IEnumerator LoseCheck()
    {
        yield return new WaitForSeconds(loseCheckDelay);
        if (State == GameState.Playing && enemies.Count > 0)
            Lose();
    }

    // ---------- Конец уровня ----------
    void Win()
    {
        State = GameState.Won;
        OnGameEnded?.Invoke(State);
    }

    void Lose()
    {
        State = GameState.Lost;
        OnGameEnded?.Invoke(State);
    }

    // ---------- Кнопки меню ----------
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextLevel()
    {
        if (HasNextLevel)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        else
            SceneManager.LoadScene(0); // уровни кончились — возвращаемся к первому
    }
}
