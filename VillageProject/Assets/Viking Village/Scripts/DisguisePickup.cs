using UnityEngine;

public class DisguisePickup : MonoBehaviour
{
    [SerializeField] private ChestController requiredChest;
    [SerializeField] private AudioClip disguiseSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    private bool pickedUp;

    public ChestController RequiredChest => requiredChest;
    public bool CanPickUp => !pickedUp && requiredChest != null && requiredChest.IsFullyOpen;

    private void Awake()
    {
        if (requiredChest == null)
            requiredChest = GetComponentInParent<ChestController>();
    }

    public void PickUp(PlayerDisguise playerDisguise)
    {
        if (playerDisguise == null || playerDisguise.IsDisguised || !CanPickUp)
            return;

        pickedUp = true;
        playerDisguise.WearSoldierDisguise();

        if (disguiseSound != null)
            AudioSource.PlayClipAtPoint(disguiseSound, playerDisguise.transform.position, soundVolume);

        gameObject.SetActive(false);
    }
}
