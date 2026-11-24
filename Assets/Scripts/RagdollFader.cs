using System.Collections;
using UnityEngine;

// fades out the ragdoll and then destroys it
public class RagdollFader : MonoBehaviour
{
    public void Begin(float delay, float duration)
    {
        StartCoroutine(FadeAndDestroy(delay, duration));
    }

    IEnumerator FadeAndDestroy(float delay, float duration)
    {
        yield return new WaitForSeconds(delay);
        var renderers   = GetComponentsInChildren<SpriteRenderer>(true);
        var startAlphas = new float[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
            startAlphas[i] = renderers[i].color.a;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                var c = renderers[i].color;
                c.a = Mathf.Lerp(startAlphas[i], 0f, t);
                renderers[i].color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}
