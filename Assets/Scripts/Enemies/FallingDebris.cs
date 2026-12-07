using UnityEngine;

// Small sprite that pops up, falls, spins and fades out (moss chunks from the Mossback Golem).
public class FallingDebris : MonoBehaviour
{
    Vector2 velocity;
    float spin;
    float life;
    float age;
    float groundY;
    SpriteRenderer sr;

    public static FallingDebris Spawn(Sprite sprite, Vector3 position, float size)
    {
        var go = new GameObject("Debris");
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        float width = sprite.bounds.size.x;
        float scale = size / Mathf.Max(0.01f, width) * Random.Range(0.7f, 1.2f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var debris = go.AddComponent<FallingDebris>();
        debris.sr = sr;
        debris.velocity = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(1.5f, 3f));
        debris.spin = Random.Range(-360f, 360f);
        debris.life = Random.Range(0.9f, 1.3f);
        debris.groundY = position.y - Random.Range(0.5f, 0.9f);
        return debris;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 p = transform.position;
        if (p.y > groundY || velocity.y > 0f)
        {
            velocity.y -= 9f * Time.deltaTime;
            p += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
        }
        if (p.y < groundY && velocity.y < 0f)
        {
            p.y = groundY;   // lands on the grass and stays
            velocity = Vector2.zero;
        }
        transform.position = p;

        float fade = Mathf.Clamp01((life - age) / 0.4f);
        Color c = sr.color;
        c.a = fade;
        sr.color = c;
    }
}
