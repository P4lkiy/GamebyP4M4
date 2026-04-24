using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    public float distance = 3f;
    public LayerMask interactLayer;
    public Transform weaponHolder;

    void Update()
    {
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, distance, interactLayer))
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                var interactable = hit.collider.GetComponent<IInteractable>();

                if (interactable != null)
                {
                    interactable.Interact(weaponHolder);
                }
            }
        }
    }
}