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

    [Header("Roll")]
    public float rollSpeed = 6f;
    public float rollDuration = 0.5f;

    private CharacterController controller;
    private Animator anim;

    private float verticalVelocity;
    private bool isRolling = false;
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
            return;
        }

        HandleMovement();
        HandleActions();
    }

    // =========================
    // 🚶 MOVEMENT
    // =========================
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

        // 🔥 ПОВОРОТ
        if (move.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // 🦘 ГРАВІТАЦІЯ
        if (controller.isGrounded && verticalVelocity < 0)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        // 🎭 АНІМАЦІЯ
        float speedValue = move.magnitude > 0.1f ? (isRunning ? 1f : 0.5f) : 0f;
        anim.SetFloat("Speed", speedValue, 0.1f, Time.deltaTime);
    }

    // =========================
    // 🎮 ACTIONS
    // =========================
    void HandleActions()
    {
        // 🦘 Jump
        if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
            anim.SetTrigger("Jump");
        }

        // 🌀 Roll
        if (Input.GetKeyDown(KeyCode.LeftControl) && controller.isGrounded)
        {
            StartRoll();
        }
    }

    // =========================
    // 🌀 ROLL
    // =========================
    void StartRoll()
    {
        isRolling = true;
        rollTimer = rollDuration;

        anim.SetTrigger("Roll");
    }

    void HandleRoll()
    {
        rollTimer -= Time.deltaTime;

        // рух вперед під час перекату
        Vector3 rollMove = transform.forward * rollSpeed;
        controller.Move(rollMove * Time.deltaTime);

        if (rollTimer <= 0f)
        {
            isRolling = false;
        }
    }
}