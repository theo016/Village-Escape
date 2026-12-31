using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GuardSuspicionUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject panel;
    public Image suspicionFill;

    [Header("Appearance")]
    public Color suspiciousColor = new Color(1f, 0.72f, 0.15f);
    public Color spottedColor = new Color(0.85f, 0.12f, 0.12f);

    private readonly Dictionary<GuardSuspicion, float> values =
        new Dictionary<GuardSuspicion, float>();
    private readonly HashSet<GuardSuspicion> fullySpottedGuards =
        new HashSet<GuardSuspicion>();

    public void Report(GuardSuspicion guard, float amount, bool fullySpotted)
    {
        if (guard == null)
            return;

        values[guard] = Mathf.Clamp(amount, 0f, 100f);

        if (fullySpotted)
            fullySpottedGuards.Add(guard);
        else
            fullySpottedGuards.Remove(guard);

        RefreshDisplay();
    }

    private void LateUpdate()
    {

        List<GuardSuspicion> deadGuards = null;

        foreach (GuardSuspicion guard in values.Keys)
        {
            if (guard == null)
            {
                if (deadGuards == null)
                    deadGuards = new List<GuardSuspicion>();
                deadGuards.Add(guard);
            }
        }

        if (deadGuards != null)
        {
            foreach (GuardSuspicion guard in deadGuards)
            {
                values.Remove(guard);
                fullySpottedGuards.Remove(guard);
            }
        }

        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        float highestSuspicion = 0f;
        bool someoneSpotted = false;

        foreach (KeyValuePair<GuardSuspicion, float> entry in values)
        {
            if (entry.Key == null)
                continue;

            if (entry.Value > highestSuspicion)
                highestSuspicion = entry.Value;

            if (fullySpottedGuards.Contains(entry.Key))
                someoneSpotted = true;
        }

        bool visible = highestSuspicion > 0.01f || someoneSpotted;

        if (panel != null && panel.activeSelf != visible)
            panel.SetActive(visible);

        if (suspicionFill != null)
        {
            suspicionFill.fillAmount = highestSuspicion / 100f;
            suspicionFill.color = someoneSpotted ? spottedColor : suspiciousColor;
        }
    }
}
