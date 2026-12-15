using UnityEngine;
using UnityEngine.UI;

// Управляет экраном выбора уровня: раскладывает состояния замков и кнопки Back / SKILL TREE.
public class LevelSelectManager : MonoBehaviour
{
    [Header("Levels (по порядку: 1..5)")]
    public LevelNode[] levels;

    [Header("Buttons")]
    public Button backButton;
    public Button skillTreeButton;

    void Awake()
    {
        // После Victory / Game Over в GameScene время остановлено — возвращаем его.
        Time.timeScale = 1f;

        foreach (LevelNode node in levels)
        {
            if (node != null)
                node.Clicked += OnLevelClicked;
        }

        if (backButton != null)
            backButton.onClick.AddListener(OnBackClicked);

        if (skillTreeButton != null)
            skillTreeButton.onClick.AddListener(OnSkillTreeClicked);
    }

    void Start()
    {
        LevelMapArt.Apply(this);
        Refresh();
    }

    public void Refresh()
    {
        int current = CurrentLevel();

        foreach (LevelNode node in levels)
        {
            if (node == null) continue;

            int level = node.levelNumber;
            node.Refresh(
                SaveManager.IsUnlocked(level),
                SaveManager.GetStars(level),
                level == current
            );
        }
    }

    // Текущий уровень — первый открытый, но ещё не пройденный. Если всё пройдено — последний.
    int CurrentLevel()
    {
        for (int level = 1; level <= SaveManager.Data.highestUnlockedLevel; level++)
        {
            if (!SaveManager.IsCompleted(level))
                return level;
        }
        return SaveManager.Data.highestUnlockedLevel;
    }

    void OnLevelClicked(LevelNode node)
    {
        if (!SaveManager.IsUnlocked(node.levelNumber))
        {
            node.PlayLockedFeedback();
            return;
        }

        LevelSession.SelectedLevel = node.levelNumber;
        SceneNames.TryLoad(SceneNames.GameScene);
    }

    void OnBackClicked()
    {
        SceneNames.TryLoad(SceneNames.MainMenu);
    }

    void OnSkillTreeClicked()
    {
        // open skill tree window
        SkillTreeMenu.Open(this);
    }

    // --- Тестовые команды: правый клик по компоненту в Inspector во время Play Mode ---

    [ContextMenu("Debug: пройти текущий уровень на 3 звезды")]
    void DebugCompleteCurrent()
    {
        SaveManager.CompleteLevel(CurrentLevel(), 3);
        Refresh();
    }

    [ContextMenu("Debug: пройти текущий уровень на 1 звезду")]
    void DebugCompleteCurrentOneStar()
    {
        SaveManager.CompleteLevel(CurrentLevel(), 1);
        Refresh();
    }

    [ContextMenu("Debug: сбросить прогресс")]
    void DebugReset()
    {
        SaveManager.ResetProgress();
        Refresh();
    }
}
