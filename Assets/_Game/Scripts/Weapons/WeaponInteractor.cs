using UnityEngine;

public class WeaponInteractor : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float sphereCastRadius = 0.2f;
    [SerializeField] private bool useSphereCast = true;

    [Header("Input")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Equip")]
    [SerializeField] private WeaponSocket weaponSocket;

    private WeaponPickupInteractable currentWeaponTarget;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (weaponSocket == null)
        {
            weaponSocket = GetComponentInChildren<WeaponSocket>();
        }
    }

    private void Update()
    {
        WeaponPickupInteractable nextTarget = FindTargetWeapon();

        if (currentWeaponTarget != nextTarget)
        {
            if (currentWeaponTarget != null)
            {
                currentWeaponTarget.SetHighlighted(false);
            }

            currentWeaponTarget = nextTarget;

            if (currentWeaponTarget != null)
            {
                currentWeaponTarget.SetHighlighted(true);
            }
        }

        if (currentWeaponTarget != null && Input.GetKeyDown(interactKey))
        {
            Transform interactionTarget = weaponSocket != null ? weaponSocket.transform : transform;
            currentWeaponTarget.Interact(interactionTarget);
            currentWeaponTarget.SetHighlighted(false);
            currentWeaponTarget = null;
        }
    }

    private WeaponPickupInteractable FindTargetWeapon()
    {
        if (targetCamera == null)
        {
            return null;
        }

        Ray ray = targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = useSphereCast
            ? Physics.SphereCastAll(ray, sphereCastRadius, interactDistance, interactableLayers, QueryTriggerInteraction.Ignore)
            : Physics.RaycastAll(ray, interactDistance, interactableLayers, QueryTriggerInteraction.Ignore);

        if (hits == null || hits.Length == 0)
        {
            return null;
        }

        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;

            if (hitCollider == null)
            {
                continue;
            }

            if (hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            WeaponPickupInteractable weapon = hitCollider.GetComponentInParent<WeaponPickupInteractable>();

            if (weapon != null && !weapon.IsEquipped)
            {
                return weapon;
            }
        }

        return null;
    }
}
