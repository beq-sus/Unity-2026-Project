using System.Collections;
using UnityEngine;

internal sealed partial class ElementalEnemy
{
    private static readonly Sprite[] attackArt = new Sprite[4];
    private static Material lightningMaterial;
    private static readonly Color LightningColor = new Color32(103, 207, 255, 255);
    private static readonly Color FlameColor = new Color32(255, 115, 42, 255);

    private void ShowWeakPoint(bool alwaysVisible)
    {
        if (weakPoint == null)
        {
            var mark = MakeEffect("Boss Weak Point", transform.position, Vector3.one, Color.white);
            mark.sprite = AttackSprite(IsStorm ? 0 : 3);
            var collider = mark.gameObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.43f;
            weakPoint = mark.gameObject.AddComponent<BossWeakSpot>();
            weakPoint.target = health;
            weakPoint.size = IsStorm ? 0.44f : 0.52f;
            weakPoint.damageMultiplier = IsStorm ? 2.65f : 2.9f;
            weakPoint.hopInterval = IsStorm ? 2.1f : 60f;
            weakPoint.Sequential = !IsStorm;
            weakPoint.anchors = new[] { new Vector2(0.02f, 1.30f), new Vector2(-0.48f, 1.56f), new Vector2(0.49f, 1.07f) };
        }

        weakPoint.gameObject.SetActive(alwaysVisible);
    }

    private IEnumerator Eruption(TowerHealth tower)
    {
        bool enraged = health.GetHealthFraction() < 0.45f;
        float windup = enraged ? 3.1f : 4.3f;
        int count = enraged ? 3 : 2;
        Vector3 foot = tower.GetBounds().center - Vector3.up * tower.GetBounds().extents.y * 0.77f;
        var vents = new SpriteRenderer[count];
        var rings = new SpriteRenderer[count];
        if (shockwave == null)
            shockwave = CreateEffectSprite(true);
        for (int i = 0; i < count; i++)
        {
            float side = eruptionCount % 2 == 0 ? 1f : -1f;
            Vector3 offset = new Vector3((i - (count - 1) * 0.5f) * 0.84f, side * (0.18f - i * 0.27f), 0f);
            vents[i] = MakeEffect("Magma Vent", foot + offset, Vector3.one * 0.38f, FlameColor);
            vents[i].sprite = AttackSprite(2);
            rings[i] = MakeEffect("Eruption Outline", foot + offset, new Vector3(1.65f, 0.72f, 1f), FlameColor);
            rings[i].sprite = shockwave;
        }

        eruptionCount++;
        coreHits = 0;
        chargingUltimate = true;
        ShowWeakPoint(true);
        visual.PlayMelee(windup);
        int warningStep = 0;
        for (float t = 0f; t < windup && coreHits < 3 && !Ended(); t += Time.deltaTime)
        {
            ultimateCharge = t / windup;
            UpdateWarningCue(ref warningStep);
            foreach (SpriteRenderer vent in vents)
            {
                vent.transform.localScale = Vector3.one * (0.38f + ultimateCharge * 0.52f);
                vent.color = new Color(1f, 0.75f, 0.55f, 0.45f + 0.4f * ultimateCharge);
            }
            yield return null;
        }

        chargingUltimate = false;
        foreach (SpriteRenderer ring in rings)
            Destroy(ring.gameObject);
        if (!Ended() && coreHits >= 3)
        {
            visual.ClearAction();
            visual.Flash(new Color32(255, 212, 145, 255), 0.55f);
            vulnerable = true;
            DamageNumber notice = DamageNumber.SpawnBanner(transform.position + Vector3.up * 2.35f,
                "<color=#FFE3A3>ERUPTION INTERRUPTED</color>", 0.62f);
            notice.Lifetime = 1.15f;
            foreach (SpriteRenderer vent in vents)
                vent.enabled = false;
            yield return new WaitForSeconds(2.4f);
        }
        else if (!Ended())
        {
            ShowWeakPoint(false);
            visual.PlayMeleeImpact(0.7f);
            for (int i = 0; i < vents.Length && !Ended(); i++)
            {
                SpriteRenderer vent = vents[i];
                vent.transform.localScale = Vector3.one * 1.2f;
                vent.color = Color.white;
                var plume = SpawnAttackParticle("Magma Burst", 1, vent.transform.position + Vector3.up * 0.38f,
                    0.85f, 0.55f, false);
                plume.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                tower.TakeDamage(attack.damage * (enraged ? 0.34f : 0.43f) *
                    (1f - PlayerStats.HeatScreen), transform.position);
                yield return new WaitForSeconds(0.52f);
            }
            vulnerable = true;
            ShowWeakPoint(true);
            yield return new WaitForSeconds(1.7f);
        }
        vulnerable = false;
        ShowWeakPoint(false);
        foreach (SpriteRenderer vent in vents)
            Destroy(vent.gameObject);
    }

