using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
internal sealed class BattleAudio : MonoBehaviour
{
    private const string MusicKey = "settings.battleMusic";
    private const string EffectsKey = "settings.battleEffects";
    private static BattleAudio current;
    private const string AudioFolder = "Doomspire/Audio/";
    private AudioClip buttonClick;
    private AudioClip purchase;
    private float nextEffectsPreviewTime;
    private AudioListener fallbackListener;
    private bool? battleMusic;
    private Selectable pressedControl;
    private readonly List<RaycastResult> uiHits = new();
    internal enum CreatureCue { Spawn, Hurt, Attack, Death }

    private static readonly Dictionary<(string, CreatureCue), AudioClip> creatureClips = new();
    private readonly Dictionary<(string, CreatureCue), float> lastCreatureCue = new();
    private static AudioClip towerCollapse;
    private static AudioClip towerHit;
    private static readonly AudioClip[] chargeWarning = new AudioClip[3];
    private AudioMixer mixer;
    private AudioSource music;
    private AudioSource effects;

    internal const int DefaultVolume = 50;
    private const string MusicVolumeKey = "settings.musicVolume";
    private const string EffectsVolumeKey = "settings.effectsVolume";

    internal static int MusicVolume
    {
        get => ReadVolume(MusicVolumeKey, MusicKey);
        set
        {
            PlayerPrefs.SetInt(MusicVolumeKey, Mathf.Clamp(value, 0, 100));
            current?.ApplyMusicVolume(MusicVolume);
        }
    }

    internal static int EffectsVolume
    {
        get => ReadVolume(EffectsVolumeKey, EffectsKey);
        set
        {
            PlayerPrefs.SetInt(EffectsVolumeKey, Mathf.Clamp(value, 0, 100));
            current?.ApplyEffectsVolume(EffectsVolume);
        }
    }

    private static int ReadVolume(string key, string oldToggleKey) =>
        Mathf.Clamp(PlayerPrefs.GetInt(key, PlayerPrefs.GetInt(oldToggleKey, 1) == 0 ? 0 : DefaultVolume), 0, 100);

    internal static void PreviewMusicVolume(int volume) => current?.ApplyMusicVolume(volume);

    internal static void PreviewEffectsVolume(int volume)
    {
        if (current == null)
            return;

        current.ApplyEffectsVolume(volume);
        if (volume == 0 || Time.unscaledTime < current.nextEffectsPreviewTime)
            return;

        current.nextEffectsPreviewTime = Time.unscaledTime + 0.22f;
        current.PlayButtonClick();
    }

    internal static void RestoreSavedVolumes()
    {
        current?.ApplyMusicVolume(MusicVolume);
        current?.ApplyEffectsVolume(EffectsVolume);
    }

    private void ApplyMusicVolume(int volume)
    {
        float baseline = battleMusic == true ? 0.42f : 0.56f;
        float gain = Mathf.Lerp(0f, baseline, volume / 50f)
            + Mathf.Lerp(0f, Mathf.Min(baseline, 1f - baseline), (volume - 50f) / 50f);
        ApplyVolume(music, "MusicVolume", gain);
    }

    private void ApplyEffectsVolume(int volume)
    {
        ApplyVolume(effects, "SFXVolume", 0.64f * volume / 100f);
        if (effects.mute)
            effects.Stop();
    }

    private void ApplyVolume(AudioSource source, string parameter, float gain)
    {
        float decibels = gain > 0f ? 20f * Mathf.Log10(gain) : -80f;
        if (source.outputAudioMixerGroup != null && mixer.SetFloat(parameter, decibels))
            source.volume = 1f;
        else
            source.volume = gain;

        source.mute = gain == 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (current != null)
            return;

        var root = new GameObject("Doomspire Audio");
        DontDestroyOnLoad(root);
        root.AddComponent<BattleAudio>();
    }

    private void Awake()
    {
        current = this;
        music = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = effects.playOnAwake = false;
        music.loop = true;
        fallbackListener = gameObject.AddComponent<AudioListener>();
        fallbackListener.enabled = false;
        ApplyMusicVolume(MusicVolume);
        ApplyEffectsVolume(EffectsVolume);
        buttonClick = BattleSoundClips.CreateButtonClick();

        if (towerHit == null) towerHit = BattleSoundClips.CreateHit("Tower hit", 0.17f, 115f);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (current == this)
            current = null;
    }

    internal static void PlayTowerHit()
    {
        if (current != null && !current.effects.mute)
            current.effects.PlayOneShot(towerHit);
    }

    internal static void PlayTowerCollapse()
    {
        if (current == null || current.effects.mute)
            return;

        if (towerCollapse == null)
            towerCollapse = BattleSoundClips.CreateCollapse();
        current.effects.PlayOneShot(towerCollapse);
    }

