using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, Paused, Tilt, Won, GameOver }

// Синглтон-«мозг» игры: счёт, жизни, множитель, состояние. Аналог autoload в Godot.
// Стоит в обеих сценах: в MainMenu в состоянии Menu, на столе начинает с Playing.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Правила")]
    public int startLives = 3;
    public int winScore = 50000;
    [Tooltip("С какого состояния начинается сцена: Menu — в меню, Playing — на столе")]
    public GameState startState = GameState.Playing;

    [Header("Физика стола")]
    [Tooltip("Ускорение «вниз по столу» (к игроку). Больше = быстрее игра")]
    public float tableSlope = 10f;
    [Tooltip("Прижимает шар к столу")]
    public float downGravity = 20f;
    [Tooltip("Шаг физики, сек. Меньше = меньше шансов, что шар пролетит сквозь флиппер")]
    public float physicsStep = 0.01f;

    [Header("Ссылки (только на столе)")]
    public BallSpawner ballSpawner;
    public TiltController tilt;

    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int Multiplier { get; set; } = 1;
    public GameState State { get; private set; }
    GameState beforePause; // куда вернуться после паузы: в игру или в TILT

    // Текст по центру экрана, UIManager сам его покажет
    public string Message { get; private set; }
    public float MessageUntil { get; private set; }

    void Awake()
    {
        Instance = this;
        SetState(startState); // заодно сбрасывает timeScale: он живёт между сценами
        // Стол лежит ровно, а «наклон» делаем гравитацией: она тянет шар вниз и к игроку (-Z)
        Physics.gravity = new Vector3(0f, -downGravity, -tableSlope);
        Time.fixedDeltaTime = physicsStep;
    }

    void Start()
    {
        Lives = startLives;
        if (State == GameState.Playing) ballSpawner.SpawnBall();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
    }

    // Все смены состояния идут через SetState: здесь же останавливаем и запускаем время
    public void SetState(GameState state)
    {
        State = state;
        Time.timeScale = state is GameState.Paused or GameState.Won or GameState.GameOver ? 0f : 1f;
    }

    public void AddScore(int points)
    {
        if (State != GameState.Playing) return; // при TILT очки не начисляются
        Score += points * Multiplier;
        if (Score >= winScore) SetState(GameState.Won);
    }

    // Вызывает DrainZone после удаления шара
    public void OnBallDrained()
    {
        if (Ball.All.Count > 0) return; // мультибол: на столе ещё есть шары, жизнь не сгорает
        if (State is GameState.Won or GameState.GameOver) return;

        Lives--;
        Multiplier = 1;
        tilt.ResetNudges();
        if (Lives <= 0) SetState(GameState.GameOver);
        else
        {
            SetState(GameState.Playing); // снимает TILT
            ballSpawner.SpawnBall();
        }
    }

    public void ShowMessage(string text, float seconds = 2f)
    {
        Message = text;
        MessageUntil = Time.unscaledTime + seconds;
    }

    public void TogglePause()
    {
        if (State == GameState.Paused) SetState(beforePause);
        else if (State is GameState.Playing or GameState.Tilt)
        {
            beforePause = State;
            SetState(GameState.Paused);
        }
    }

    public void StartGame() => SceneManager.LoadScene("Table");
    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    public void GoToMenu() => SceneManager.LoadScene("MainMenu");
}
