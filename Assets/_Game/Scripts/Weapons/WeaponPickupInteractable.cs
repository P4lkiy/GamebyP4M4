using UnityEngine;

[DisallowMultipleComponent]
public class WeaponPickupInteractable : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private string weaponName = "Weapon";

    [Header("Attach Transform")]
    [SerializeField] private Vector3 equippedLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 equippedLocalEulerAngles = Vector3.zero;
    [SerializeField] private bool preserveInitialScale = true;
    [SerializeField] private Vector3 equippedLocalScale = Vector3.one;

    [Header("Physics")]
    [SerializeField] private Rigidbody[] rigidbodies;
    [SerializeField] private Collider[] colliders;
    [SerializeField] private bool disableCollidersWhenEquipped = true;

    [Header("Highlight")]
    [SerializeField] private WeaponHighlightController highlightController;

    [Header("Animator")]
    [SerializeField] private bool triggerSwordAndShieldAnimations;
    [SerializeField] private bool autoDetectSwordByName = true;
    [SerializeField] private string equippedBoolParameter = "HasSwordAndShield";
    [SerializeField] private string drawTriggerParameter = "DrawSword";

    private WeaponSocket currentSocket;
    private bool isEquipped;
    private Vector3 initialLocalScale;
    private Vector3 initialLossyScale;

    public string WeaponName => weaponName;
    public bool IsEquipped => isEquipped;

    private void Awake()
    {
        initialLocalScale = transform.localScale;
        initialLossyScale = transform.lossyScale;

        if (rigidbodies == null || rigidbodies.Length == 0)
        {
            rigidbodies = GetComponentsInChildren<Rigidbody>(true);
        }

        if (colliders == null || colliders.Length == 0)
        {
            colliders = GetComponentsInChildren<Collider>(true);
        }

        if (highlightController == null)
        {
            highlightController = GetComponentInChildren<WeaponHighlightController>(true);
        }
    }

    public void Interact(Transform interactor)
    {
        if (interactor == null)
        {
            return;
        }

        WeaponSocket socket = interactor.GetComponent<WeaponSocket>();

        if (socket == null)
        {
            socket = interactor.GetComponentInParent<WeaponSocket>();
        }

        if (socket == null)
        {
            Debug.LogWarning($"No {nameof(WeaponSocket)} found for {weaponName}.", this);
            return;
        }

        bool equipped = socket.TryEquip(this);

        if (equipped)
        {
            NotifyAnimator(interactor);
        }
    }

    public void SetHighlighted(bool highlighted)
    {
        if (highlightController == null || isEquipped)
        {
            return;
        }

        highlightController.SetHighlighted(highlighted);
    }

    public void EquipTo(WeaponSocket socket)
    {
        currentSocket = socket;
        isEquipped = true;

        if (highlightController != null)
        {
            highlightController.SetHighlighted(false);
        }

        SetPhysicsState(true);

        Transform target = socket.AttachPoint;
        transform.SetParent(target);
        transform.localPosition = equippedLocalPosition;
        transform.localRotation = Quaternion.Euler(equippedLocalEulerAngles);
        transform.localScale = preserveInitialScale
            ? CalculateLocalScaleForTarget(target, initialLossyScale)
            : equippedLocalScale;
    }

    public void Drop(Vector3 worldPosition, Quaternion worldRotation)
    {
        if (currentSocket != null)
        {
            currentSocket.ClearIfCurrent(this);
            currentSocket = null;
        }

        isEquipped = false;
        transform.SetParent(null);
        transform.SetPositionAndRotation(worldPosition, worldRotation);
        SetPhysicsState(false);
    }

    private void SetPhysicsState(bool equippedState)
    {
        for (int i = 0; i < rigidbodies.Length; i++)
        {
            Rigidbody body = rigidbodies[i];

            if (body == null)
            {
                continue;
            }

            if (!equippedState)
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                continue;
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = false;
            body.isKinematic = true;
        }

        if (!disableCollidersWhenEquipped)
        {
            return;
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null)
            {
                continue;
            }

            colliders[i].enabled = !equippedState;
        }
    }

    private void NotifyAnimator(Transform interactor)
    {
        if (!ShouldTriggerSwordAndShieldAnimations() || interactor == null)
        {
            return;
        }

        Animator animator = interactor.GetComponentInParent<Animator>();

        if (animator == null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(equippedBoolParameter))
        {
            animator.SetBool(equippedBoolParameter, true);
        }

        if (!string.IsNullOrWhiteSpace(drawTriggerParameter))
        {
            animator.ResetTrigger(drawTriggerParameter);
            animator.SetTrigger(drawTriggerParameter);
        }
    }

    private bool ShouldTriggerSwordAndShieldAnimations()
    {
        if (triggerSwordAndShieldAnimations)
        {
            return true;
        }

        if (!autoDetectSwordByName)
        {
            return false;
        }

        string identity = $"{weaponName} {gameObject.name}".ToLowerInvariant();
        return identity.Contains("sword");
    }

    private static Vector3 CalculateLocalScaleForTarget(Transform target, Vector3 desiredLossyScale)
    {
        if (target == null)
        {
            return desiredLossyScale;
        }

        Vector3 parentScale = target.lossyScale;

        return new Vector3(
            DivideSafely(desiredLossyScale.x, parentScale.x),
            DivideSafely(desiredLossyScale.y, parentScale.y),
            DivideSafely(desiredLossyScale.z, parentScale.z));
    }

    private static float DivideSafely(float value, float divisor)
    {
        return Mathf.Abs(divisor) > 0.0001f ? value / divisor : value;
    }
}
