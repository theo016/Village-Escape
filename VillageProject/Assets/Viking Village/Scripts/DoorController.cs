using UnityEngine;
using System.Collections;

public class DoorController : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public float openSoundDuration = 0.7f;
    public float closeSoundDuration = 0.7f;
    public float soundVolume = 0.8f;

    private AudioSource audioSource;
    private Coroutine soundCoroutine;

    [Header("Door Settings")]
    public float openAngle = 100f;
    public float rotationSpeed = 180f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpen = false;
    private Renderer doorRenderer;

    public bool IsOpen => isOpen;

    public bool IsFullyOpen =>
        isOpen && Quaternion.Angle(transform.localRotation, openRotation) <= 1f;

    public Vector3 DoorCenter
    {
        get
        {
            CacheDoorRenderer();
            return doorRenderer != null ? doorRenderer.bounds.center : transform.position;
        }
    }

    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation;

        CacheDoorRenderer();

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
        Quaternion targetRotation = isOpen ? openRotation : closedRotation;

        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    public void ToggleDoor(Transform player)
    {
        if (isOpen)
            CloseDoor();
        else
            OpenFor(player);
    }

    public void OpenFor(Transform passer)
    {
        if (isOpen || passer == null)
            return;

        CacheDoorRenderer();
        if (doorRenderer == null)
        {
            return;
        }

        Vector3 hingeAxis = transform.up;
        Vector3 doorDirection = doorRenderer.bounds.center - transform.position;
        doorDirection = Vector3.ProjectOnPlane(doorDirection, hingeAxis).normalized;

        Vector3 doorNormal = Vector3.Cross(hingeAxis, doorDirection).normalized;
        float passerSide = Vector3.Dot(passer.position - transform.position, doorNormal);
        float direction = passerSide >= 0f ? -1f : 1f;
        float finalAngle = Mathf.Abs(openAngle) * direction;

        openRotation = closedRotation * Quaternion.AngleAxis(finalAngle, Vector3.up);
        isOpen = true;
        PlayTimedSound(openSound, openSoundDuration);
    }

    public void CloseDoor()
    {
        if (!isOpen)
            return;

        isOpen = false;
        PlayTimedSound(closeSound, closeSoundDuration);
    }

    private void CacheDoorRenderer()
    {
        if (doorRenderer == null)
        {
            doorRenderer = GetComponent<Renderer>();
            if (doorRenderer == null)
                doorRenderer = GetComponentInChildren<Renderer>();
        }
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
        yield return new WaitForSeconds(Mathf.Max(0.01f, duration));
        if (audioSource != null)
            audioSource.Stop();
        soundCoroutine = null;
    }
}
