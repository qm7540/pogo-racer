using UnityEngine;

// Blood splat on hit, built in code so it doesn't need a prefab.
public class BloodEffect : MonoBehaviour
{
    public static void Spawn(Vector2 position)
    {
        var go = new GameObject("BloodEffect");
        go.transform.position = position;
        go.AddComponent<BloodEffect>();
    }

    // shared so the texture is only built once
    static Sprite dotSprite;

    Transform[] dots;
    SpriteRenderer[] dropSR;
    Vector2[] dropVel;
    float t;
    float lifetime = 0.55f;

    void Start()
    {
        if (dotSprite == null)
        {
            var tex = new Texture2D(4, 4);
            tex.filterMode = FilterMode.Point;
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            dotSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        int n = Random.Range(6, 10);
        dots    = new Transform[n];
        dropSR  = new SpriteRenderer[n];
        dropVel = new Vector2[n];

        for (int i = 0; i < n; i++)
        {
            var child = new GameObject("d");
            child.transform.SetParent(transform, false);
            child.transform.localScale = Vector3.one * Random.Range(0.2f, 0.5f);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = dotSprite;
            sr.color = new Color(0.8f, 0.05f, 0.05f);  // Color.red was too bright
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 100;
            float speed = Random.Range(5f, 12f);
            // keep y positive so drops arc upwards first, looks better than shooting straight out
            dropVel[i] = new Vector2(
                Random.Range(-speed, speed),
                Random.Range(2f, speed)
            );
            dots[i]   = child.transform;
            dropSR[i] = sr;
        }

        Destroy(gameObject, lifetime + 0.1f);
    }

    void Update()
    {
        t += Time.deltaTime;
        float alpha = Mathf.Clamp01(1f - t / lifetime);
        var col = new Color(0.8f, 0.05f, 0.05f, alpha);

        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == null) continue;
            dots[i].position += (Vector3)(dropVel[i] * Time.deltaTime);
            dropVel[i] += Vector2.down * 18f * Time.deltaTime;
            dropSR[i].color = col;
        }
    }
}
