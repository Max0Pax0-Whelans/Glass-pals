using UnityEngine;

public class CoopFollowCamera : MonoBehaviour
{
    [Header("Players")]
    public Transform playerA;
    public Transform playerB;

    [Header("Follow Settings")]
    public float followSmoothTime = 0.15f;   // Lower = snappier, higher = floatier
    public Vector3 offset = new Vector3(0f, 12f, -10f); // Camera offset from target

    [Header("Height Tracking")]
    [Tooltip("If true, the camera will move up and down with the players when they walk up slopes.")]
    public bool followHeight = true;

    [Header("Camera Focus (Look Offset)")]
    [Tooltip("Shifts where the camera is looking. X = Left/Right, Y = Up/Down, Z = Forward/Backward.")]
    public Vector3 lookOffset = Vector3.zero;

    [Header("Camera Rotation")]
    [Tooltip("Adjust the pitch (X) to look down/up, and yaw (Y) to rotate around the players.")]
    public Vector3 fixedRotation = new Vector3(50f, 0f, 0f);
    [Tooltip("Check this if you want the camera to physically orbit around the players based on the Y rotation above.")]
    public bool orbitWithRotation = true;

    [Header("Bounds (optional)")]
    public bool useBounds = false;
    public Vector2 minBounds = new Vector2(-50f, -50f);
    public Vector2 maxBounds = new Vector2(50f, 50f);

    [Header("Zoom (optional)")]
    public bool dynamicZoom = true;
    public float minDistance = 8f;    // Zoom-in limit (players close together)
    public float maxDistance = 18f;   // Zoom-out limit (players far apart)
    public float distanceMultiplier = 1.2f; // How aggressively to zoom out

    private Vector3 velocity = Vector3.zero;
    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (playerA == null || playerB == null) return;

        // 1. Midpoint between both players
        Vector3 midpoint = (playerA.position + playerB.position) * 0.5f;

        // Only flatten to ground level if followHeight is FALSE
        if (!followHeight)
        {
            midpoint.y = 0f;
        }

        midpoint += lookOffset;

        // 2. Handle Zoom
        Vector3 dynamicOffset = offset;
        if (dynamicZoom)
        {
            float dist = Vector3.Distance(
                new Vector3(playerA.position.x, 0, playerA.position.z),
                new Vector3(playerB.position.x, 0, playerB.position.z));

            float zoom = Mathf.Clamp(dist * distanceMultiplier, minDistance, maxDistance);
            Vector3 flatOffset = new Vector3(offset.x, 0f, offset.z).normalized * zoom;
            dynamicOffset = new Vector3(flatOffset.x, offset.y, flatOffset.z);
        }

        // 3. Apply Orbit Rotation to the offset position
        if (orbitWithRotation)
        {
            // Rotate the offset around the Y axis so the camera physically moves around the players
            Quaternion orbitRot = Quaternion.Euler(0f, fixedRotation.y, 0f);
            dynamicOffset = orbitRot * dynamicOffset;
        }

        // 4. Compute target position
        Vector3 targetPos = midpoint + dynamicOffset;

        // 5. Clamp to bounds if enabled
        if (useBounds)
        {
            targetPos.x = Mathf.Clamp(targetPos.x, minBounds.x, maxBounds.x);
            targetPos.z = Mathf.Clamp(targetPos.z, minBounds.y, maxBounds.y);
        }

        // 6. Smooth follow
        transform.position = Vector3.SmoothDamp(
            transform.position, targetPos, ref velocity, followSmoothTime);

        // 7. Apply your custom rotation
        transform.rotation = Quaternion.Euler(fixedRotation);
    }
}