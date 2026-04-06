using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float mouseSpeed = 200f;
    public float distance = 3f;
    public float height = 1.6f;

    private Transform target;
    private float xRotation = 0f;
    private float yRotation = 0f;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            target = player.transform;
        }

        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float mouseX = Input.GetAxis("Mouse X") * mouseSpeed * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSpeed * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -40f, 60f);

        yRotation += mouseX;

        Quaternion rotation = Quaternion.Euler(xRotation, yRotation, 0);

        Vector3 offset = new Vector3(0, height, -distance);

        transform.position = target.position + rotation * offset;
        transform.LookAt(target.position + Vector3.up * height);
    }
}