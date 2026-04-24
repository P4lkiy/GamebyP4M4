using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float rotationSpeed = 10f;

    [Header("Jump")]
    public float gravity = -9.81f;
    public float jumpForce = 2f;
    public float fallMultiplier = 2.5f;

    [Header("Roll")]
    public float rollDistance = 3f; // 🔥 скільки метрів пролітає
    public float rollDuration = 0.5f;

    private CharacterController controller;
    private Animator anim;

    private float verticalVelocity;
    private bool isRolling = false;

    private Vector3 rollDirection;
    private Vector3 rollVelocity;

    private bool rollQueued = false;
    private float rollTimer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (isRolling)
        {
            HandleRoll();
            ApplyGravity();
            return;
        }

        HandleMovement();
        HandleActions();
    }

    void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        bool isRunning = Input.GetKey(KeyCode.LeftShift);
        float speed = isRunning ? runSpeed : walkSpeed;

        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;

        camForward.y = 0;
        camRight.y = 0;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 move = (camForward * v + camRight * h).normalized;

        controller.Move(move * speed * Time.deltaTime);

        if (move.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        ApplyGravity();

        float speedValue = move.magnitude > 0.1f ? (isRunning ? 1f : 0.5f) : 0f;
        anim.SetFloat("Speed", speedValue, 0.1f, Time.deltaTime);
    }

    void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0)
            verticalVelocity = -2f;

        if (!controller.isGrounded)
        {
            if (verticalVelocity < 0)
                verticalVelocity += gravity * fallMultiplier * Time.deltaTime;
            else
                verticalVelocity += gravity * Time.deltaTime;
        }

        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    void HandleActions()
    {
        if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded && !isRolling)
        {
            verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
            anim.Play("Jump", 0, 0f);
        }

        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            if (isRolling)
                rollQueued = true;
            else if (controller.isGrounded)
                StartRoll();
        }
    }

    void StartRoll()
    {
        isRolling = true;
        rollTimer = rollDuration;
        verticalVelocity = 0f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;

        camForward.y = 0;
        camRight.y = 0;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 inputDir = (camForward * v + camRight * h).normalized;

        rollDirection = inputDir.magnitude < 0.1f ? transform.forward : inputDir;

        transform.rotation = Quaternion.LookRotation(rollDirection);

        // 🔥 ГОЛОВНЕ — стабільна швидкість
        float speed = rollDistance / rollDuration;
        rollVelocity = rollDirection * speed;

        anim.Play("Roll", 0, 0f);
    }

    void HandleRoll()
    {
        rollTimer -= Time.deltaTime;

        controller.Move(rollVelocity * Time.deltaTime);

        if (rollTimer <= 0f)
        {
            isRolling = false;

            if (rollQueued && controller.isGrounded)
            {
                rollQueued = false;
                StartRoll();
            }
        }
    }
}