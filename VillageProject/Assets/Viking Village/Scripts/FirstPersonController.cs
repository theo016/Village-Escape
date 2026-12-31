using UnityEngine;

public class FirstPersonController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 8.5f;
    public float jumpHeight = 1.5f;
    public float gravity = -20f;

    [Header("Crouch")]
    public KeyCode crouchKey = KeyCode.C;
    public float crouchSpeed = 2.2f;
    public float crouchHeight = 1.2f;
    public float crouchCameraY = 0.15f;
    public float crouchTransitionSpeed = 8f;

    [Header("Noise Levels (0 - 1)")]
    public float walkingNoise = 0.4f;
    public float sprintingNoise = 1f;
    public float crouchingNoise = 0.08f;

    [Header("Jump")]
    public float jumpBufferTime = 0.2f;
    private float jumpBufferCounter;

    [Header("Mouse Look")]
    public Transform playerCamera;
    public float mouseSensitivity = 2f;

    [Header("Animation")]
    public Animator playerAnimator;

    [Header("Player Stats")]
    public PlayerStats playerStats;

    [Header("First Person Camera Follow")]
    public bool followHeadBone = true;
    public Vector3 headCameraOffset = new Vector3(0f, 0.07f, 0.12f);
    private Transform headBone;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;

    
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingCameraPosition;

    private bool isCrouching = false;

    
    public float CurrentNoiseLevel { get; private set; }

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<Animator>(true);

        if (playerAnimator == null)
        {
            return;
        }
        else if (playerAnimator.avatar != null && playerAnimator.avatar.isHuman)
        {
            headBone = playerAnimator.GetBoneTransform(HumanBodyBones.Head);
        }

        standingHeight = controller.height;
        standingCenter = controller.center;

        if (playerCamera != null)
        {
            standingCameraPosition =
                playerCamera.localPosition;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        
        if (Input.GetKeyDown(crouchKey))
        {
            isCrouching = !isCrouching;
        }

        UpdateCrouch();

        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        MovePlayer();
        LookAround();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void UpdateCrouch()
    {
        
        float targetHeight = isCrouching
            ? crouchHeight
            : standingHeight;

        
        Vector3 targetCenter = standingCenter;

        if (isCrouching)
        {
            targetCenter.y -=
                (standingHeight - crouchHeight) / 2f;
        }

        float t = Time.deltaTime * crouchTransitionSpeed;

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            t
        );

        controller.center = Vector3.Lerp(
            controller.center,
            targetCenter,
            t
        );

        if (playerCamera != null && (!followHeadBone || headBone == null))
        {
            Vector3 targetCameraPosition =
                standingCameraPosition;

            if (isCrouching)
            {
                targetCameraPosition.y = crouchCameraY;
            }

            playerCamera.localPosition = Vector3.Lerp(
                playerCamera.localPosition,
                targetCameraPosition,
                t
            );
        }
    }

    void LateUpdate()
    {
        if (!followHeadBone || playerCamera == null || headBone == null)
            return;

        Vector3 offset =
            transform.right * headCameraOffset.x +
            transform.up * headCameraOffset.y +
            transform.forward * headCameraOffset.z;

        playerCamera.position = headBone.position + offset;
    }

    void MovePlayer()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = transform.right * x
                     + transform.forward * z;

        move = Vector3.ClampMagnitude(move, 1f);

        
        bool isMoving = move.sqrMagnitude > 0.01f;

        bool sprintKeyHeld = Input.GetKey(KeyCode.LeftShift) ||
                             Input.GetKey(KeyCode.RightShift);

        bool isSprinting;
        if (playerStats != null)
        {
            isSprinting = playerStats.UpdateSprintAndStamina(
                sprintKeyHeld,
                isMoving,
                isCrouching,
                Time.deltaTime
            );
        }
        else
        {
            isSprinting = !isCrouching && isMoving && sprintKeyHeld;
        }

        if (playerAnimator != null)
        {
            playerAnimator.SetBool("IsMoving", isMoving);
            playerAnimator.SetBool("IsSprinting", isSprinting);
            playerAnimator.SetBool("IsCrouching", isCrouching);
        }

        float currentSpeed;

        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (isSprinting)
        {
            currentSpeed = sprintSpeed;
        }
        else
        {
            currentSpeed = moveSpeed;
        }

        
        if (isMoving)
        {
            if (isCrouching)
            {
                CurrentNoiseLevel = crouchingNoise;
            }
            else if (isSprinting)
            {
                CurrentNoiseLevel = sprintingNoise;
            }
            else
            {
                CurrentNoiseLevel = walkingNoise;
            }
        }
        else
        {
            CurrentNoiseLevel = 0f;
        }

        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        
        if (isCrouching)
        {
            jumpBufferCounter = 0f;
        }
        else if (jumpBufferCounter > 0f && isGrounded)
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );

            jumpBufferCounter = 0f;
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = move * currentSpeed;
        finalMove.y = velocity.y;

        controller.Move(finalMove * Time.deltaTime);
    }

    void LookAround()
    {
        if (playerCamera == null)
            return;

        float mouseX = Input.GetAxis("Mouse X")
                     * mouseSensitivity;

        float mouseY = Input.GetAxis("Mouse Y")
                     * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -85f, 74f);

        playerCamera.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }
}
