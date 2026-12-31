using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenuController : MonoBehaviour
{
    public string gameSceneName = "Village_Final_Night";
    public GameObject mainMenuPanel;
    public GameObject introPanel;
    public GameObject tutorialPanel;
    public TMP_Text introText;
    [TextArea(5, 10)]
    public string introStory = "Years of brutal war have left the kingdom in ruins.\n\nYou are a prisoner, captured during the final battles and locked away in a village cell.\n\nTonight, a drunken soldier forgot to lock your cell door. This may be your only chance.\n\nEscape the prison, find a soldier's uniform inside a nearby house, and wear it to pass the guards unnoticed.\n\nReach the village exit before anyone discovers who you really are.";
    [Min(0.001f)]
    public float characterDelay = 0.035f;

    private Coroutine typingCoroutine;
    private bool introActive;
    private bool tutorialOpen;

    private void Awake()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (introPanel != null)
            introPanel.SetActive(false);

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);
    }

    private void Update()
    {
        if (introActive && !tutorialOpen && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            SkipIntro();
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        tutorialOpen = false;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        if (introPanel == null || introText == null)
        {
            LoadGame();
            return;
        }

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        introPanel.SetActive(true);
        introActive = true;
        introText.text = string.Empty;
        typingCoroutine = StartCoroutine(TypeIntro());
    }

    private IEnumerator TypeIntro()
    {
        foreach (char character in introStory)
        {
            if (!introActive)
                yield break;

            introText.text += character;
            yield return new WaitForSecondsRealtime(characterDelay);
        }

        typingCoroutine = null;
    }

    public void OpenTutorial()
    {
        if (tutorialPanel == null)
            return;

        tutorialOpen = true;

        if (introPanel != null)
            introPanel.SetActive(false);

        tutorialPanel.SetActive(true);
    }

    public void BackToIntro()
    {
        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        if (introPanel != null)
            introPanel.SetActive(true);

        tutorialOpen = false;
    }

    public void SkipIntro()
    {
        if (!introActive || tutorialOpen)
            return;

        introActive = false;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        LoadGame();
    }

    private void LoadGame()
    {
        introActive = false;
        tutorialOpen = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        MenuMusicPersistence.StopMusic();
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