    private void UpdateWarningCue(ref int step)
    {
        if (step > 2 || ultimateCharge < (step == 0 ? 0f : step == 1 ? 0.52f : 0.84f) || Time.deltaTime <= 0f)
            return;

        BattleAudio.PlayChargeWarning(step++);
    }

    private IEnumerator LightningBeam(TowerHealth tower)
    {
        float charge = attack.SpecialWindup(0.95f);
        float duration = attack.SpecialDuration(2.55f);
        Vector3 point = tower.GetBounds().center;
        visual.PlayMelee(charge);
        var warning = MakeEffect("Lightning Target", point, Vector3.one * 0.6f, LightningColor);
        warning.sprite = AttackSprite(0);
        yield return new WaitForSeconds(charge);
        Destroy(warning.gameObject);
        if (Ended())
            yield break;

        visual.PlayMeleeImpact(duration);
        LineRenderer outer = MakeLightning("Lightning Glow", new Color(0.23f, 0.58f, 1f, 0.65f), 9);
        LineRenderer inner = MakeLightning("Lightning Core", new Color32(210, 246, 255, 255), 9);
        LineRenderer branch = MakeLightning("Lightning Branch", LightningColor, 4);
        var points = new Vector3[9];
        var forks = new Vector3[4];
        float nextHit = 0.24f;
        for (float t = 0f; t < duration && !Ended(); t += Time.deltaTime)
        {
            Vector3 start = AttackOrigin(point);
            Vector2 delta = point - start;
            Vector3 normal = new Vector3(-delta.y, delta.x, 0f).normalized;
            float pulse = Mathf.Floor(t * 25f);
            for (int i = 0; i < points.Length; i++)
            {
                float fraction = (float)i / (points.Length - 1);
                float zigzag = Mathf.Sin(pulse * 1.83f + i * 4.21f) * 0.19f;
                points[i] = Vector3.Lerp(start, point, fraction) + normal * (Mathf.Sin(fraction * Mathf.PI) * zigzag);
            }
            for (int i = 0; i < forks.Length; i++)
                forks[i] = points[i + 3] + normal * (i * Mathf.Sin(pulse + i * 0.45f) * 0.12f);
            outer.SetPositions(points);
            inner.SetPositions(points);
            branch.SetPositions(forks);
            outer.widthMultiplier = Mathf.Lerp(0.12f, 0.29f, t / duration);
            inner.widthMultiplier = outer.widthMultiplier * 0.28f;
            branch.widthMultiplier = outer.widthMultiplier * 0.26f;
            if (t >= nextHit)
            {
                tower.TakeDamage(attack.damage * Mathf.Lerp(0.23f, 0.86f, t / duration) *
                    (1f - PlayerStats.GroundRod), transform.position);
                SpawnAttackParticle("Electric Spark", 0, point, outer.widthMultiplier * 3f, 0.15f, false);
                nextHit += 0.36f;
            }
            yield return null;
        }
        Destroy(outer.gameObject);
        Destroy(inner.gameObject);
        Destroy(branch.gameObject);
    }

