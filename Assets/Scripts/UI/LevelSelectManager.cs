using UnityEngine;
using UnityEngine.UI;

// Управляет экраном выбора уровня: раскладывает состояния замков и кнопки Back / SKILL TREE.
public class LevelSelectManager : MonoBehaviour
{
    [Header("Levels (in order 1..5)")]
    public LevelNode[] levels;

    [Header("Buttons")]
    public Button backButton;
    public Button skillTreeButton;

    // True after Tools > Doomspire > Bake Level Select Look saved the map art into the scene.
    [HideInInspector] public bool artBaked = false;

    void Awake()
    {
        // game scene pauses time on victory / game over, unpause here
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
        if (!artBaked) LevelMapArt.Apply(this);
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

    // current level = first unlocked one not finished yet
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

    // debug: right click the component in play mode

    [ContextMenu("Debug: finish current level with 3 stars")]
    void DebugCompleteCurrent()
    {
        SaveManager.CompleteLevel(CurrentLevel(), 3);
        Refresh();
    }

    [ContextMenu("Debug: finish current level with 1 star")]
    void DebugCompleteCurrentOneStar()
    {
        SaveManager.CompleteLevel(CurrentLevel(), 1);
        Refresh();
    }

    [ContextMenu("Debug: reset progress")]
    void DebugReset()
    {
        SaveManager.ResetProgress();
        Refresh();
    }
}