    internal static void PlayCreature(GameObject creature, CreatureCue cue)
    {
        if (current == null || current.effects.mute || BattlePauseMenu.IsOpen)
            return;

        string name = creature.name.Replace("(Clone)", "").Trim();
        var key = (name, cue);
        float now = Time.unscaledTime;
        string kind = name.ToLowerInvariant();
        string animal = null;
        if (kind.Contains("wolf"))
            animal = "Wolf";
        else if (kind.Contains("boar"))
            animal = "Boar";
        else if (kind.Contains("cliffclimber") || kind.Contains("goat"))
            animal = "Goat";
        float cooldown = animal != null && cue == CreatureCue.Spawn ? 2.4f : 0.18f;
        if (current.lastCreatureCue.TryGetValue(key, out float last) && now - last < cooldown)
            return;

        current.lastCreatureCue[key] = now;
        if (!creatureClips.TryGetValue(key, out AudioClip clip) || clip == null)
        {
            if (animal != null)
                clip = Resources.Load<AudioClip>(AudioFolder + animal + cue);
            if (clip == null)
                clip = BattleSoundClips.CreateCreatureCue(name, cue);
            if (clip == null)
                return;
            creatureClips[key] = clip;
        }

        float volume = cue == CreatureCue.Hurt ? 0.50f : 0.78f;
        if (animal == "Wolf" && cue == CreatureCue.Spawn)
            volume = 0.64f;
        current.effects.PlayOneShot(clip, animal != null ? volume : volume * 0.68f);
    }

    internal static void PlayChargeWarning(int step)
    {
        if (current == null || current.effects.mute)
            return;

        if (chargeWarning[step] == null)
            chargeWarning[step] = BattleSoundClips.CreateHit("Boss warning", 0.22f, 270f + step * 165f);
        current.effects.PlayOneShot(chargeWarning[step], 0.78f);
    }

    private void Start()
    {
        mixer = Resources.Load<AudioMixer>(AudioFolder + "DoomspireMixer");
        if (mixer != null)
        {
            var musicGroups = mixer.FindMatchingGroups("Music");
            var effectsGroups = mixer.FindMatchingGroups("SFX");
            if (musicGroups.Length > 0)
                music.outputAudioMixerGroup = musicGroups[0];
            if (effectsGroups.Length > 0)
                effects.outputAudioMixerGroup = effectsGroups[0];
        }

        RestoreSavedVolumes();
        ApplyScene(SceneManager.GetActiveScene());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            ApplyScene(scene);
    }

    private void ApplyScene(Scene next)
    {
        pressedControl = null;
        fallbackListener.enabled = false;
        bool hasListener = false;
        foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            if (listener != fallbackListener && listener.isActiveAndEnabled)
            {
                hasListener = true;
                break;
            }
        }
        fallbackListener.enabled = !hasListener;

        foreach (GameObject root in next.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                BindClick(button);

        bool inBattle = next.name == SceneNames.GameScene;
        if (battleMusic == inBattle)
            return;

        battleMusic = inBattle;
        music.clip = Resources.Load<AudioClip>(AudioFolder + (inBattle ? "BattleMusic" : "MenuMusic"));
        ApplyMusicVolume(MusicVolume);
        if (music.clip != null)
            music.Play();
    }

    private void Update()
    {
        EventSystem events = EventSystem.current;
        if (events == null || events.currentInputModule == null)
            return;

        ReadPointer(events);
        ReadSubmit(events);
    }

    private void ReadPointer(EventSystem events)
    {
        Pointer pointer = Mouse.current;
        if (pointer == null)
            pointer = Pointer.current;
        if (pointer != null)
        {
            if (pointer.press.wasPressedThisFrame)
            {
                pressedControl = ControlAt(events, pointer.position.ReadValue());
                if (pressedControl is Button button)
                    BindClick(button);
            }
            if (pointer.press.wasReleasedThisFrame)
            {
                if (pressedControl is not Button && CanClick(pressedControl) &&
                    pressedControl == ControlAt(events, pointer.position.ReadValue()))
                    PlayButtonClick();
                pressedControl = null;
            }
        }
    }

    private void ReadSubmit(EventSystem events)
    {
        var keyboard = Keyboard.current;
        bool submit = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        if (!submit && Gamepad.current?.buttonSouth.wasPressedThisFrame != true)
            return;

        Selectable selected = events.currentSelectedGameObject?.GetComponent<Selectable>();
        if (selected is Button selectedButton)
            BindClick(selectedButton);
        else if (CanClick(selected))
            PlayButtonClick();
    }

    private Selectable ControlAt(EventSystem events, Vector2 position)
    {
        var data = new PointerEventData(events) { position = position };
        events.RaycastAll(data, uiHits);
        return uiHits.Count == 0 ? null : uiHits[0].gameObject.GetComponentInParent<Selectable>();
    }

    private static bool CanClick(Selectable control) =>
        control != null && control.isActiveAndEnabled && control.IsInteractable() &&
        control is Button or Toggle or TMPro.TMP_Dropdown or Dropdown;

    private void BindClick(Button button)
    {
        button.onClick.RemoveListener(PlayButtonClick);
        button.onClick.AddListener(PlayButtonClick);
    }

    internal static void PlayPurchase()
    {
        if (current == null || current.effects.mute)
            return;

        if (current.purchase == null)
            current.purchase = BattleSoundClips.CreatePurchase();
        current.effects.PlayOneShot(current.purchase, 0.95f);
    }

    private void PlayButtonClick()
    {
        if (!effects.mute)
            effects.PlayOneShot(buttonClick);
    }
}
