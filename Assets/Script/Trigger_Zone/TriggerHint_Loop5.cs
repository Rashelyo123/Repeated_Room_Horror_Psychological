using System.Collections;
using UnityEngine;

public class TriggerHint : MonoBehaviour
{
    [SerializeField] CanvasGroup hintUI;
    [SerializeField] float fadeIn = 0.5f;
    [SerializeField] float hold = 3f;
    [SerializeField] float fadeOut = 2f;

    void Start() => hintUI.alpha = 0f;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        GetComponent<Collider>().enabled = false; // cuma sekali
        StartCoroutine(ShowHint());
    }

    IEnumerator ShowHint()
    {
        for (float t = 0; t < fadeIn; t += Time.deltaTime)
        {
            hintUI.alpha = t / fadeIn;
            yield return null;
        }

        // denyut halus selama tampil
        for (float t = 0; t < hold; t += Time.deltaTime)
        {
            hintUI.alpha = 0.8f + 0.2f * Mathf.Cos(t * 4f);
            yield return null;
        }

        float start = hintUI.alpha;
        for (float t = 0; t < fadeOut; t += Time.deltaTime)
        {
            hintUI.alpha = Mathf.Lerp(start, 0f, t / fadeOut);
            yield return null;
        }

        hintUI.alpha = 0f;
    }
}