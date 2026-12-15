using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
internal sealed class BattleAudio : MonoBehaviour
{
    private const string MusicKey = "settings.battleMusic";
    private const string EffectsKey = "settings.battleEffects";
    private const int SampleRate = 22050;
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
        music.volume = Mathf.Lerp(0f, baseline, volume / 50f)
            + Mathf.Lerp(0f, Mathf.Min(baseline, 1f - baseline), (volume - 50f) / 50f);
        music.mute = volume == 0;
    }

    private void ApplyEffectsVolume(int volume)
    {
        effects.volume = 0.64f * volume / 100f;
        effects.mute = volume == 0;
        if (effects.mute)
            effects.Stop();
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
        buttonClick = CreateButtonClick();

        if (towerHit == null) towerHit = CreateHit("Tower hit", 0.17f, 115f);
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

        towerCollapse ??= CreateCollapse();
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
        string animal = kind.Contains("wolf") ? "Wolf" :
            kind.Contains("boar") ? "Boar" :
            kind.Contains("cliffclimber") || kind.Contains("goat") ? "Goat" : null;
        float cooldown = animal != null && cue == CreatureCue.Spawn ? 2.4f : 0.18f;
        if (current.lastCreatureCue.TryGetValue(key, out float last) && now - last < cooldown)
            return;

        current.lastCreatureCue[key] = now;
        if (!creatureClips.TryGetValue(key, out AudioClip clip))
        {
            if (animal != null)
                clip = Resources.Load<AudioClip>(AudioFolder + animal + cue);
            clip ??= CreateCreatureCue(name, cue);
            creatureClips.Add(key, clip);
        }

        float volume = cue == CreatureCue.Hurt ? 0.50f : 0.78f;
        if (animal == "Wolf" && cue == CreatureCue.Spawn)
            volume = 0.64f;
        current.effects.PlayOneShot(clip, animal != null ? volume : volume * 0.68f);
    }

    private static AudioClip CreateCreatureCue(string name, CreatureCue cue)
    {
        var random = new System.Random(StableSeed(name));
        float pitch = 90f + (float)random.NextDouble() * 410f;
        float rasp = 0.12f + (float)random.NextDouble() * 0.6f;
        float trill = 8f + (float)random.NextDouble() * 32f;
        float sweep = (float)random.NextDouble();
        string kind = name.ToLowerInvariant();
        if (kind.Contains("sprout") || kind.Contains("mushroom") || kind.Contains("imp"))
        {
            pitch = 440f + pitch * 0.55f;
            rasp *= 0.45f;
        }
        else if (kind.Contains("wolf") || kind.Contains("boar") || kind.Contains("salamander"))
        {
            pitch = 85f + pitch * 0.24f;
            rasp = 0.52f + 0.38f * rasp;
        }
        else if (kind.Contains("golem") || kind.Contains("titan") || kind.Contains("boulder"))
        {
            pitch = 47f + pitch * 0.15f;
            rasp *= 1.35f;
        }
        else if (kind.Contains("storm") || kind.Contains("spark") || kind.Contains("lightning") || kind.Contains("scarab"))
        {
            trill *= 2.6f;
            sweep = 0.75f + 0.25f * sweep;
        }
        else if (kind.Contains("eel") || kind.Contains("jelly") || kind.Contains("kraken") || kind.Contains("slime"))
        {
            trill *= 0.45f;
            pitch *= 0.7f;
            rasp *= 0.4f;
        }
        float length = cue switch
        {
            CreatureCue.Spawn => 0.29f,
            CreatureCue.Hurt => 0.11f,
            CreatureCue.Attack => 0.24f,
            _ => 0.40f
        };

        float phase = 0f;
        float breath = 0f;
        var samples = new float[(int)(SampleRate * length)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / length;
            float contour = cue switch
            {
                CreatureCue.Spawn => 0.72f + (0.55f + sweep) * u,
                CreatureCue.Hurt => 1.48f - 0.75f * u,
                CreatureCue.Attack => 0.92f + 0.30f * Mathf.Sin(Mathf.PI * u),
                _ => 1.12f - 0.79f * u
            };
            phase += 2f * Mathf.PI * pitch * contour / SampleRate;
            breath = Mathf.Lerp(breath, NextNoise(random), 0.28f);
            float pulse = 0.68f + 0.32f * Mathf.Sin(2f * Mathf.PI * trill * t);
            float voice = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2f) * 0.19f +
                          Mathf.Sin(phase * (3f + sweep)) * 0.12f;
            float envelope = Mathf.Clamp01(t * 160f) * Mathf.Pow(1f - u, 1.5f);
            samples[i] = envelope * pulse * (voice * (1f - 0.5f * rasp) + breath * rasp);
        }

        return CreateClip($"{name}: {cue}", samples);
    }

    private static AudioClip CreateCollapse()
    {
        const float duration = 1.5f;
        float[] impacts = { 0.01f, 0.16f, 0.31f, 0.47f, 0.63f, 0.79f };
        var random = new System.Random(197);
        var samples = new float[(int)(SampleRate * duration)];
        float rumble = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float noise = NextNoise(random);
            rumble = Mathf.Lerp(rumble, noise, 0.045f);
            float signal = 0.62f * rumble * Mathf.Exp(-2.3f * t);
            for (int hit = 0; hit < impacts.Length; hit++)
            {
                float age = t - impacts[hit];
                if (age < 0f)
                    break;

                float pitch = 79f - hit * 6f;
                float impact = 0.52f * Mathf.Sin(2f * Mathf.PI * pitch * age / (1f + 2f * age));
                signal += (impact * Mathf.Exp(-24f * age) + 0.42f * noise * Mathf.Exp(-75f * age)) /
                          (1f + 0.32f * hit) * Mathf.Clamp01(age * 500f);
            }
            samples[i] = Mathf.Clamp(signal, -1f, 1f) * Mathf.Clamp01((duration - t) * 5f);
        }

        return CreateClip("Tower stone collapse", samples);
    }

    private static float NextNoise(System.Random random) => (float)random.NextDouble() * 2f - 1f;

    private static int StableSeed(string name)
    {
        int seed = 17;
        foreach (char letter in name)
            seed = unchecked(seed * 31 + letter);
        return seed;
    }

    internal static void PlayChargeWarning(int step)
    {
        if (current == null || current.effects.mute)
            return;

        if (chargeWarning[step] == null)
            chargeWarning[step] = CreateHit("Boss warning", 0.22f, 270f + step * 165f);
        current.effects.PlayOneShot(chargeWarning[step], 0.78f);
    }

    private void Start() => ApplyScene(SceneManager.GetActiveScene());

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
            hasListener |= listener != fallbackListener && listener.isActiveAndEnabled;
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

        var pointer = (Pointer)Mouse.current ?? Pointer.current;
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

        current.purchase ??= CreatePurchase();
        current.effects.PlayOneShot(current.purchase, 0.95f);
    }

    private void PlayButtonClick()
    {
        if (!effects.mute)
            effects.PlayOneShot(buttonClick);
    }

    private static AudioClip CreatePurchase()
    {
        var samples = new float[(int)(SampleRate * 0.60f)];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / SampleRate;
            float bell = Ring(time - 0.045f, 1479.98f) + 0.65f * Ring(time - 0.11f, 1975.53f);
            float coin = 0.45f * Ring(time, 2700f) + 0.28f * Ring(time - 0.025f, 3100f);
            samples[i] = Mathf.Clamp(bell + coin, -1f, 1f);
        }
        return CreateClip("Register bell and coins", samples);
    }

    private static float Ring(float age, float frequency)
    {
        if (age <= 0f)
            return 0f;

        float phase = 2f * Mathf.PI * frequency * age;
        return Mathf.Clamp01(age * 1100f) *
               (0.42f * Mathf.Sin(phase) * Mathf.Exp(-10f * age) +
                0.20f * Mathf.Sin(phase * 1.38f) * Mathf.Exp(-27f * age) +
                0.12f * Mathf.Sin(phase * 2.19f) * Mathf.Exp(-66f * age));
    }

    private static AudioClip CreateButtonClick()
    {
        var random = new System.Random(361);
        var samples = new float[(int)(SampleRate * 0.078f)];
        float filtered = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            filtered = Mathf.Lerp(filtered, NextNoise(random), 0.25f);
            float tap = Mathf.Sin(2f * Mathf.PI * 480f * t) * Mathf.Exp(-105f * t);
            float snap = filtered * Mathf.Exp(-190f * t);
            samples[i] = Mathf.Clamp01(t * 1500f) * (tap * 0.48f + snap * 0.65f);
        }
        return CreateClip("UI wooden tap", samples);
    }

    private static AudioClip CreateHit(string name, float length, float pitch)
    {
        var samples = new float[(int)(SampleRate * length)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float decay = (1f - t / length) * Mathf.Exp(-18f * t);
            float phase = 2f * Mathf.PI * pitch * t / (1f + 4f * t);
            samples[i] = Mathf.Min(t * 450f, 1f) * decay *
                (0.62f * Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2.47f));
        }
        return CreateClip(name, samples);
    }

    private static AudioClip CreateClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
