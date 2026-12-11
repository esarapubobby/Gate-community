using UnityEngine;

/// <summary>
/// A place of interest. Walking into its trigger shows a one-off discovery
/// toast and removes the floating marker. Adds a little purpose to exploring.
/// </summary>
public class ExploreSpot : MonoBehaviour
{
    public string title = "Place of Interest";
    public Transform marker;
    public float spinSpeed = 45f;
    public float bobAmplitude = 0.12f;
    public float bobSpeed = 1.6f;

    public static int Discovered { get; private set; }

    private bool found;
    private Vector3 markerBase;
    private float phase;

    void Start()
    {
        if (marker != null)
        {
            markerBase = marker.localPosition;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    void Update()
    {
        if (found || marker == null) return;

        marker.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        var p = markerBase;
        p.y += Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude;
        marker.localPosition = p;
    }

    void OnTriggerEnter(Collider other)
    {
        if (found) return;
        if (other.GetComponentInParent<FirstPersonController>() == null) return;

        found = true;
        Discovered++;
        DiscoveryUI.Show("DISCOVERED   \u00b7   " + title.ToUpperInvariant());

        if (marker != null)
        {
            marker.gameObject.SetActive(false);
        }
    }
}
