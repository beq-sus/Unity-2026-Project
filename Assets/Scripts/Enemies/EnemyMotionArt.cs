using System.Collections.Generic;
using UnityEngine;

internal static class EnemyMotionArt
{
    private static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

    internal static Sprite[] Load(string sheetName, float topHeight, float bottomHeight)
    {
        if (sheets.TryGetValue(sheetName, out Sprite[] frames))
            return frames;

        Texture2D atlas = Resources.Load<Texture2D>("Doomspire/" + sheetName);
        if (atlas == null)
            return null;

        frames = new Sprite[8];
        int[] stormMageEdges = { 0, 430, 840, 1230, 1774 };
        int[] stormWardenEdges = { 0, 410, 800, 1215, 1774 };
        float[] stormMagePivots = { 0.48f, 0.48f, 0.48f, 0.34f };
        float[] stormWardenPivots = { 0.49f, 0.48f, 0.5f, 0.32f };
        int[] seaJellyEdges = { 0, 405, 855, 1275, 1774 };
        int[] seaKrakenEdges = { 0, 415, 865, 1289, 1774 };
        int width = atlas.width / 4;
        int height = atlas.height / 2;
        for (int index = 0; index < frames.Length; index++)
        {
            bool top = index < 4;
            int col = index % 4;
            float pivotX = 0.5f;
            var rect = new Rect(col * width, top ? height : 0, width, height);
            if (sheetName == "StormMotionC")
            {
                int[] edges = top ? stormMageEdges : stormWardenEdges;
                rect.x = Mathf.Round(atlas.width * edges[col] / 1774f);
                rect.width = Mathf.Round(atlas.width * edges[col + 1] / 1774f) - rect.x;
                pivotX = (top ? stormMagePivots : stormWardenPivots)[col];
            }
            else if (sheetName == "SeaCoreMotionB")
            {
                int[] edges = top ? seaJellyEdges : seaKrakenEdges;
                rect.x = Mathf.Round(atlas.width * edges[col] / 1774f);
                rect.width = Mathf.Round(atlas.width * edges[col + 1] / 1774f) - rect.x;
            }
            else if (sheetName == "SeaSpecialistMotion")
            {
                int boundary = Mathf.RoundToInt(atlas.height * (506f / 887f));
                rect.y = top ? boundary : 0;
                rect.height = top ? atlas.height - boundary : boundary;
            }

            float pivotY = 0.12f;
            if (sheetName == "VolcanoMotionC" && top)
                pivotY = 0.23f;
            else if (sheetName == "SeaCoreMotionA")
                pivotY = top ? 0.17f : 0.26f;
            else if (sheetName == "MountainCoreMotionA")
                pivotY = 0.20f;
            frames[index] = Sprite.Create(atlas, rect, new Vector2(pivotX, pivotY),
                rect.height / (top ? topHeight : bottomHeight), 0, SpriteMeshType.FullRect);
        }
        sheets.Add(sheetName, frames);
        return frames;
    }

    internal static void Apply(EnemyVisual visual, Sprite[] frames, int row)
    {
        if (frames == null)
            return;

        int first = row * 4;
        visual.SetFrames(new[] { frames[first], frames[first + 1] });
        visual.SetMeleeFrames(frames[first + 2], frames[first + 3]);
        visual.tiltDegrees = 0f;
        visual.bobHeight = 0f;
    }
}
