using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class EnemySpawner
{
    // Big "3", "2", "1", "GO!" in the middle of the screen over a dimmed battlefield.
    // Uses scaled time, so it waits while the game is paused (e.g. the upgrade panel is open).
    IEnumerator StartCountdown()
    {
        if (startCountdown <= 0)
            yield break;

        if (waveText != null)
        {
            DoomspireTypography.Apply(waveText, true);
            waveText.text = "GET READY";
        }

        TMP_Text label = CreateOverlay(420f, out Image dim);
        if (label == null)
        {
            yield return new WaitForSeconds(startCountdown);
            yield break;
        }

        Texture2D digits = Resources.Load<Texture2D>("Doomspire/CountdownDigits");
        RawImage digitArt = null;
        if (digits != null)
        {
            var digitObject = new GameObject("CountdownDigit", typeof(RectTransform));
            digitArt = digitObject.AddComponent<RawImage>();
            digitArt.rectTransform.SetParent(label.transform, false);
            const float height = 350f;
            digitArt.rectTransform.sizeDelta = new Vector2(height * digits.width / (3f * digits.height), height);
            digitArt.texture = digits;
            digitArt.raycastTarget = false;
        }

        for (int n = startCountdown; n >= 0; n--)
        {
            bool go = n == 0;
            bool showDigit = digitArt != null && n >= 1 && n <= 3;
            if (digitArt != null)
                digitArt.gameObject.SetActive(showDigit);
            if (showDigit)
                digitArt.uvRect = new Rect((3 - n) / 3f, 0f, 1f / 3f, 1f);
            label.text = showDigit ? string.Empty : go ? "GO!" : n.ToString();
            label.color = go ? GoColor : Gold;

            // The battlefield brightens as "GO!" appears.
            yield return Pop(label, go ? 0.7f : 1f, go ? dim : null, showDigit ? digitArt : null);
            if (GameEnded())
                break;
        }

        Destroy(dim.gameObject);
    }

    // Show a short countdown with time to shop between waves.
    IEnumerator WaveBreak(int wave)
    {
        if (waveText != null)
            waveText.text = "WAVE " + wave + " CLEARED!";

        TMP_Text label = CreateOverlay(170f, out Image dim);
        if (label != null)
        {
            label.text = "WAVE " + wave + "\nCLEARED!";
            label.color = GoColor;
            StartCoroutine(ShowThenRemove(label, 1.8f, dim));
        }

        int intermission = wave == 1 ? levelConfig.firstWaveBreak : levelConfig.breakBetweenWaves;
        for (int s = intermission; s > 0; s--)
        {
            if (GameEnded())
                yield break;
            if (waveText != null && s <= intermission - 2)
                waveText.text = (wave >= WaveCount ? "BOSS IN " : "NEXT WAVE IN ") + s;
            yield return new WaitForSeconds(1f);
        }
    }

    IEnumerator ShowThenRemove(TMP_Text label, float duration, Image dim)
    {
        yield return Pop(label, duration, dim);
        if (dim != null)
            Destroy(dim.gameObject);
    }

    static readonly Color Gold = new Color(1f, 0.83f, 0.28f);
    static readonly Color GoColor = new Color(0.55f, 1f, 0.4f);

    // Pops the text in big, settles, then fades it out at the end. If dim is given,
    // the dark backdrop fades out with it.
    IEnumerator Pop(TMP_Text label, float duration, Image dim, RawImage artwork = null)
    {
        float dimAlpha = dim != null ? dim.color.a : 0f;
        CanvasGroup visibility = label.transform.parent.GetComponent<CanvasGroup>();

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (GameEnded())
                yield break;

            bool paused = BattlePauseMenu.IsOpen;
            visibility.alpha = paused ? 0f : 1f;
            if (paused)
            {
                yield return null;
                continue;
            }

            float k = t / duration;
            float scale = k < 0.15f ? Mathf.Lerp(1.8f, 0.9f, k / 0.15f)
                        : k < 0.3f ? Mathf.Lerp(0.9f, 1f, (k - 0.15f) / 0.15f)
                        : 1f;
            label.transform.localScale = Vector3.one * scale;
            label.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
            if (artwork != null)
                artwork.color = new Color(1f, 1f, 1f, label.alpha);

            if (dim != null)
            {
                Color c = dim.color;
                c.a = k < 0.75f ? dimAlpha : dimAlpha * (1f - (k - 0.75f) / 0.25f);
                dim.color = c;
            }
            yield return null;
        }
        label.alpha = 0f;
    }

    // Full-screen dim + big text on top of the HUD, in the same font as the wave text.
    // dim is the root object: destroy dim.gameObject to remove both.
    TMP_Text CreateOverlay(float fontSize, out Image dim)
    {
        dim = null;
        Canvas canvas = waveText != null ? waveText.canvas : FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return null;

        var root = new GameObject("BigMessage", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        // Own sorting so it draws over everything else on the HUD.
        var overlay = root.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 100;
        root.AddComponent<CanvasGroup>();

        dim = root.AddComponent<Image>();
        dim.color = new Color(0.05f, 0.02f, 0.08f, 0.45f);
        dim.raycastTarget = false; // the UPGRADES button stays clickable

        var textObject = new GameObject("Text", typeof(RectTransform));
        var textRect = (RectTransform)textObject.transform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(1600f, 700f);
        textRect.anchoredPosition = new Vector2(0f, 60f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        if (waveText != null)
            text.font = waveText.font;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.lineSpacing = -10f;
        text.raycastTarget = false;
        text.outlineWidth = 0.3f;
        text.outlineColor = new Color32(45, 18, 40, 255);
        DoomspireTypography.Apply(text, true);
        return text;
    }
}
