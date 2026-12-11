using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bottom-of-screen toast that appears when the player discovers a place.
/// One instance lives in the scene (created by the entrance setup).
/// </summary>
public class DiscoveryUI : MonoBehaviour
{
    public CanvasGroup group;
    public Text label;
    public float fadeIn = 0.35f;
    public float hold = 3f;
    public float fadeOut = 0.7f;

    static DiscoveryUI instance;
    Coroutine routine;

    void Awake()
    {
        instance = this;
        if (group != null) group.alpha = 0f;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Show(string text)
    {
        if (instance != null) instance.ShowInternal(text);
    }

    void ShowInternal(string text)
    {
        AudioDirector.PlayBell();
        if (label != null) label.text = text;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return Fade(0f, 1f, fadeIn);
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
            if (group != null) group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (group != null) group.alpha = to;
    }
}
