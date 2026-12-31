using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class HouseSoundZone : MonoBehaviour
{
    [Header("House Sound Settings")]
    [Tooltip("Assign every exterior door that separates this interior from the outside.")]
    public DoorController[] exteriorDoors;

    private BoxCollider zoneCollider;
    private static readonly List<HouseSoundZone> activeZones = new List<HouseSoundZone>();

    void Awake()
    {
        zoneCollider = GetComponent<BoxCollider>();
        zoneCollider.isTrigger = true;
    }

    void OnEnable()
    {
        if (!activeZones.Contains(this))
            activeZones.Add(this);
    }

    void OnDisable()
    {
        activeZones.Remove(this);
    }

    void OnValidate()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
            box.isTrigger = true;
    }

    public bool Contains(Vector3 worldPosition)
    {
        if (zoneCollider == null)
            zoneCollider = GetComponent<BoxCollider>();

        return zoneCollider != null && zoneCollider.bounds.Contains(worldPosition);
    }

    public bool HasAllExteriorDoorsClosed
    {
        get
        {
            if (exteriorDoors == null || exteriorDoors.Length == 0)
                return false;

            bool foundDoor = false;

            foreach (DoorController door in exteriorDoors)
            {
                if (door == null)
                    continue;

                foundDoor = true;
                if (door.IsOpen)
                    return false;
            }

            return foundDoor;
        }
    }

    public static bool IsSeparatedByClosedDoor(Vector3 playerPosition, Vector3 guardPosition)
    {
        for (int i = activeZones.Count - 1; i >= 0; i--)
        {
            HouseSoundZone zone = activeZones[i];
            if (zone == null)
            {
                activeZones.RemoveAt(i);
                continue;
            }

            bool playerInside = zone.Contains(playerPosition);
            bool guardInside = zone.Contains(guardPosition);

            if (playerInside != guardInside && zone.HasAllExteriorDoorsClosed)
                return true;
        }

        return false;
    }
}
