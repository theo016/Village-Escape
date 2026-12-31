using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class EscapeExitTrigger : MonoBehaviour
{
    [Header("References")]
    public PlayerDisguise playerDisguise;
    public GameObject victoryPanel;
    public GameObject interactionReticle;

    [Header("Victory Transition")]
    public float fadeDuration = 2f;
    public AudioClip victorySound;
    [Range(0f, 1f)] public float victorySoundVolume = 1f;
    public bool requireDisguise = true;
    public string mainMenuSceneName = "MainMenu";

    private static bool victoryStarted;
    private CanvasGroup victoryCanvasGroup;
    private AudioSource victoryAudioSource;
    private FirstPersonController playerController;
    private PlayerInteraction playerInteraction;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        victoryStarted = false;
    }

    private void Awake()
    {
        BoxCollider triggerCollider = GetComponent<BoxCollider>();
        triggerCollider.isTrigger = true;

        if (playerDisguise == null)
            playerDisguise = FindFirstObjectByType<PlayerDisguise>();

        if (playerDisguise != null)
        {
            playerController = playerDisguise.GetComponent<FirstPersonController>();
            playerInteraction = playerDisguise.GetComponent<PlayerInteraction>();
        }

        if (victoryPanel != null)
        {
            victoryCanvasGroup = victoryPanel.GetComponent<CanvasGroup>();
            if (victoryCanvasGroup == null)
                victoryCanvasGroup = victoryPanel.AddComponent<CanvasGroup>();

            victoryCanvasGroup.alpha = 0f;
            victoryCanvasGroup.interactable = false;
            victoryCanvasGroup.blocksRaycasts = false;
            victoryPanel.SetActive(false);
        }

        victoryAudioSource = gameObject.AddComponent<AudioSource>();
        victoryAudioSource.playOnAwake = false;
        victoryAudioSource.loop = false;
        victoryAudioSource.spatialBlend = 0f;
        victoryAudioSource.ignoreListenerPause = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (victoryStarted || playerDisguise == null)
            return;

        Transform otherTransform = other.transform;
        Transform playerTransform = playerDisguise.transform;

        if (otherTransform != playerTransform && !otherTransform.IsChildOf(playerTransform))
            return;

        if (requireDisguise && !playerDisguise.IsDisguised)
            return;

        BeginVictory();
    }

    private void BeginVictory()
    {
        if (victoryStarted)
            return;

        victoryStarted = true;

        if (playerController != null)
            playerController.enabled = false;

        if (playerInteraction != null)
        {
            playerInteraction.enabled = false;
            if (playerInteraction.interactionPrompt != null)
                playerInteraction.interactionPrompt.SetActive(false);
        }

        if (interactionReticle != null)
            interactionReticle.SetActive(false);

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victoryCanvasGroup != null)
            {
                victoryCanvasGroup.alpha = 0f;
                victoryCanvasGroup.interactable = false;
                victoryCanvasGroup.blocksRaycasts = false;
            }
        }

        PauseGameplayAudio();
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (victorySound != null && victoryAudioSource != null)
            victoryAudioSource.PlayOneShot(victorySound, victorySoundVolume);

        StartCoroutine(FadeVictoryPanel());
    }

    public void RestartGame()
    {
        victoryStarted = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        victoryStarted = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void PauseGameplayAudio()
    {
        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);

        foreach (AudioSource source in sources)
        {
            if (source != null && source != victoryAudioSource)
                source.ignoreListenerPause = false;
        }

        AudioListener.pause = true;
    }

    private IEnumerator FadeVictoryPanel()
    {
        if (victoryCanvasGroup == null)
            yield break;

        float duration = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            victoryCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }

        victoryCanvasGroup.alpha = 1f;
        victoryCanvasGroup.interactable = true;
        victoryCanvasGroup.blocksRaycasts = true;
    }
}
