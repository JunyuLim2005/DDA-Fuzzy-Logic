using UnityEngine;

public class CameraEdgeScroll : MonoBehaviour
{
    [Header("Scroll Settings")]
    public float scrollSpeed = 20f;
    public float edgeThreshold = 20f;  // pixels from screen edge

    [Header("Bounds (optional)")]
    public bool useBounds = true;
    public float minX = -50f;
    public float maxX = 50f;
    public float minZ = -50f;
    public float maxZ = 50f;

    void Update()
    {
        Vector3 move = Vector3.zero;

        float mouseX = Input.mousePosition.x;
        float mouseY = Input.mousePosition.y;

        // Left
        if (mouseX >= 0 && mouseX < edgeThreshold)
            move.x = -1f;

        // Right
        if (mouseX <= Screen.width && mouseX > Screen.width - edgeThreshold)
            move.x = 1f;

        // Down
        if (mouseY >= 0 && mouseY < edgeThreshold)
            move.z = -1f;

        // Up
        if (mouseY <= Screen.height && mouseY > Screen.height - edgeThreshold)
            move.z = 1f;

        // Normalize diagonal so it doesn't move faster
        if (move.magnitude > 1f)
            move.Normalize();

        Vector3 newPos = transform.position + move * scrollSpeed * Time.deltaTime;

        if (useBounds)
        {
            newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
            newPos.z = Mathf.Clamp(newPos.z, minZ, maxZ);
        }

        transform.position = newPos;
    }
}