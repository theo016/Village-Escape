using UnityEngine;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    public Camera playerCamera;
    public float interactionDistance = 3f;

    [Header("Interaction UI")]
    public GameObject interactionPrompt;

    private DrawerController currentDrawer;
    private DoorController currentDoor;
    private ChestController currentChest;
    private DisguisePickup currentDisguisePickup;
    private PlayerDisguise playerDisguise;
    private TMP_Text interactionPromptText;

    private void Start()
    {
        playerDisguise = GetComponent<PlayerDisguise>();

        if (interactionPrompt != null)
        {
            interactionPromptText = interactionPrompt.GetComponentInChildren<TMP_Text>(true);
            interactionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        CheckForInteractable();

        if (Input.GetKeyDown(KeyCode.E))
            Interact();
    }

    private void CheckForInteractable()
    {
        currentDrawer = null;
        currentDoor = null;
        currentChest = null;
        currentDisguisePickup = null;

        if (playerCamera != null)
        {
            Ray ray = new Ray(
                playerCamera.transform.position,
                playerCamera.transform.forward
            );

            RaycastHit[] hits = Physics.RaycastAll(ray, interactionDistance);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null)
                    continue;

                Transform hitTransform = hit.collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                    continue;

                DisguisePickup pickup = hit.collider.GetComponentInParent<DisguisePickup>();
                if (pickup != null && playerDisguise != null && !playerDisguise.IsDisguised)
                {
                    if (pickup.CanPickUp)
                    {
                        currentDisguisePickup = pickup;
                        break;
                    }

                    if (pickup.RequiredChest != null)
                    {
                        currentChest = pickup.RequiredChest;
                        break;
                    }
                }

                currentDrawer = hit.collider.GetComponentInParent<DrawerController>();
                if (currentDrawer != null)
                    break;

                currentDoor = hit.collider.GetComponentInParent<DoorController>();
                if (currentDoor != null)
                    break;

                currentChest = hit.collider.GetComponentInParent<ChestController>();
                if (currentChest != null)
                    break;
            }
        }

        bool canInteract =
            currentDrawer != null ||
            currentDoor != null ||
            currentChest != null ||
            currentDisguisePickup != null;

        if (interactionPromptText != null)
        {
            string prompt = currentDisguisePickup != null ? "E - Disguise" : "E - Interact";
            if (interactionPromptText.text != prompt)
                interactionPromptText.text = prompt;
        }

        if (interactionPrompt != null && interactionPrompt.activeSelf != canInteract)
            interactionPrompt.SetActive(canInteract);
    }

    private void Interact()
    {
        if (currentDisguisePickup != null)
        {
            currentDisguisePickup.PickUp(playerDisguise);
            return;
        }

        if (currentDrawer != null)
        {
            currentDrawer.ToggleDrawer();
            return;
        }

        if (currentDoor != null)
        {
            currentDoor.ToggleDoor(playerCamera.transform);
            return;
        }

        if (currentChest != null)
            currentChest.ToggleChest();
    }
}
