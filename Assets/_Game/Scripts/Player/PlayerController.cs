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
    public float rollDistance = 3f;
    public float rollDuration = 0.5f;

    [Header("Combat")]
    public KeyCode sheathKey = KeyCode.Q;
    public string equippedBoolParameter = "HasSwordAndShield";
    public string drawStateName = "Draw Sword";
    public string sheathStateName = "Sheath Sword";
    public string combatIdleStateName = "Sword And Shield Idle";
    public string combatWalkStateName = "Sword Shield Walk";
    public string combatRunStateName = "Sword Shield Run";
    public string combatStrafeLeftStateName = "Sword Shield Strafe Left";
    public string combatStrafeRightStateName = "Sword Shield Strafe Right";
    public string lightAttackStateName = "Sword Shield Attack 1";
    public string heavyAttackStateName = "Sword Shield Attack 2";
    public string jumpAttackStateName = "Sword Shield Attack 3";
    public string slashAttackStateName = "Sword Shield Attack 4";

    private CharacterController controller;
    private Animator anim;

    private float verticalVelocity;
    private bool isRolling;
    private bool rollQueued;
    private float rollTimer;
    private Vector3 rollDirection;
    private Vector3 rollVelocity;

    private float horizontalInput;
    private float verticalInputAxis;
    private bool isRunningInput;
    private bool isSheathing;

    private int equippedBoolHash;
    private int speedHash;
    private int horizontalHash;
    private int verticalHash;

    private StateRef drawState;
    private StateRef sheathState;
    private StateRef combatIdleState;
    private StateRef combatWalkState;
    private StateRef combatRunState;
    private StateRef combatStrafeLeftState;
    private StateRef combatStrafeRightState;
    private StateRef lightAttackState;
    private StateRef heavyAttackState;
    private StateRef jumpAttackState;
    private StateRef slashAttackState;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();

        equippedBoolHash = Animator.StringToHash(equippedBoolParameter);
        speedHash = Animator.StringToHash("Speed");
        horizontalHash = Animator.StringToHash("Horizontal");
        verticalHash = Animator.StringToHash("Vertical");

        drawState = new StateRef(drawStateName);
        sheathState = new StateRef(sheathStateName);
        combatIdleState = new StateRef(combatIdleStateName);
        combatWalkState = new StateRef(combatWalkStateName);
        combatRunState = new StateRef(combatRunStateName);
        combatStrafeLeftState = new StateRef(combatStrafeLeftStateName);
        combatStrafeRightState = new StateRef(combatStrafeRightStateName);
        lightAttackState = new StateRef(lightAttackStateName);
        heavyAttackState = new StateRef(heavyAttackStateName);
        jumpAttackState = new StateRef(jumpAttackStateName);
        slashAttackState = new StateRef(slashAttackStateName);
    }

    private void Update()
    {
        if (isRolling)
        {
            HandleRoll();
            ApplyGravity();
            return;
        }

        HandleMovement();
        HandleActions();
        UpdateCombatAnimation();
    }

    private void HandleMovement()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInputAxis = Input.GetAxisRaw("Vertical");
        isRunningInput = Input.GetKey(KeyCode.LeftShift);

        float speed = isRunningInput ? runSpeed : walkSpeed;
        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 move = (camForward * verticalInputAxis + camRight * horizontalInput).normalized;

        controller.Move(move * speed * Time.deltaTime);

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        ApplyGravity();

        float speedValue = move.sqrMagnitude > 0.01f ? (isRunningInput ? 1f : 0.5f) : 0f;
        anim.SetFloat(speedHash, speedValue, 0.1f, Time.deltaTime);
        anim.SetFloat(horizontalHash, horizontalInput, 0.1f, Time.deltaTime);
        anim.SetFloat(verticalHash, verticalInputAxis, 0.1f, Time.deltaTime);
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (!controller.isGrounded)
        {
            verticalVelocity += (verticalVelocity < 0f ? gravity * fallMultiplier : gravity) * Time.deltaTime;
        }

        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    private void HandleActions()
    {
        if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded && !isRolling)
        {
            verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
            anim.Play("Jump", 0, 0f);
        }

        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            if (isRolling)
            {
                rollQueued = true;
            }
            else if (controller.isGrounded)
            {
                StartRoll();
            }
        }

        HandleCombatInput();
    }

    private void StartRoll()
    {
        isRolling = true;
        rollTimer = rollDuration;
        verticalVelocity = 0f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 inputDir = (camForward * v + camRight * h).normalized;
        rollDirection = inputDir.sqrMagnitude < 0.01f ? transform.forward : inputDir;
        transform.rotation = Quaternion.LookRotation(rollDirection);

        float speed = rollDistance / rollDuration;
        rollVelocity = rollDirection * speed;

        anim.Play("Roll", 0, 0f);
    }

    private void HandleRoll()
    {
        rollTimer -= Time.deltaTime;
        controller.Move(rollVelocity * Time.deltaTime);

        if (rollTimer > 0f)
        {
            return;
        }

        isRolling = false;

        if (rollQueued && controller.isGrounded)
        {
            rollQueued = false;
            StartRoll();
        }
    }

    private void HandleCombatInput()
    {
        if (!anim.GetBool(equippedBoolHash))
        {
            isSheathing = false;
            return;
        }

        if (Input.GetKeyDown(sheathKey) && CanPlayAction())
        {
            isSheathing = true;
            CrossFadeState(sheathState, 0.08f);
            return;
        }

        bool leftDown = Input.GetMouseButtonDown(0);
        bool rightDown = Input.GetMouseButtonDown(1);
        bool attackPressed = leftDown || rightDown;

        if (!attackPressed || isSheathing)
        {
            return;
        }

        bool slashPressed = (leftDown && Input.GetMouseButton(1)) || (rightDown && Input.GetMouseButton(0));

        if (!controller.isGrounded)
        {
            if (CanPlayAction())
            {
                CrossFadeState(jumpAttackState, 0.06f);
            }

            return;
        }

        if (!CanPlayAction())
        {
            return;
        }

        if (slashPressed)
        {
            CrossFadeState(slashAttackState, 0.06f);
            return;
        }

        if (leftDown)
        {
            CrossFadeState(lightAttackState, 0.06f);
            return;
        }

        if (rightDown)
        {
            CrossFadeState(heavyAttackState, 0.06f);
        }
    }

    private void UpdateCombatAnimation()
    {
        if (!anim.GetBool(equippedBoolHash))
        {
            return;
        }

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        if (IsCurrentState(stateInfo, drawState))
        {
            if (stateInfo.normalizedTime >= 0.95f)
            {
                CrossFadeToCombatLocomotion();
            }

            return;
        }

        if (IsCurrentState(stateInfo, sheathState) || isSheathing)
        {
            if (IsCurrentState(stateInfo, sheathState) && stateInfo.normalizedTime >= 0.95f)
            {
                anim.SetBool(equippedBoolHash, false);
                anim.SetFloat(horizontalHash, 0f);
                anim.SetFloat(verticalHash, 0f);
                isSheathing = false;
            }

            return;
        }

        if (IsCombatActionState(stateInfo))
        {
            if (stateInfo.normalizedTime >= 0.92f)
            {
                CrossFadeToCombatLocomotion();
            }

            return;
        }

        CrossFadeToCombatLocomotion();
    }

    private bool CanPlayAction()
    {
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        return !IsCurrentState(stateInfo, drawState)
            && !IsCurrentState(stateInfo, sheathState)
            && !IsCombatActionState(stateInfo);
    }

    private void CrossFadeToCombatLocomotion()
    {
        StateRef targetState = GetCombatLocomotionState();
        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);

        if (IsCurrentState(currentState, targetState))
        {
            return;
        }

        CrossFadeState(targetState, 0.08f);
    }

    private StateRef GetCombatLocomotionState()
    {
        Vector2 movementInput = new Vector2(horizontalInput, verticalInputAxis);

        if (movementInput.sqrMagnitude < 0.01f)
        {
            return combatIdleState;
        }

        if (Mathf.Abs(horizontalInput) > Mathf.Abs(verticalInputAxis))
        {
            return horizontalInput > 0f ? combatStrafeRightState : combatStrafeLeftState;
        }

        if (verticalInputAxis > 0.1f)
        {
            return isRunningInput ? combatRunState : combatWalkState;
        }

        return combatWalkState;
    }

    private void CrossFadeState(StateRef state, float duration)
    {
        anim.CrossFadeInFixedTime(state.PathHash, duration);
    }

    private bool IsCombatActionState(AnimatorStateInfo stateInfo)
    {
        return IsCurrentState(stateInfo, lightAttackState)
            || IsCurrentState(stateInfo, heavyAttackState)
            || IsCurrentState(stateInfo, jumpAttackState)
            || IsCurrentState(stateInfo, slashAttackState);
    }

    private static bool IsCurrentState(AnimatorStateInfo stateInfo, StateRef state)
    {
        return stateInfo.shortNameHash == state.ShortHash || stateInfo.fullPathHash == state.PathHash;
    }

    private readonly struct StateRef
    {
        public StateRef(string name)
        {
            ShortHash = Animator.StringToHash(name);
            PathHash = Animator.StringToHash($"Base Layer.{name}");
        }

        public int ShortHash { get; }
        public int PathHash { get; }
    }
}
