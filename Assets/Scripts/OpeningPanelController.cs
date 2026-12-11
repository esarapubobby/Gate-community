
using System.Collections;
using UnityEngine;

public class OpeningPanelController : MonoBehaviour
{
    [Header("Opening Panel")]
    public CanvasGroup openingPanel;
    public float fadeInDuration = 1.2f;
    public float fadeOutDuration = 0.8f;

    [Header("Player")]
    public Behaviour playerController;

    private bool isClosing;

    void Start()
    {
        // Show cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disable player movement
        if (playerController != null)
            playerController.enabled = false;

        // Prepare opening panel
        openingPanel.gameObject.SetActive(true);
        openingPanel.alpha = 0f;
        openingPanel.interactable = false;
        openingPanel.blocksRaycasts = true;

        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float timer = 0f;

        while (timer < fadeInDuration)
        {
            timer += Time.unscaledDeltaTime;

            openingPanel.alpha = Mathf.Lerp(
                0f, 1f, timer / fadeInDuration
            );

            yield return null;
        }

        openingPanel.alpha = 1f;
        openingPanel.interactable = true;
    }

    public void EnterCommunity()
    {
        if (isClosing) return;


        isClosing = true;
        openingPanel.interactable = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        AudioDirector.Instance.playButtonClick();

        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float timer = 0f;

        while (timer < fadeOutDuration)
        {
            timer += Time.unscaledDeltaTime;

            openingPanel.alpha = Mathf.Lerp(
                1f, 0f, timer / fadeOutDuration
            );

            yield return null;
        }

        openingPanel.alpha = 0f;
        openingPanel.gameObject.SetActive(false);

        // Enable player movement
        if (playerController != null)
            playerController.enabled = true;

        // Lock cursor for gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
