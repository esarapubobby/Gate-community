using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to the UI "Panel" GameObject (the parent of the welcome texts).
/// Call Show() to fade the panel in, hold, then fade it out.
/// </summary>
public class WelcomeUI : MonoBehaviour
{
    public CanvasGroup panel;
    public float fadeIn = 1.1f;
    public float hold = 2.4f;
    public float fadeOut = 1.1f;

    private Coroutine routine;

    void Awake()
    {
        if (panel != null)
            panel.alpha = 0f;
    }

    public void Show()
    {
        AudioDirector.PlayWelcome();
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(FadeSequence());
    }

    IEnumerator FadeSequence()
    {
        yield return Fade(panel.alpha, 1f, fadeIn);
        yield return new WaitForSeconds(hold);
        yield return Fade(1f, 0f, fadeOut);
        routine = null;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (panel != null)
                panel.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (panel != null)
            panel.alpha = to;
    }
}
