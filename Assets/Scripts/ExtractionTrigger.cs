using UnityEngine;

// The helicopter pickup zone at the end of the level.
[RequireComponent(typeof(Collider2D))]
public class ExtractionTrigger : MonoBehaviour
{
    void Awake()
    {
        // force trigger mode so it can't accidentally be left solid in the editor
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var control = other.GetComponentInParent<PlayerControl>();
        if (control == null) return;

        if (control.GetComponent<AIControl>() != null)
        {
            RoundManager.Instance?.OnBotExtracted(control);
            return;
        }

        RoundManager.Instance?.OnPlayerExtracted();
    }
}
