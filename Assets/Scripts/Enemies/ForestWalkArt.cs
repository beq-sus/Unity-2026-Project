using UnityEngine;

internal static class ForestWalkArt
{
    private static Sprite[] sprout;
    private static Sprite[] wolf;
    private static Sprite[] golem;
    private static Sprite[] bare;
    private static Sprite[] sproutAttack;
    private static Sprite[] wolfAttack;
    private static Sprite[] golemAttack;
    private static Sprite rock;

    internal static void Apply(EnemyVisual animator)
    {
        Sprite original = animator.visual.sprite;
        if (original == null)
            return;

        Sprite[] frames;
        Sprite[] attackFrames;
        float speed;
        if (animator.TryGetComponent(out MossbackGolem mossback))
        {
            frames = LoadFrames(ref golem, "ForestGolemWalk", original);
            attackFrames = LoadFrames(ref golemAttack, "ForestGolemAttack", original);
            Sprite oldBare = mossback.bareFrames != null && mossback.bareFrames.Length > 0
                ? mossback.bareFrames[0] : original;
            Sprite[] bareWalk = LoadFrames(ref bare, "ForestBareGolemWalk", oldBare);
            if (bareWalk != null)
                mossback.bareFrames = bareWalk;

            Sprite disguise = LoadRock(mossback.rockSprite);
            if (disguise != null)
                mossback.rockSprite = disguise;
            speed = 6f;
        }
        else if (animator.TryGetComponent<ThornWolf>(out _))
        {
            frames = LoadFrames(ref wolf, "ForestThornWolfRun", original);
            attackFrames = LoadFrames(ref wolfAttack, "ForestWolfAttack", original);
            speed = 13f;
        }
        else if (animator.TryGetComponent<MushroomSprout>(out _))
        {
            frames = LoadFrames(ref sprout, "ForestSproutWalk", original);
            attackFrames = LoadFrames(ref sproutAttack, "ForestSproutAttack", original);
            speed = 8f;
        }
        else
        {
            return;
        }

        if (frames == null)
            return;

        animator.SetFrames(frames);
        if (attackFrames != null)
            animator.SetMeleeFrames(attackFrames[0], attackFrames[1]);
        animator.framesPerSecond = speed;
        animator.bobHeight = 0.01f;
        animator.tiltDegrees = 0f;
        animator.flipToFaceTower = true;
    }

    internal static Sprite[] LoadFrames(ref Sprite[] cache, string resource, Sprite original)
    {
        if (cache != null && cache[0] != null)
            return cache;
        if (original == null)
            return null;

        Texture2D sheet = Resources.Load<Texture2D>("Doomspire/" + resource);
        if (sheet == null)
            return null;

        float width = sheet.width / 2f;
        float height = sheet.height / 2f;
        Vector2 pivot = original.pivot / original.rect.size;
        cache = new Sprite[4];
        for (int i = 0; i < cache.Length; i++)
        {
            var cell = new Rect(i % 2 * width, (1 - i / 2) * height, width, height);
            cache[i] = Sprite.Create(sheet, cell, pivot, width / original.bounds.size.x,
                0, SpriteMeshType.FullRect);
        }
        return cache;
    }

    private static Sprite LoadRock(Sprite original)
    {
        if (rock != null || original == null)
            return rock;

        Texture2D art = Resources.Load<Texture2D>("Doomspire/ForestGolemDisguise");
        if (art == null)
            return null;

        rock = Sprite.Create(art, new Rect(0, 0, art.width, art.height),
            original.pivot / original.rect.size, art.width / original.bounds.size.x, 0, SpriteMeshType.FullRect);
        return rock;
    }
}
