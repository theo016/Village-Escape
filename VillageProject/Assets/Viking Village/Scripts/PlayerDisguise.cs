using UnityEngine;

public class PlayerDisguise : MonoBehaviour
{
    [Header("Optional Outfit Visuals")]
    public GameObject[] originalOutfitParts;
    public GameObject[] soldierOutfitParts;

    public bool IsDisguised { get; private set; }

    private void Awake()
    {
        ApplyOutfitVisuals();
    }

    public void WearSoldierDisguise()
    {
        if (IsDisguised)
            return;

        IsDisguised = true;
        ApplyOutfitVisuals();
        GuardChase.StopAllForDisguise();
    }

    public void RemoveDisguise()
    {
        if (!IsDisguised)
            return;

        IsDisguised = false;
        ApplyOutfitVisuals();
    }

    private void ApplyOutfitVisuals()
    {
        SetPartsActive(originalOutfitParts, !IsDisguised);
        SetPartsActive(soldierOutfitParts, IsDisguised);
    }

    private static void SetPartsActive(GameObject[] parts, bool active)
    {
        if (parts == null)
            return;

        foreach (GameObject part in parts)
        {
            if (part != null)
                part.SetActive(active);
        }
    }
}
