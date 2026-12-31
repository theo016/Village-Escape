
using UnityEngine;
using System.Collections;

public class DrawerController : MonoBehaviour
{
    [Header("Drawer Settings")]
    public Vector3 openOffset = new Vector3(0f, 0f, -0.3f);
    public float slideSpeed = 1.5f;

    [Header("Audio")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public float openSoundDuration = 0.7f;
    public float closeSoundDuration = 0.7f;
    public float soundVolume = 0.8f;

    private AudioSource audioSource;
    private Coroutine soundCoroutine;

    private Vector3 closedPosition;
    private Vector3 openPosition;

    private bool isOpen = false;

    void Start()
    {
        closedPosition = transform.localPosition;
        openPosition = closedPosition + openOffset;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 12f;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 12f;
    }

    void Update()
    {

        Vector3 targetPosition =
            isOpen ? openPosition : closedPosition;


        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition,
            targetPosition,
            slideSpeed * Time.deltaTime
        );
    }

    public void ToggleDrawer()
    {
        isOpen = !isOpen;

        if (isOpen)
            PlayTimedSound(openSound, openSoundDuration);
        else
            PlayTimedSound(closeSound, closeSoundDuration);
    }

    private void PlayTimedSound(AudioClip clip, float duration)
    {
        if (clip == null || audioSource == null)
            return;

        if (soundCoroutine != null)
            StopCoroutine(soundCoroutine);

        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.volume = soundVolume;
        audioSource.Play();

        soundCoroutine = StartCoroutine(StopSoundAfter(duration));
    }

    private IEnumerator StopSoundAfter(float duration)
    {
        yield return new WaitForSeconds(duration);

        audioSource.Stop();
        soundCoroutine = null;
    }
}
