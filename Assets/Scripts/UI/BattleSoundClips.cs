using UnityEngine;

// Generate the original sound effects on demand.
internal static class BattleSoundClips
{
    private const int SampleRate = 22050;

    internal static AudioClip CreateCreatureCue(string name, BattleAudio.CreatureCue cue)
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
        float length = 0.40f;
        float startPitchScale = 1.12f;
        float pitchChange = -0.79f;
        if (cue == BattleAudio.CreatureCue.Spawn)
        {
            length = 0.29f;
            startPitchScale = 0.72f;
            pitchChange = 0.55f + sweep;
        }
        else if (cue == BattleAudio.CreatureCue.Hurt)
        {
            length = 0.11f;
            startPitchScale = 1.48f;
            pitchChange = -0.75f;
        }
        else if (cue == BattleAudio.CreatureCue.Attack)
        {
            length = 0.24f;
        }

        float phase = 0f;
        float breath = 0f;
        var samples = new float[(int)(SampleRate * length)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / length;
            float contour = startPitchScale + pitchChange * u;
            if (cue == BattleAudio.CreatureCue.Attack)
                contour = 0.92f + 0.30f * Mathf.Sin(Mathf.PI * u);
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

    internal static AudioClip CreateCollapse()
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

    internal static AudioClip CreatePurchase()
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

    internal static AudioClip CreateButtonClick()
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

    internal static AudioClip CreateHit(string name, float length, float pitch)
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
