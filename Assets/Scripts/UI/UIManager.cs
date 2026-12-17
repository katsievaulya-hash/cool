using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Весь интерфейс: меню, HUD, табло-бочка, пауза, экраны TILT / победы / Game Over, рекорд.
// Один скрипт на обе сцены: в MainMenu заполнены поля меню, на столе — игровые.
// Сам ничего не решает: каждый кадр читает GameManager и показывает то, что подходит его состоянию.
public class UIManager : MonoBehaviour
{
    const string HighScoreKey = "HighScore";
    public static int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0); // PlayerPrefs ≈ ConfigFile в user:// у Godot

    [Header("Меню (сцена MainMenu)")]
    public TextMeshProUGUI highScoreText;
    public Button playButton;
    public Button quitButton;

    [Header("Игра (сцена Table)")]
    public TextMeshProUGUI hudText;
    public TextMeshProUGUI barrelText;   // табло-бочка: счёт крупными цифрами
    [Min(0)] public int barrelReelStep;  // шаг цифр на подложке в единицах Canvas
    public TextMeshProUGUI messageText;
    public GameObject pausePanel;
    public GameObject tiltPanel;
    public GameObject endPanel;          // победа или Game Over: меняется только заголовок
    public TextMeshProUGUI endTitle;
    public Button resumeButton;
    public Button[] restartButtons;
    public Button[] menuButtons;
    int displayedScore = -1;

    void Start()
    {
        var gm = GameManager.Instance; // State уже выставлен в GameManager.Awake, а все Awake идут раньше Start
        if (gm.State == GameState.Menu)
        {
            highScoreText.text = $"Рекорд: {HighScore}";
            playButton.onClick.AddListener(gm.StartGame); // onClick.AddListener ≈ pressed.connect() в Godot
            quitButton.onClick.AddListener(Application.Quit);
            return;
        }
        resumeButton.onClick.AddListener(gm.TogglePause);
        foreach (var b in restartButtons) b.onClick.AddListener(gm.Restart);
        foreach (var b in menuButtons) b.onClick.AddListener(gm.GoToMenu);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm.State == GameState.Menu) return;

        // Рекорд пишем сразу, как только он побит: сохранится, даже если игру просто закрыть
        if (gm.Score > HighScore)
        {
            PlayerPrefs.SetInt(HighScoreKey, gm.Score);
            PlayerPrefs.Save();
        }

        if (displayedScore != gm.Score)
        {
            displayedScore = gm.Score;
            barrelText.text = barrelReelStep > 0 && gm.Score < 100000
                ? $"<mspace={barrelReelStep}>{gm.Score:D5}</mspace>"
                : gm.Score.ToString();
        }
        string mult = gm.Multiplier > 1 ? $"\n<color=#FF8A00>Множитель x{gm.Multiplier}</color>" : "";
        hudText.text = $"Жизни: {gm.Lives}\nШаров на столе: {Ball.All.Count}{mult}\n\nЦель: {gm.winScore}\nРекорд: {HighScore}";
        messageText.text = Time.unscaledTime < gm.MessageUntil ? gm.Message : "";

        pausePanel.SetActive(gm.State == GameState.Paused);
        tiltPanel.SetActive(gm.State == GameState.Tilt);
        bool ended = gm.State is GameState.Won or GameState.GameOver;
        endPanel.SetActive(ended);
        if (ended)
            endTitle.text = (gm.State == GameState.Won ? "ПОБЕДА!\nВы выбрались из автомата" : "GAME OVER") +
                            $"\n\nСчёт: {gm.Score}\nРекорд: {HighScore}";
    }
}
