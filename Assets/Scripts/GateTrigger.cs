using System.Collections;
using UnityEngine;

/// <summary>
/// Attached to the "GateTrigger" object (a trigger volume placed between
/// the player's start position and the gate). Polls for the player
/// entering the volume, then plays the existing gate animation and
/// freezes it on the last frame so the gate stays open.
/// </summary>
public class GateTrigger : MonoBehaviour
{
    public Transform player;              // the FirstPersonController player transform
    public Animator gateAnimator;         // Animator on the gate (controller "gateUnity2")
    public string gateStateName = "Gate Animation";
    public float triggerRadius = 3f;
    public float openDuration = 1f;       // length of the existing clip
    [Tooltip("Seconds after the gate starts opening before the welcome message appears.")]
    public float welcomeDelay = 0.9f;

    private bool gateOpen;
    private bool welcomeShown;
    private float gateOpenedAt;

    void Awake()
    {
        ResolveAnimator();
        // The controller has a single looping state that would otherwise play on
        // scene start. Keep the gate closed until the player approaches.
        if (gateAnimator != null)
        {
            gateAnimator.Play(gateStateName, 0, 0f);
            gateAnimator.Update(0f);
            gateAnimator.enabled = false;
        }
    }

    void ResolveAnimator()
    {
        if (gateAnimator != null) return;
        var gate = GameObject.Find("environmnet/final fence gate ex/gateUnity2");
        if (gate != null) gateAnimator = gate.GetComponent<Animator>();
    }

    void Update()
    {
        if (player == null)
            return;

        if (!gateOpen && Vector3.Distance(player.position, transform.position) < triggerRadius)
        {
            OpenGate();
        }

        // Greet them as soon as the gate is open (no need to walk through first).
        if (gateOpen && !welcomeShown && Time.time >= gateOpenedAt + welcomeDelay)
        {
            welcomeShown = true;
            var welcome = FindFirstObjectByType<WelcomeUI>();
            if (welcome != null)
                welcome.Show();
        }
    }

    public void OpenGate()
    {
        if (gateOpen)
            return;
        gateOpen = true;
        gateOpenedAt = Time.time;

        if (gateAnimator == null)
        {
            var gate = GameObject.Find("environmnet/final fence gate ex/gateUnity2");
            if (gate != null)
                gateAnimator = gate.GetComponent<Animator>();
        }

        if (gateAnimator == null)
        {
            Debug.LogWarning("GateTrigger: no gate Animator assigned/found.");
            return;
        }

        gateAnimator.enabled = true;
        gateAnimator.speed = 1f;
        gateAnimator.Play(gateStateName, 0, 0f);
        StartCoroutine(FreezeOpen());
    }

    IEnumerator FreezeOpen()
    {
        // Let the existing clip play once, then hold the last frame.
        yield return new WaitForSeconds(Mathf.Max(0.1f, openDuration - 0.02f));
        gateAnimator.speed = 0f;
    }
}
