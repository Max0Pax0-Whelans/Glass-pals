using UnityEngine;

public class GlassCarryManager : MonoBehaviour
{
    [Header("Players")]
    public Transform playerA;
    public Transform playerB;

    [Header("Glass Settings")]
    public Transform glass;
    public float carryHeightOffset = 1.1f;
    public float forwardOffset = 0.3f;

    [Header("Height Control (Q/E)")]
    public float glassRaiseSpeed = 2f;
    public float maxRaiseHeight = 1.5f;
    public float maxLowerHeight = 0.8f;
    private float currentHeightOffset = 0f;
    private float raiseInputA = 0f;
    private float raiseInputB = 0f;

    [Header("Player Distance Limit")]
    [Tooltip("How far the player can physically stray from the glass before hitting an invisible wall.")]
    public float maxGripDistance = 0.3f;

    [Header("Hazard Layers")]
    public LayerMask hazardLayers;

    [Header("Break Effects")]
    public GameObject shatterPrefab;
    public GameObject breakParticles;
    public AudioClip breakSound;
    public float explosionForce = 300f;
    public float shatterLifetime = 5f;

    private bool isBroken = false;
    private Vector3 fixedGlassScale;

    // Startup Grace Period to prevent spawning inside hazards or physics glitches
    private int startupFrames = 0;
    private const int GraceFrames = 5;

    public bool IsBroken => isBroken;
    public System.Action OnGlassBroken;

    public enum PlayerSide { A, B }

    public void SetRaiseInputA(float input) { raiseInputA = Mathf.Clamp(input, -1f, 1f); }
    public void SetRaiseInputB(float input) { raiseInputB = Mathf.Clamp(input, -1f, 1f); }

    void Start()
    {
        if (playerA == null || playerB == null || glass == null) return;

        // Lock the scale so it NEVER stretches
        fixedGlassScale = glass.localScale;

        // Instantly snap players to their starting grip positions
        SnapPlayersToGlass();
    }

    void SnapPlayersToGlass()
    {
        Vector3 mid = (playerA.position + playerB.position) * 0.5f;
        Vector3 dir = (playerB.position - playerA.position).normalized;

        // Snap glass to midpoint
        glass.position = mid + Vector3.up * carryHeightOffset;
        glass.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up);

        // Snap players exactly to the edges
        float halfWidth = fixedGlassScale.x * 0.5f;
        Rigidbody rbA = playerA.GetComponent<Rigidbody>();
        Rigidbody rbB = playerB.GetComponent<Rigidbody>();

