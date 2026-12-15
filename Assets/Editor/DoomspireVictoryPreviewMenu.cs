#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Preview the new result screen without playing a battle or changing progress.</summary>
public static class DoomspireVictoryPreviewMenu
{
    [MenuItem("Tools/Doomspire/Preview VICTORY (Play Mode)")]
    private static void PreviewVictory()
    {
        if (!DoomspireVictoryOverlay.PreviewVictory())
            Debug.LogWarning("Open Game scene in Play Mode first.");
    }

    [MenuItem("Tools/Doomspire/Preview GAME OVER (Play Mode)")]
    private static void PreviewDefeat()
    {
        if (!DoomspireVictoryOverlay.PreviewDefeat())
            Debug.LogWarning("Open Game scene in Play Mode first.");
    }

    [MenuItem("Tools/Doomspire/Preview VICTORY (Play Mode)", true)]
    [MenuItem("Tools/Doomspire/Preview GAME OVER (Play Mode)", true)]
    private static bool ValidatePreview()
    {
        return EditorApplication.isPlaying;
    }
}
#endif
