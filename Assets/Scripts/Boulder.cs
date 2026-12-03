using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Boulder : MonoBehaviour
{
    [Header("Hazard Detection (Breaks Glass)")]
    [Tooltip("Layers that will shatter the glass when hit by the boulder.")]
    public LayerMask hazardLayers;
    [Tooltip("Radius of the swept-sphere used to detect the glass. Keep small (0.1 - 0.5).")]
    public float sweepRadius = 0.4f;
    [Tooltip("The force applied to the glass shards when broken.")]
    public float breakForce = 10f;

    [Header("Respawn Trigger")]
    [Tooltip("Layers that trigger a respawn when the boulder collides with them.")]
    public LayerMask respawnOnLayers;
    [Tooltip("If true, respawns on ANY collision instead of just the specified layers.")]
    public bool respawnOnAnyCollision = false;

    [Header("Respawn Settings")]
    [Tooltip("Delay before respawning after a collision.")]
    public float respawnDelay = 0.5f;
    [Tooltip("Optional impact effect prefab.")]
    public GameObject impactEffectPrefab;
    [Tooltip("Optional impact sound.")]
    public AudioClip impactSound;

    [Header("Reset Physics")]
    [Tooltip("Zero out velocity and angular velocity on respawn.")]
    public bool resetVelocity = true;

    private Rigidbody rb;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isRespawning = false;
    private bool hasShatteredGlass = false;

    private Vector3 previousPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        originalPosition = transform.position;
        originalRotation = transform.rotation;
    }

    void Start()
    {
        previousPosition = transform.position;
    }

    void LateUpdate()
    {
        if (isRespawning || hasShatteredGlass) return;

        // ---- 1. Swept-sphere along movement (Detect Glass) ----
        Vector3 currentPos = transform.position;
        Vector3 delta = currentPos - previousPosition;
        float distance = delta.magnitude;

        if (distance > 0.001f)
        {
            Vector3 direction = delta.normalized;
            float castDistance = distance + sweepRadius * 2f;

            RaycastHit[] hits = Physics.SphereCastAll(
                previousPosition,
                sweepRadius,
                direction,
                castDistance,
                hazardLayers,
                QueryTriggerInteraction.Collide);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.gameObject == gameObject) continue;

                // If we hit the glass, break it
                BreakGlass(hit.collider.gameObject, hit.point);
                return;
            }
        }

        // ---- 2. At-rest overlap (Detect Glass) ----
        Collider[] overlaps = Physics.OverlapSphere(
            currentPos,
            sweepRadius,
            hazardLayers,
            QueryTriggerInteraction.Collide);

        foreach (Collider col in overlaps)
        {
            if (col == null) continue;
            if (col.gameObject == gameObject) continue;

            Vector3 hitPoint = col.ClosestPoint(currentPos);
            BreakGlass(col.gameObject, hitPoint);
            return;
        }

        previousPosition = currentPos;
    }

    void BreakGlass(GameObject hitObject, Vector3 hitPoint)
    {
        // Try to find the GlassCarryManager
        GlassCarryManager glassManager = hitObject.GetComponent<GlassCarryManager>();
        if (glassManager == null)
            glassManager = FindObjectOfType<GlassCarryManager>();

        if (glassManager != null && !glassManager.IsBroken)
        {
            hasShatteredGlass = true;
            Vector3 impactDir = (hitObject.transform.position - hitPoint).normalized;
            glassManager.BreakGlass(hitPoint, impactDir, breakForce);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isRespawning) return;

        // Check for respawn logic
        bool shouldRespawn = respawnOnAnyCollision
            || ((1 << collision.gameObject.layer) & respawnOnLayers) != 0;

        if (!shouldRespawn) return;

        Vector3 hitPoint = collision.contacts.Length > 0
            ? collision.contacts[0].point
            : transform.position;

        StartRespawn(hitPoint);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isRespawning) return;

        bool shouldRespawn = respawnOnAnyCollision
            || ((1 << other.gameObject.layer) & respawnOnLayers) != 0;

        if (!shouldRespawn) return;

        Vector3 hitPoint = other.ClosestPoint(transform.position);
        StartRespawn(hitPoint);
    }

    void StartRespawn(Vector3 hitPoint)
    {
        isRespawning = true;

        // Spawn impact effect
        if (impactEffectPrefab != null)
        {
            GameObject fx = Instantiate(impactEffectPrefab, hitPoint, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (impactSound != null)
            AudioSource.PlayClipAtPoint(impactSound, hitPoint);

        // Hide and stop physics during delay
        SetPhysicsActive(false);
        SetVisible(false);

        Invoke(nameof(DoRespawn), respawnDelay);
    }

    void DoRespawn()
    {
        // Reset position and rotation
        transform.position = originalPosition;
        transform.rotation = originalRotation;
        previousPosition = originalPosition; // Reset sweep position
        hasShatteredGlass = false;           // Reset glass break state

        if (resetVelocity)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Make visible again
        SetVisible(true);

        // Reactivate physics
        SetPhysicsActive(true);

        isRespawning = false;
    }

    void SetPhysicsActive(bool active)
    {
        rb.isKinematic = !active;
        rb.useGravity = active;

        if (active && resetVelocity)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = visible;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = visible;
    }

    public void TriggerRespawn()
    {
        if (!isRespawning)
            StartRespawn(transform.position);
    }
}