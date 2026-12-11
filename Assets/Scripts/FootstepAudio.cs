using UnityEngine;

/// <summary>
/// Plays footstep clips as the character walks/runs on the ground.
/// Distance-based, so the cadence follows actual speed.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FootstepAudio : MonoBehaviour
{
    public AudioClip[] clips;
    public float walkInterval = 0.55f;   // seconds between steps at walk speed
    public float runInterval = 0.34f;    // ... and while running
    public float minSpeed = 0.7f;
    public float volume = 0.45f;

    CharacterController controller;
    AudioSource source;
    Vector3 lastPos;
    float stepMeter;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        lastPos = transform.position;
    }

    void Update()
    {
        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        delta.y = 0f;

        if (!controller.isGrounded || clips == null || clips.Length == 0)
        {
            stepMeter = 0f;
            return;
        }

        float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        if (speed < minSpeed)
        {
            stepMeter = 0f;
            return;
        }

        stepMeter += delta.magnitude;
        float interval = Mathf.Lerp(walkInterval * 1.3f, runInterval * 0.85f,
                                    Mathf.InverseLerp(1.5f, 8f, speed));
        if (stepMeter >= interval)
        {
            stepMeter = 0f;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            // Running slightly higher/louder, with small random pitch so loops don't feel robotic.
            source.pitch = Random.Range(0.94f, 1.06f) * (speed > 5.5f ? 1.04f : 1f);
            source.PlayOneShot(clip, Mathf.Clamp01(volume * (speed > 5.5f ? 1.15f : 1f)));
        }
    }
}
