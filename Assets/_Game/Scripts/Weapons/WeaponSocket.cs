using UnityEngine;

public class WeaponSocket : MonoBehaviour
{
    public enum OccupiedSlotBehaviour
    {
        BlockPickup,
        DropCurrentWeapon,
        DestroyCurrentWeapon
    }

    [SerializeField] private Transform attachPoint;
    [SerializeField] private Transform dropPoint;
    [SerializeField] private OccupiedSlotBehaviour occupiedSlotBehaviour = OccupiedSlotBehaviour.DropCurrentWeapon;
    [SerializeField] private float fallbackDropForwardDistance = 1f;
    [SerializeField] private float fallbackDropUpOffset = 0.3f;

    private WeaponPickupInteractable currentWeapon;

    public Transform AttachPoint => attachPoint != null ? attachPoint : transform;
    public WeaponPickupInteractable CurrentWeapon => currentWeapon;

    public bool TryEquip(WeaponPickupInteractable weapon)
    {
        if (weapon == null)
        {
            return false;
        }

        if (currentWeapon == weapon)
        {
            return true;
        }

        if (currentWeapon != null)
        {
            switch (occupiedSlotBehaviour)
            {
                case OccupiedSlotBehaviour.BlockPickup:
                    return false;
                case OccupiedSlotBehaviour.DropCurrentWeapon:
                    DropCurrentWeapon();
                    break;
                case OccupiedSlotBehaviour.DestroyCurrentWeapon:
                    Destroy(currentWeapon.gameObject);
                    currentWeapon = null;
                    break;
            }
        }

        currentWeapon = weapon;
        weapon.EquipTo(this);
        return true;
    }

    public void DropCurrentWeapon()
    {
        if (currentWeapon == null)
        {
            return;
        }

        Vector3 targetPosition;
        Quaternion targetRotation;

        if (dropPoint != null)
        {
            targetPosition = dropPoint.position;
            targetRotation = dropPoint.rotation;
        }
        else
        {
            Transform anchor = AttachPoint;
            targetPosition = anchor.position + anchor.forward * fallbackDropForwardDistance + Vector3.up * fallbackDropUpOffset;
            targetRotation = Quaternion.identity;
        }

        WeaponPickupInteractable weaponToDrop = currentWeapon;
        currentWeapon = null;
        weaponToDrop.Drop(targetPosition, targetRotation);
    }

    public void ClearIfCurrent(WeaponPickupInteractable weapon)
    {
        if (currentWeapon == weapon)
        {
            currentWeapon = null;
        }
    }
}
