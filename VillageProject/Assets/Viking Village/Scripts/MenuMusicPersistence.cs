using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MenuMusicPersistence : MonoBehaviour
{
    private static MenuMusicPersistence instance;
    private AudioSource musicSource;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        musicSource = GetComponent<AudioSource>();
        musicSource.playOnAwake = true;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        DontDestroyOnLoad(gameObject);
    }

    public static void StopMusic()
    {
        if (instance == null)
            return;

        if (instance.musicSource != null)
            instance.musicSource.Stop();

        Destroy(instance.gameObject);
        instance = null;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