    private IEnumerator FlameBreath(TowerHealth tower)
    {
        float windup = attack.SpecialWindup(1.05f);
        Vector3 foot = tower.GetBounds().center - Vector3.up * tower.GetBounds().extents.y * 0.63f;
        visual.PlayMelee(windup);
        var scorch = MakeEffect("Scorch Warning", foot, Vector3.one * 0.75f, FlameColor * 0.7f);
        scorch.sprite = AttackSprite(2);
        yield return new WaitForSeconds(windup);
        if (Ended())
        {
            Destroy(scorch.gameObject);
            yield break;
        }

        visual.PlayMeleeImpact(1f);
        Vector3 start = AttackOrigin(foot);
        bool flip = foot.x < start.x;
        for (int burst = 0; burst < 4 && !Ended(); burst++)
        {
            for (int ray = -1; ray <= 1; ray++)
            {
                Vector3 to = foot + Vector3.up * (ray * (0.23f + 0.06f * burst));
                StartCoroutine(FlyFlame(start, to, flip, ray == 0));
            }
            yield return new WaitForSeconds(0.22f);
            if (!Ended())
                tower.TakeDamage(attack.damage * 0.23f * (1f - PlayerStats.HeatScreen), transform.position);
        }
        scorch.color = Color.white;
        scorch.transform.localScale = Vector3.one * 1.18f;
        for (int tick = 0; tick < 3 && !Ended(); tick++)
        {
            yield return new WaitForSeconds(0.6f);
            if (!Ended())
                tower.TakeDamage(attack.damage * 0.16f * (1f - PlayerStats.HeatScreen), transform.position);
        }
        Destroy(scorch.gameObject);
    }

    private IEnumerator FlyFlame(Vector3 from, Vector3 to, bool flip, bool center)
    {
        var flame = SpawnAttackParticle("Flame Breath", 1, from, center ? 0.4f : 0.28f, 0.32f, flip);
        for (float t = 0f; t < 0.28f && !Ended() && flame != null; t += Time.deltaTime)
        {
            float k = t / 0.28f;
            flame.transform.position = Vector3.Lerp(from, to, k);
            flame.transform.localScale = Vector3.one * Mathf.Lerp(0.30f, center ? 0.85f : 0.62f, k);
            flame.color = new Color(1f, 1f, 1f, 1f - 0.45f * k);
            yield return null;
        }
    }

    private Vector3 AttackOrigin(Vector3 target)
    {
        Bounds bounds = visual.visual.bounds;
        return bounds.center + new Vector3(Mathf.Sign(target.x - bounds.center.x) * bounds.extents.x * 0.57f,
            bounds.extents.y * (IsStorm ? 0.37f : 0.08f), 0f);
    }

    private SpriteRenderer SpawnAttackParticle(string label, int art, Vector3 position, float size, float lifetime, bool flip)
    {
        var sprite = MakeEffect(label, position, Vector3.one * size, Color.white);
        sprite.sprite = AttackSprite(art);
        sprite.flipX = flip;
        Destroy(sprite.gameObject, lifetime);
        return sprite;
    }

    private LineRenderer MakeLightning(string label, Color color, int pointCount)
    {
        var effectObject = new GameObject(label);
        effectObject.transform.SetParent(transform, false);
        var line = effectObject.AddComponent<LineRenderer>();
        if (lightningMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                lightningMaterial = new Material(shader);
        }
        if (lightningMaterial != null)
            line.sharedMaterial = lightningMaterial;
        line.startColor = color;
        line.endColor = color;
        line.sortingLayerID = visual.visual.sortingLayerID;
        line.sortingOrder = visual.visual.sortingOrder + 2;
        line.numCornerVertices = 2;
        line.positionCount = pointCount;
        return line;
    }

    private static Sprite AttackSprite(int index)
    {
        if (attackArt[index] != null)
            return attackArt[index];

        Texture2D sheet = Resources.Load<Texture2D>("Doomspire/ElementalAttackEffects");
        if (sheet == null)
            return effect ?? (effect = CreateEffectSprite());

        int width = sheet.width / 2;
        int height = sheet.height / 2;
        var rect = new Rect((index % 2) * width, (1 - index / 2) * height, width, height);
        attackArt[index] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), height,
            0, SpriteMeshType.FullRect);
        return attackArt[index];
    }
}
