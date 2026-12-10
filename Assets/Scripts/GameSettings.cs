using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using System.Reflection;
#endif

/// <summary>
/// Saved gameplay settings (PlayerPrefs). Read these from gameplay code, e.g.
///   if (GameSettings.ShowDamageNumbers) SpawnDamagePopup(...);
///   if (GameSettings.ScreenShake) CameraShake(...);
/// Subscribe to Changed to react while the game is running.
/// Display settings (fullscreen + resolution) are saved here too and re-applied when the game starts.
/// </summary>
public static class GameSettings
{
    private const string DamageNumbersKey = "settings.showDamageNumbers";
    private const string ScreenShakeKey = "settings.screenShake";
    private const string FullscreenKey = "settings.fullscreen";
    private const string ResolutionWidthKey = "settings.resolutionWidth";
    private const string ResolutionHeightKey = "settings.resolutionHeight";

    public const bool DefaultShowDamageNumbers = true;
    public const bool DefaultScreenShake = true;

    public static event Action Changed;

    public static bool ShowDamageNumbers
    {
        get => GetBool(DamageNumbersKey, DefaultShowDamageNumbers);
        set => SetBool(DamageNumbersKey, value);
    }

    public static bool ScreenShake
    {
        get => GetBool(ScreenShakeKey, DefaultScreenShake);
        set => SetBool(ScreenShakeKey, value);
    }

    // ---- Display ----

    /// <summary>Saved fullscreen choice; falls back to the current screen mode if never saved.</summary>
    public static bool Fullscreen => GetBool(FullscreenKey, Screen.fullScreenMode != FullScreenMode.Windowed);

    /// <summary>Saved resolution; falls back to the current window size if never saved.</summary>
    public static Vector2Int Resolution => new Vector2Int(
        PlayerPrefs.GetInt(ResolutionWidthKey, Screen.width),
        PlayerPrefs.GetInt(ResolutionHeightKey, Screen.height));

    /// <summary>Saves and applies the display settings.</summary>
    public static void SetDisplay(Vector2Int resolution, bool fullscreen)
    {
        PlayerPrefs.SetInt(ResolutionWidthKey, resolution.x);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolution.y);
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        PreviewGameViewResolution(resolution);
#else
        ApplyDisplay(resolution, fullscreen);
#endif
        Changed?.Invoke();
    }

    private static void ApplyDisplay(Vector2Int resolution, bool fullscreen) =>
        Screen.SetResolution(resolution.x, resolution.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

    /// <summary>Re-applies the saved display settings when the game starts.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedDisplayOnStartup()
    {
        if (Application.isEditor || !PlayerPrefs.HasKey(ResolutionWidthKey)) return;
        ApplyDisplay(Resolution, Fullscreen);
    }

#if UNITY_EDITOR
    private static void PreviewGameViewResolution(Vector2Int resolution)
    {
        // Screen.SetResolution affects the player. The editor preview is sized by the Game tab.
        try
        {
            if (TryResizeGameView(resolution))
                return;
        }
        catch (Exception error) when (error is TargetInvocationException || error is MemberAccessException ||
                                      error is ArgumentException)
        {
            Debug.LogWarning($"Could not resize Unity Game View: {error.GetBaseException().Message}");
            return;
        }

        Debug.LogWarning("Could not resize Unity Game View. Select the resolution from the Game tab toolbar.");
    }

    private static bool TryResizeGameView(Vector2Int resolution)
    {
        Assembly editor = typeof(EditorWindow).Assembly;
        Type gameViewType = editor.GetType("UnityEditor.GameView");
        Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
        Type sizeType = editor.GetType("UnityEditor.GameViewSize");
        Type modeType = editor.GetType("UnityEditor.GameViewSizeType");
        if (gameViewType == null || sizesType == null || sizeType == null || modeType == null)
            return false;

        EditorWindow view = EditorWindow.focusedWindow;
        if (view == null || !gameViewType.IsInstanceOfType(view))
        {
            var openViews = Resources.FindObjectsOfTypeAll(gameViewType);
            view = openViews.Length > 0 ? openViews[0] as EditorWindow : null;
        }

        object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType)
            .GetProperty("instance")?.GetValue(null);
        object group = sizes == null ? null : sizesType.GetProperty("currentGroup")?.GetValue(sizes);
        MethodInfo select = gameViewType.GetMethod("SizeSelectionCallback");
        if (view == null || group == null || select == null)
            return false;

        Type groupType = group.GetType();
        MethodInfo getSize = groupType.GetMethod("GetGameViewSize");
        MethodInfo addSize = groupType.GetMethod("AddCustomSize");
        PropertyInfo width = sizeType.GetProperty("width");
        PropertyInfo height = sizeType.GetProperty("height");
        PropertyInfo mode = sizeType.GetProperty("sizeType");
        if (groupType.GetMethod("GetTotalCount")?.Invoke(group, null) is not int count ||
            getSize == null || addSize == null || width == null || height == null || mode == null)
            return false;

        object fixedMode = Enum.Parse(modeType, "FixedResolution");
        for (int index = 0; index < count; index++)
        {
            object size = getSize.Invoke(group, new object[] { index });
            if (Equals(mode.GetValue(size), fixedMode) &&
                Equals(width.GetValue(size), resolution.x) && Equals(height.GetValue(size), resolution.y))
            {
                select.Invoke(view, new object[] { index, null });
                return true;
            }
        }

        object customSize = Activator.CreateInstance(sizeType, fixedMode, resolution.x, resolution.y, "DOOMSPIRE");
        addSize.Invoke(group, new[] { customSize });
        select.Invoke(view, new object[] { count, null });
        return true;
    }
#endif

    public static void ResetToDefaults()
    {
        PlayerPrefs.DeleteKey(DamageNumbersKey);
        PlayerPrefs.DeleteKey(ScreenShakeKey);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    private static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;

    private static void SetBool(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
