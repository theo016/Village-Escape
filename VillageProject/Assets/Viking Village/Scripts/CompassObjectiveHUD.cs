using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public class CompassObjectiveTarget
{
    public string label;
    public Transform target;
}

public class CompassObjectiveHUD : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public Transform viewTransform;
    public PlayerDisguise playerDisguise;

    [Header("Compass UI")]
    public RectTransform compassViewport;
    public RectTransform pinContainer;
    public RectTransform pinTemplate;
    public TMP_Text northLabel;
    public TMP_Text eastLabel;
    public TMP_Text southLabel;
    public TMP_Text westLabel;
    [Range(30f, 180f)] public float halfViewAngle = 180f;

    [Header("Visible Pins")]
    [Range(1, 4)] public int maxVisiblePins = 4;
    [Range(10f, 180f)] public float pinVisibleAngle = 110f;
    [Min(0f)] public float distanceScoreWeight = 0.002f;
    [Min(0f)] public float minimumPinSpacing = 10f;
    [Min(0f)] public float pinEdgePadding = 8f;

    [Header("Pin Size By Direction")]
    [Range(0.5f, 2f)] public float frontPinScale = 1.3f;
    [Range(0.5f, 2f)] public float sidePinScale = 0.9f;
    [Range(0.5f, 2f)] public float backPinScale = 0.65f;
    [Range(1f, 89f)] public float frontAngle = 35f;
    [Range(90f, 179f)] public float sideAngle = 110f;

    [Header("Movement Smoothing")]
    [Min(0.01f)] public float pinPositionSmoothTime = 0.12f;
    [Min(0.01f)] public float pinScaleSmoothTime = 0.16f;
    [Min(0.01f)] public float cardinalSmoothTime = 0.08f;

    [Header("Objective UI")]
    public TMP_Text objectiveText;
    public string searchObjectiveText = "Find the soldier's disguise.";
    public string escapeObjectiveText = "No one can recognize you now. Escape!";

    [Header("Targets")]
    public CompassObjectiveTarget[] houseTargets;
    public CompassObjectiveTarget[] escapeTargets;

    private sealed class RuntimePin
    {
        public CompassObjectiveTarget target;
        public RectTransform rect;
        public TMP_Text label;
        public float currentX;
        public float xVelocity;
        public float currentScale = 1f;
        public float scaleVelocity;
        public bool initialized;
        public bool active;
    }

    private sealed class Candidate
    {
        public RuntimePin pin;
        public float desiredX;
        public float angle;
        public float distance;
        public float score;
        public float scale;
    }

    private readonly List<RuntimePin> runtimePins = new List<RuntimePin>();
    private readonly List<Candidate> candidates = new List<Candidate>();
    private readonly List<Candidate> visiblePins = new List<Candidate>();
    private bool lastDisguiseState;
    private float northVelocity;
    private float eastVelocity;
    private float southVelocity;
    private float westVelocity;
    private bool northInitialized;
    private bool eastInitialized;
    private bool southInitialized;
    private bool westInitialized;

    private void Start()
    {
        if (playerDisguise == null && player != null)
            playerDisguise = player.GetComponent<PlayerDisguise>();

        if (player == null && playerDisguise != null)
            player = playerDisguise.transform;

        if (pinContainer != null)
        {
            pinContainer.anchorMin = Vector2.zero;
            pinContainer.anchorMax = Vector2.one;
            pinContainer.offsetMin = Vector2.zero;
            pinContainer.offsetMax = Vector2.zero;
            pinContainer.localScale = Vector3.one;
            pinContainer.localRotation = Quaternion.identity;
        }

        CenterLabel(northLabel);
        CenterLabel(eastLabel);
        CenterLabel(southLabel);
        CenterLabel(westLabel);

        if (pinTemplate != null)
            pinTemplate.gameObject.SetActive(false);

        lastDisguiseState = playerDisguise != null && playerDisguise.IsDisguised;
        ApplyObjectiveState();
    }

    private void Update()
    {
        if (playerDisguise != null)
        {
            bool disguised = playerDisguise.IsDisguised;
            if (disguised != lastDisguiseState)
            {
                lastDisguiseState = disguised;
                ApplyObjectiveState();
            }
        }

        if (player == null || viewTransform == null || compassViewport == null || pinContainer == null)
            return;

        UpdateCompassLabels();
        UpdatePins();
    }

    private void CenterLabel(TMP_Text label)
    {
        if (label == null)
            return;

        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private void ApplyObjectiveState()
    {
        bool disguised = playerDisguise != null && playerDisguise.IsDisguised;

        if (objectiveText != null)
            objectiveText.text = disguised ? escapeObjectiveText : searchObjectiveText;

        RebuildPins(disguised ? escapeTargets : houseTargets);
    }

    private void RebuildPins(CompassObjectiveTarget[] targets)
    {
        for (int i = 0; i < runtimePins.Count; i++)
        {
            if (runtimePins[i].rect != null)
                Destroy(runtimePins[i].rect.gameObject);
        }

        runtimePins.Clear();

        if (targets == null || pinTemplate == null || pinContainer == null)
            return;

        foreach (CompassObjectiveTarget target in targets)
        {
            if (target == null || target.target == null)
                continue;

            RectTransform pinRect = Instantiate(pinTemplate, pinContainer, false);
            pinRect.gameObject.SetActive(false);
            pinRect.anchorMin = new Vector2(0.5f, 0.5f);
            pinRect.anchorMax = new Vector2(0.5f, 0.5f);
            pinRect.pivot = new Vector2(0.5f, 0.5f);
            pinRect.localRotation = Quaternion.identity;

            TMP_Text pinLabel = pinRect.GetComponentInChildren<TMP_Text>(true);

            runtimePins.Add(new RuntimePin
            {
                target = target,
                rect = pinRect,
                label = pinLabel
            });
        }
    }

    private Vector3 GetFlatForward()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(viewTransform.forward, Vector3.up);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.ProjectOnPlane(player.forward, Vector3.up);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.forward;
        return flatForward.normalized;
    }

    private float GetRelativeAngle(Vector3 worldDirection)
    {
        Vector3 flatDirection = Vector3.ProjectOnPlane(worldDirection, Vector3.up);
        if (flatDirection.sqrMagnitude < 0.0001f)
            return 0f;
        return Vector3.SignedAngle(GetFlatForward(), flatDirection.normalized, Vector3.up);
    }

    private void UpdateCompassLabels()
    {
        UpdateCardinal(northLabel, Vector3.forward, ref northVelocity, ref northInitialized);
        UpdateCardinal(eastLabel, Vector3.right, ref eastVelocity, ref eastInitialized);
        UpdateCardinal(southLabel, Vector3.back, ref southVelocity, ref southInitialized);
        UpdateCardinal(westLabel, Vector3.left, ref westVelocity, ref westInitialized);
    }

    private void UpdateCardinal(TMP_Text label, Vector3 worldDirection, ref float velocity, ref bool initialized)
    {
        if (label == null)
            return;

        float angleLimit = Mathf.Max(1f, halfViewAngle);
        float relativeAngle = GetRelativeAngle(worldDirection);
        bool visible = Mathf.Abs(relativeAngle) <= angleLimit;

        if (label.gameObject.activeSelf != visible)
            label.gameObject.SetActive(visible);

        if (!visible)
            return;

        float targetX = relativeAngle / angleLimit * (compassViewport.rect.width * 0.5f);
        RectTransform rect = label.rectTransform;

        if (!initialized)
        {
            rect.anchoredPosition = new Vector2(targetX, rect.anchoredPosition.y);
            initialized = true;
            return;
        }

        float nextX = Mathf.SmoothDamp(rect.anchoredPosition.x, targetX, ref velocity, cardinalSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        rect.anchoredPosition = new Vector2(nextX, rect.anchoredPosition.y);
    }

    private void UpdatePins()
    {
        candidates.Clear();
        visiblePins.Clear();

        float halfWidth = compassViewport.rect.width * 0.5f;
        float angleLimit = Mathf.Min(Mathf.Max(1f, halfViewAngle), Mathf.Max(1f, pinVisibleAngle));
        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < runtimePins.Count; i++)
        {
            RuntimePin pin = runtimePins[i];
            if (pin.rect == null || pin.target == null || pin.target.target == null)
                continue;

            Vector3 direction = pin.target.target.position - viewTransform.position;
            float distance = Vector3.Distance(player.position, pin.target.target.position);
            float relativeAngle = GetRelativeAngle(direction);
            float absoluteAngle = Mathf.Abs(relativeAngle);

            if (pin.label != null)
            {
                string targetName = string.IsNullOrWhiteSpace(pin.target.label) ? "Target" : pin.target.label.Trim();
                pin.label.text = "◆ " + targetName + " " + Mathf.RoundToInt(distance) + "m";
            }

            if (absoluteAngle > angleLimit)
                continue;

            candidates.Add(new Candidate
            {
                pin = pin,
                desiredX = Mathf.Clamp(relativeAngle / Mathf.Max(1f, halfViewAngle), -1f, 1f) * halfWidth,
                angle = absoluteAngle,
                distance = distance,
                score = absoluteAngle + distance * distanceScoreWeight,
                scale = GetPinScale(absoluteAngle)
            });
        }

        candidates.Sort((a, b) =>
        {
            int scoreCompare = a.score.CompareTo(b.score);
            if (scoreCompare != 0)
                return scoreCompare;
            return a.distance.CompareTo(b.distance);
        });

        int visibleCount = Mathf.Min(Mathf.Clamp(maxVisiblePins, 1, 4), candidates.Count);
        for (int i = 0; i < visibleCount; i++)
            visiblePins.Add(candidates[i]);

        visiblePins.Sort((a, b) => a.desiredX.CompareTo(b.desiredX));
        PositionVisiblePins(halfWidth, dt);

        for (int i = 0; i < runtimePins.Count; i++)
        {
            RuntimePin pin = runtimePins[i];
            if (pin.rect == null)
                continue;

            bool shouldBeActive = visiblePins.Exists(item => item.pin == pin);
            if (pin.active != shouldBeActive)
            {
                pin.rect.gameObject.SetActive(shouldBeActive);
                pin.active = shouldBeActive;
                if (!shouldBeActive)
                    pin.initialized = false;
            }
        }
    }

    private void PositionVisiblePins(float halfWidth, float dt)
    {
        int count = visiblePins.Count;
        if (count == 0)
            return;

        float[] positions = new float[count];
        float[] halfWidths = new float[count];

        for (int i = 0; i < count; i++)
        {
            Candidate candidate = visiblePins[i];
            float width = candidate.pin.rect.rect.width;
            if (width <= 1f)
                width = 88f;
            halfWidths[i] = width * candidate.scale * 0.5f;
            positions[i] = candidate.desiredX;
        }

        float closestAngle = float.MaxValue;
        for (int i = 0; i < count; i++)
            closestAngle = Mathf.Min(closestAngle, visiblePins[i].angle);

        int firstAligned = -1;
        int lastAligned = -1;
        for (int i = 0; i < count; i++)
        {
            if (visiblePins[i].angle <= closestAngle + 0.5f)
            {
                if (firstAligned < 0)
                    firstAligned = i;
                lastAligned = i;
            }
        }

        int anchorIndex = firstAligned >= 0 ? (firstAligned + lastAligned + 1) / 2 : 0;
        positions[anchorIndex] = visiblePins[anchorIndex].desiredX;

        for (int i = anchorIndex - 1; i >= 0; i--)
        {
            float maximumX = positions[i + 1] - halfWidths[i + 1] - halfWidths[i] - minimumPinSpacing;
            positions[i] = Mathf.Min(positions[i], maximumX);
        }

        for (int i = anchorIndex + 1; i < count; i++)
        {
            float minimumX = positions[i - 1] + halfWidths[i - 1] + halfWidths[i] + minimumPinSpacing;
            positions[i] = Mathf.Max(positions[i], minimumX);
        }

        float leftLimit = -halfWidth + pinEdgePadding;
        float rightLimit = halfWidth - pinEdgePadding;
        float groupLeft = positions[0] - halfWidths[0];
        float groupRight = positions[count - 1] + halfWidths[count - 1];

        if (groupLeft < leftLimit)
        {
            float shift = leftLimit - groupLeft;
            for (int i = 0; i < count; i++)
                positions[i] += shift;
        }

        groupRight = positions[count - 1] + halfWidths[count - 1];
        if (groupRight > rightLimit)
        {
            float shift = groupRight - rightLimit;
            for (int i = 0; i < count; i++)
                positions[i] -= shift;
        }

        for (int i = 0; i < count; i++)
        {
            Candidate candidate = visiblePins[i];
            RuntimePin pin = candidate.pin;

            if (!pin.initialized)
            {
                pin.currentX = positions[i];
                pin.currentScale = candidate.scale;
                pin.xVelocity = 0f;
                pin.scaleVelocity = 0f;
                pin.initialized = true;
            }
            else
            {
                pin.currentX = Mathf.SmoothDamp(pin.currentX, positions[i], ref pin.xVelocity, pinPositionSmoothTime, Mathf.Infinity, dt);
                pin.currentScale = Mathf.SmoothDamp(pin.currentScale, candidate.scale, ref pin.scaleVelocity, pinScaleSmoothTime, Mathf.Infinity, dt);
            }

            pin.rect.anchoredPosition = new Vector2(pin.currentX, pinTemplate.anchoredPosition.y);
            pin.rect.localScale = Vector3.one * pin.currentScale;
        }
    }

    private float GetPinScale(float absoluteRelativeAngle)
    {
        if (absoluteRelativeAngle <= frontAngle)
            return frontPinScale;

        if (absoluteRelativeAngle <= sideAngle)
        {
            float t = Mathf.InverseLerp(frontAngle, sideAngle, absoluteRelativeAngle);
            return Mathf.Lerp(frontPinScale, sidePinScale, t);
        }

        float backT = Mathf.InverseLerp(sideAngle, 180f, absoluteRelativeAngle);
        return Mathf.Lerp(sidePinScale, backPinScale, backT);
    }
}
