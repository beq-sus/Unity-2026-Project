using System.Collections;
using UnityEngine;

// Mossback Golem — slow tank that hits the tower hard.
//   - Disguise: spawns as a mossy boulder and sits still until it wakes up
//     (after a few seconds, or right away if the player clicks it).
//   - Twist: below 50% HP its moss falls off — it moves faster but takes more damage.
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class MossbackGolem : MonoBehaviour
{
    [Header("Disguise")]
    public bool startDisguised = true;
    public Sprite rockSprite;
    public Vector2 dormantTime = new Vector2(2f, 3.5f);
    public float wakeShakeTime = 0.6f;

    [Header("Moss falls off")]
    [Range(0f, 1f)] public float mossLossHealthFraction = 0.5f;
    public Sprite[] bareFrames;
    public Sprite mossChunkSprite;
    public int mossChunkCount = 6;
    public float bareSpeedMultiplier = 1.8f;
    public float bareDamageTakenMultiplier = 1.5f;

    EnemyHealth health;
    EnemyMovement movement;
    EnemyVisual visual;
    bool dormant;
    bool waking;
    bool mossLost;

    public bool IsDormant => dormant;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
        visual = GetComponent<EnemyVisual>();
    }

    void Start()
    {
        if (startDisguised && rockSprite != null && visual != null && visual.visual != null)
            StartCoroutine(Disguise());
    }

    IEnumerator Disguise()
    {
        dormant = true;
        movement.enabled = false;
        visual.animate = false;
        visual.visual.sprite = rockSprite;
        visual.visual.flipX = false;

        float wait = Random.Range(dormantTime.x, dormantTime.y);
        float t = 0f;
        while (t < wait && !waking)
        {
            t += Time.deltaTime;
            yield return null;
        }

        yield return Wake();
    }

    IEnumerator Wake()
    {
        waking = true;
        Transform v = visual.visual.transform;
        Vector3 basePos = v.localPosition;

        // Rumble before standing up.
        float t = 0f;
        while (t < wakeShakeTime)
        {
            t += Time.deltaTime;
            float strength = 0.06f * (1f - t / wakeShakeTime * 0.5f);
            v.localPosition = basePos + new Vector3(Mathf.Sin(t * 70f) * strength, 0f, 0f);
            yield return null;
        }
        v.localPosition = basePos;

        dormant = false;
        visual.animate = true;
        visual.SetFrames(visual.walkFrames);
        movement.enabled = true;
    }

    // Sent by EnemyHealth after every hit.
    void OnEnemyDamaged()
    {
        // Clicking the "rock" gives the disguise away.
        if (dormant)
            waking = true;

        if (!mossLost && health.currentHealth > 0 && health.GetHealthFraction() <= mossLossHealthFraction)
            LoseMoss();
    }

    void LoseMoss()
    {
        mossLost = true;

        movement.speed *= bareSpeedMultiplier;
        health.damageTakenMultiplier *= bareDamageTakenMultiplier;

        if (visual != null)
        {
            if (bareFrames != null && bareFrames.Length > 0 && !dormant)
                visual.SetFrames(bareFrames);
            else if (bareFrames != null && bareFrames.Length > 0)
                visual.walkFrames = bareFrames; // swapped in when it wakes
            if (bareFrames != null && bareFrames.Length >= 3)
                visual.SetMeleeFrames(bareFrames[1], bareFrames[2]);
            visual.animationSpeed = bareSpeedMultiplier;
        }

        if (mossChunkSprite != null)
        {
            for (int i = 0; i < mossChunkCount; i++)
                FallingDebris.Spawn(mossChunkSprite, transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 0.6f), 0f), 0.35f);
        }
    }
}