        if (rbA)
        {
            rbA.position = glass.position - glass.right * halfWidth;
            rbA.linearVelocity = Vector3.zero;
            rbA.angularVelocity = Vector3.zero;
        }
        if (rbB)
        {
            rbB.position = glass.position + glass.right * halfWidth;
            rbB.linearVelocity = Vector3.zero;
            rbB.angularVelocity = Vector3.zero;
        }
    }

    void LateUpdate()
    {
        if (isBroken || playerA == null || playerB == null || glass == null) return;

        // 1. Handle Raise/Lower Input
        float combinedInput = Mathf.Clamp(raiseInputA + raiseInputB, -1f, 1f);
        currentHeightOffset += combinedInput * glassRaiseSpeed * Time.deltaTime;
        currentHeightOffset = Mathf.Clamp(currentHeightOffset, -maxLowerHeight, maxRaiseHeight);

        // 2. Move Glass to Midpoint (No Stretch)
        Vector3 midpoint = (playerA.position + playerB.position) * 0.5f;
        midpoint.y = ((playerA.position.y + playerB.position.y) * 0.5f) + carryHeightOffset + currentHeightOffset;

        Vector3 avgFacing = (playerA.forward + playerB.forward).normalized;
        avgFacing.y = 0f;
        if (avgFacing.sqrMagnitude < 0.001f) avgFacing = Vector3.forward;

        glass.position = midpoint + avgFacing * forwardOffset;

        // Rotate to face between players
        Vector3 direction = (playerB.position - playerA.position).normalized;
        if (direction.sqrMagnitude > 0.001f)
            glass.rotation = Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up), Vector3.up);

        // Force fixed scale
        glass.localScale = fixedGlassScale;

        // 3. Check Hazards
        if (startupFrames < GraceFrames)
        {
            startupFrames++;
            return;
        }

        CheckHazards();
    }

    void FixedUpdate()
    {
        if (isBroken || playerA == null || playerB == null || glass == null) return;

        // Wait for physics to settle before clamping
        if (startupFrames < GraceFrames) return;

        // Hard clamp players to the glass grips
        ClampPlayer(playerA, -1f);
        ClampPlayer(playerB, 1f);
    }

    void ClampPlayer(Transform player, float side) // side: -1 for A, 1 for B
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb == null) return;

        // The exact point on the glass this player should be holding
        Vector3 gripPoint = glass.position + (glass.right * (fixedGlassScale.x * 0.5f * side));

        // Distance from player to grip point (ignoring Y so they can jump)
        Vector3 toGrip = gripPoint - player.position;
        toGrip.y = 0f;
        float dist = toGrip.magnitude;

        // If they walk too far, physically pull them back to the boundary
        if (dist > maxGripDistance)
        {
            Vector3 pullDir = toGrip.normalized;
            Vector3 allowedPos = gripPoint - pullDir * maxGripDistance;

            // Move them to the boundary
            rb.MovePosition(new Vector3(allowedPos.x, player.position.y, allowedPos.z));

            // Kill outward velocity so they hit an invisible wall
            float outwardVel = Vector3.Dot(rb.linearVelocity, -pullDir);
            if (outwardVel > 0f) rb.linearVelocity -= pullDir * outwardVel;
        }
    }

    void CheckHazards()
    {
        float halfLength = fixedGlassScale.x * 0.5f;
        float halfThick = Mathf.Max(fixedGlassScale.y, fixedGlassScale.z) * 0.5f;
        Vector3 halfExtents = new Vector3(halfLength, halfThick, halfThick);

        Collider[] hits = Physics.OverlapBox(glass.position, halfExtents, glass.rotation, hazardLayers, QueryTriggerInteraction.Collide);

        foreach (Collider col in hits)
        {
            if (col.gameObject == glass.gameObject) continue;
            if (col.CompareTag("Shard")) continue;

            // If we hit a hazard, break immediately
            BreakGlass(glass.position, -glass.forward, 5f);
            return;
        }
    }

    public void BreakGlass(Vector3 hitPoint, Vector3 impactDir, float force)
    {
        if (isBroken) return;
        isBroken = true;

        if (shatterPrefab != null)
        {
            GameObject shards = Instantiate(shatterPrefab, glass.position, glass.rotation);
            shards.transform.localScale = fixedGlassScale;
            shards.tag = "Shard";
            foreach (Transform t in shards.GetComponentsInChildren<Transform>()) t.gameObject.tag = "Shard";

            foreach (Rigidbody rb in shards.GetComponentsInChildren<Rigidbody>())
            {
                rb.isKinematic = false;
                rb.AddExplosionForce(explosionForce, hitPoint, 3f, 0.5f);
            }
            if (shatterLifetime > 0) Destroy(shards, shatterLifetime);
        }

        if (breakParticles != null) Destroy(Instantiate(breakParticles, hitPoint, Quaternion.identity), 3f);
        if (breakSound != null) AudioSource.PlayClipAtPoint(breakSound, hitPoint);

        OnGlassBroken?.Invoke();
        Destroy(glass.gameObject);
        glass = null;
    }

    public void NotifyGlassDestroyed()
    {
        if (isBroken) return;
        isBroken = true;
        OnGlassBroken?.Invoke();
        if (glass != null) Destroy(glass.gameObject);
    }

    public Vector3 GetGripPointForSide(PlayerSide side)
    {
        if (glass == null) return Vector3.zero;

        float halfLength = fixedGlassScale.x * 0.5f;
        Vector3 rightAxis = glass.right;

        Vector3 localOffset = side == PlayerSide.A
            ? -rightAxis * halfLength
            : rightAxis * halfLength;

        return glass.position + localOffset;
    }
}