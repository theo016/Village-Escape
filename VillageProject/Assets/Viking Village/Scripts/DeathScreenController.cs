using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DeathScreenController : MonoBehaviour
{
    [Header("References")]
    public PlayerStats playerStats;
    public GameObject deathPanel;
    public Button restartButton;
    public Button quitButton;
    public string mainMenuSceneName = "MainMenu";
    public GameObject interactionReticle;
    public Camera blurCamera;

    [Header("Death Transition")]
    public float transitionDuration = 2f;
    [Range(0f, 0.5f)] public float maximumBlur = 0.3f;
    public AudioClip deathSound;
    [Range(0f, 1f)] public float deathSoundVolume = 1f;

    private const int DeathVolumeLayer = 31;

    private FirstPersonController playerController;
    private PlayerInteraction playerInteraction;
    private CanvasGroup deathCanvasGroup;
    private AudioSource deathAudioSource;
    private DepthOfField depthOfField;
    private Volume runtimeVolume;
    private VolumeProfile runtimeProfile;
    private UniversalAdditionalCameraData cameraData;
    private bool originalPostProcessing;
    private LayerMask originalVolumeLayerMask;
    private AudioSource[] gameplayAudioSources;
    private bool[] originalIgnoreListenerPause;
    private bool deathScreenShown;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats != null)
        {
            playerController = playerStats.GetComponent<FirstPersonController>();
            playerInteraction = playerStats.GetComponent<PlayerInteraction>();
        }

        if (playerInteraction == null)
            playerInteraction = FindFirstObjectByType<PlayerInteraction>();

        if (blurCamera == null && playerInteraction != null)
            blurCamera = playerInteraction.playerCamera;

        if (blurCamera == null)
            blurCamera = Camera.main;

        if (deathPanel != null)
        {
            deathCanvasGroup = deathPanel.GetComponent<CanvasGroup>();
            if (deathCanvasGroup == null)
                deathCanvasGroup = deathPanel.AddComponent<CanvasGroup>();

            deathCanvasGroup.alpha = 0f;
            deathCanvasGroup.interactable = false;
            deathCanvasGroup.blocksRaycasts = false;
            deathPanel.SetActive(false);
        }

        deathAudioSource = gameObject.AddComponent<AudioSource>();
        deathAudioSource.playOnAwake = false;
        deathAudioSource.loop = false;
        deathAudioSource.spatialBlend = 0f;
        deathAudioSource.ignoreListenerPause = true;

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        SetupBlur();
    }

    private void Update()
    {
        if (!deathScreenShown && playerStats != null && playerStats.IsDead)
            BeginDeathTransition();
    }

    private void SetupBlur()
    {
        if (blurCamera == null)
            return;

        cameraData = blurCamera.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null)
            cameraData = blurCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();

        originalPostProcessing = cameraData.renderPostProcessing;
        originalVolumeLayerMask = cameraData.volumeLayerMask;

        GameObject volumeObject = new GameObject("DeathBlurVolumeRuntime");
        volumeObject.layer = DeathVolumeLayer;
        volumeObject.transform.SetParent(blurCamera.transform, false);

        runtimeVolume = volumeObject.AddComponent<Volume>();
        runtimeVolume.isGlobal = true;
        runtimeVolume.priority = 1000f;
        runtimeVolume.weight = 0f;

        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        runtimeVolume.profile = runtimeProfile;

        depthOfField = runtimeProfile.Add<DepthOfField>(true);
        depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
        depthOfField.gaussianStart.Override(0.5f);
        depthOfField.gaussianEnd.Override(8f);
        depthOfField.gaussianMaxRadius.Override(Mathf.Clamp(maximumBlur, 0f, 0.4f));
    }

    private void BeginDeathTransition()
    {
        deathScreenShown = true;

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

        if (deathPanel != null)
        {
            deathPanel.SetActive(true);
            if (deathCanvasGroup != null)
            {
                deathCanvasGroup.alpha = 0f;
                deathCanvasGroup.interactable = false;
                deathCanvasGroup.blocksRaycasts = false;
            }
        }

        ActivateDeathOnlyPostProcessing();
        PauseGameplayAudio();

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (deathSound != null && deathAudioSource != null)
            deathAudioSource.PlayOneShot(deathSound, deathSoundVolume);

        StartCoroutine(PlayDeathTransition());
    }

    private void ActivateDeathOnlyPostProcessing()
    {
        if (cameraData == null || runtimeVolume == null || depthOfField == null)
            return;

        cameraData.volumeLayerMask = 1 << DeathVolumeLayer;
        cameraData.renderPostProcessing = true;
    }

    private void PauseGameplayAudio()
    {
        AudioListener.pause = true;

        gameplayAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        originalIgnoreListenerPause = new bool[gameplayAudioSources.Length];

        for (int i = 0; i < gameplayAudioSources.Length; i++)
        {
            AudioSource source = gameplayAudioSources[i];
            if (source == null)
                continue;

            originalIgnoreListenerPause[i] = source.ignoreListenerPause;
            if (source != deathAudioSource)
                source.ignoreListenerPause = false;
        }
    }

    private IEnumerator PlayDeathTransition()
    {
        float duration = Mathf.Max(0.01f, transitionDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            if (deathCanvasGroup != null)
                deathCanvasGroup.alpha = smoothT;

            if (runtimeVolume != null)
                runtimeVolume.weight = smoothT;

            yield return null;
        }

        if (deathCanvasGroup != null)
        {
            deathCanvasGroup.alpha = 1f;
            deathCanvasGroup.interactable = true;
            deathCanvasGroup.blocksRaycasts = true;
        }

        if (runtimeVolume != null)
            runtimeVolume.weight = 1f;
    }

    private void RestoreAudioAndCamera()
    {
        AudioListener.pause = false;

        if (gameplayAudioSources != null && originalIgnoreListenerPause != null)
        {
            int count = Mathf.Min(gameplayAudioSources.Length, originalIgnoreListenerPause.Length);
            for (int i = 0; i < count; i++)
            {
                if (gameplayAudioSources[i] != null)
                    gameplayAudioSources[i].ignoreListenerPause = originalIgnoreListenerPause[i];
            }
        }

        if (cameraData != null)
        {
            cameraData.renderPostProcessing = originalPostProcessing;
            cameraData.volumeLayerMask = originalVolumeLayerMask;
        }

        Time.timeScale = 1f;
    }

    public void RestartGame()
    {
        RestoreAudioAndCamera();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        RestoreAudioAndCamera();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (deathScreenShown)
            RestoreAudioAndCamera();

        if (runtimeProfile != null)
            Destroy(runtimeProfile);

        if (runtimeVolume != null)
            Destroy(runtimeVolume.gameObject);
    }
}
