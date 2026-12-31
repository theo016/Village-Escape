using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float currentStamina = 100f;
    public float sprintStaminaDrain = 25f;
    public float staminaRegeneration = 20f;
    public float staminaRegenerationDelay = 1f;

    [Header("Damage Audio")]
    public AudioClip damageSound;
    [Range(0f, 1f)] public float damageSoundVolume = 1f;

    [Header("HUD")]
    public Image healthFill;
    public Image staminaFill;

    private float timeSinceSprint;
    private bool exhausted;
    private Animator playerAnimator;
    private AudioSource damageAudioSource;
    private static readonly int HitTrigger = Animator.StringToHash("Hit");

    public bool IsDead => currentHealth <= 0f;
    public bool IsExhausted => exhausted;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        maxStamina = Mathf.Max(1f, maxStamina);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        playerAnimator = GetComponentInChildren<Animator>(true);

        damageAudioSource = gameObject.AddComponent<AudioSource>();
        damageAudioSource.playOnAwake = false;
        damageAudioSource.loop = false;
        damageAudioSource.spatialBlend = 0f;
        damageAudioSource.volume = 1f;

        UpdateHud();
    }

    public bool UpdateSprintAndStamina(bool sprintKeyHeld, bool isMoving, bool isCrouching, float deltaTime)
    {
        if (!sprintKeyHeld)
            exhausted = false;

        bool wantsToSprint = sprintKeyHeld && isMoving && !isCrouching;
        bool isSprinting = wantsToSprint && !exhausted && currentStamina > 0.001f;

        if (isSprinting)
        {
            currentStamina -= sprintStaminaDrain * deltaTime;
            currentStamina = Mathf.Max(0f, currentStamina);
            timeSinceSprint = 0f;

            if (currentStamina <= 0f)
            {
                exhausted = true;
                isSprinting = false;
            }
        }
        else
        {
            timeSinceSprint += deltaTime;

            if (!exhausted && timeSinceSprint >= staminaRegenerationDelay)
            {
                currentStamina += staminaRegeneration * deltaTime;
                currentStamina = Mathf.Min(maxStamina, currentStamina);
            }
        }

        UpdateHud();
        return isSprinting;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        UpdateHud();

        if (damageSound != null && damageAudioSource != null)
        {
            damageAudioSource.volume = 1f;
            damageAudioSource.PlayOneShot(damageSound, damageSoundVolume);
        }

        if (!IsDead && playerAnimator != null)
        {
            playerAnimator.ResetTrigger(HitTrigger);
            playerAnimator.SetTrigger(HitTrigger);
        }
    }

    public void RestoreHealth(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHud();
    }

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f)
            return;

        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (healthFill != null)
            healthFill.fillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;

        if (staminaFill != null)
            staminaFill.fillAmount = maxStamina > 0f ? currentStamina / maxStamina : 0f;
    }
}
