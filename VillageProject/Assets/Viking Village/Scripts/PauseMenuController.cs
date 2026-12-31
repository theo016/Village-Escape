using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private GameObject interactionReticle;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused;
    private bool previousPlayerControllerEnabled;
    private bool previousPlayerInteractionEnabled;
    private bool previousReticleActive;
    private bool previousAudioListenerPaused;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockState;
    private float previousTimeScale;

    private void Awake()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (playerController == null || playerInteraction == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                if (playerController == null)
                    playerController = player.GetComponent<FirstPersonController>();

                if (playerInteraction == null)
                    playerInteraction = player.GetComponent<PlayerInteraction>();
            }
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (isPaused)
        {
            ResumeGame();
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        PauseGame();
    }

    public void PauseGame()
    {
        if (isPaused || pausePanel == null)
            return;

        isPaused = true;
        previousTimeScale = Time.timeScale;
        previousAudioListenerPaused = AudioListener.pause;
        previousCursorVisible = Cursor.visible;
        previousCursorLockState = Cursor.lockState;
        previousPlayerControllerEnabled = playerController != null && playerController.enabled;
        previousPlayerInteractionEnabled = playerInteraction != null && playerInteraction.enabled;
        previousReticleActive = interactionReticle != null && interactionReticle.activeSelf;

        pausePanel.SetActive(true);

        if (playerController != null)
            playerController.enabled = false;

        if (playerInteraction != null)
            playerInteraction.enabled = false;

        if (interactionReticle != null)
            interactionReticle.SetActive(false);

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        isPaused = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioListenerPaused;
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;

        if (playerController != null)
            playerController.enabled = previousPlayerControllerEnabled;

        if (playerInteraction != null)
            playerInteraction.enabled = previousPlayerInteractionEnabled;

        if (interactionReticle != null)
            interactionReticle.SetActive(previousReticleActive);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
