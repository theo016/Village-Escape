using UnityEngine;
using System.Collections;

public class ChestController : MonoBehaviour
{
    [Header("Chest Doors")]
    public Transform leftDoor;
    public Transform rightDoor;

    [Header("Animation Settings")]
    public float openAngle = 90f;
    public float rotationSpeed = 180f;

    [Header("Audio")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public float soundVolume = 0.8f;
    public float openSoundDuration = 0.7f;
    public float closeSoundDuration = 0.6f;

    private AudioSource audioSource;
    private Coroutine soundCoroutine;

    private Quaternion leftClosedRotation;
    private Quaternion rightClosedRotation;
    private Quaternion leftOpenRotation;
    private Quaternion rightOpenRotation;
    private bool isOpen;

    public bool IsOpen => isOpen;

    public bool IsFullyOpen =>
        isOpen &&
        leftDoor != null &&
        rightDoor != null &&
        Quaternion.Angle(leftDoor.localRotation, leftOpenRotation) <= 1f &&
        Quaternion.Angle(rightDoor.localRotation, rightOpenRotation) <= 1f;

    private void Start()
    {
        if (leftDoor == null || rightDoor == null)
            return;

        leftClosedRotation = leftDoor.localRotation;
        rightClosedRotation = rightDoor.localRotation;
        leftOpenRotation = leftClosedRotation * Quaternion.Euler(0f, openAngle, 0f);
        rightOpenRotation = rightClosedRotation * Quaternion.Euler(0f, -openAngle, 0f);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 12f;
        audioSource.volume = soundVolume;
    }

    private void Update()
    {
        if (leftDoor == null || rightDoor == null)
            return;

        Quaternion leftTarget = isOpen ? leftOpenRotation : leftClosedRotation;
        Quaternion rightTarget = isOpen ? rightOpenRotation : rightClosedRotation;

        leftDoor.localRotation = Quaternion.RotateTowards(
            leftDoor.localRotation,
            leftTarget,
            rotationSpeed * Time.deltaTime
        );

        rightDoor.localRotation = Quaternion.RotateTowards(
            rightDoor.localRotation,
            rightTarget,
            rotationSpeed * Time.deltaTime
        );
    }

    public void ToggleChest()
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
        audioSource.Play();
        soundCoroutine = StartCoroutine(StopSoundAfter(duration));
    }

    private IEnumerator StopSoundAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (audioSource != null)
            audioSource.Stop();
        soundCoroutine = null;
    }
}
