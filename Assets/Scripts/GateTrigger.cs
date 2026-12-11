
using System.Collections;
using UnityEngine;

public class GateTrigger : MonoBehaviour
{
    [Header("Gate")]
    public Transform player;
    public Animator gateAnimator;
    public string gateStateName = "Gate Animation";
    public float triggerRadius = 3f;

    [Header("Welcome Message")]
    public float welcomeDelay = 0.9f;

    private bool gateOpen;
    private bool welcomeShown;
    private float gateOpenedAt;

    void Awake()
    {
        ResolveAnimator();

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

        var gate = GameObject.Find(
            "environmnet/final fence gate ex/gateUnity2"
        );

        if (gate != null)
            gateAnimator = gate.GetComponent<Animator>();
    }

    void Update()
    {
        if (player == null) return;

        if (!gateOpen &&
            Vector3.Distance(player.position, transform.position) < triggerRadius)
        {
            OpenGate();
        }

        if (gateOpen && !welcomeShown &&
            Time.time >= gateOpenedAt + welcomeDelay)
        {
            welcomeShown = true;

            var welcome = FindFirstObjectByType<WelcomeUI>();

            if (welcome != null)
                welcome.Show();
        }
    }

    public void OpenGate()
    {
        if (gateOpen) return;

        ResolveAnimator();

        if (gateAnimator == null)
        {
            Debug.LogWarning("GateTrigger: No gate Animator found.");
            return;
        }

        gateOpen = true;
        gateOpenedAt = Time.time;

        AudioDirector.PlayGateOpen();

        gateAnimator.enabled = true;
        gateAnimator.speed = 1f;
        gateAnimator.Play(gateStateName, 0, 0f);
        gateAnimator.Update(0f);

        float animationLength =
            gateAnimator.GetCurrentAnimatorStateInfo(0).length;

        Debug.Log("Gate animation length: " + animationLength);

        StartCoroutine(PlayAndFreeze(animationLength));
    }

    IEnumerator PlayAndFreeze(float animationLength)
    {
        // Wait until almost the end of the animation.
        float waitTime = Mathf.Max(0.01f, animationLength - 0.03f);

        yield return new WaitForSeconds(waitTime);

        // Freeze the gate in its open position.
        gateAnimator.speed = 0f;
    }
}
