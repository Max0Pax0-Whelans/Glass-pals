using UnityEngine;

public class GlassCarryManager : MonoBehaviour
{
    // --- STATIC INSTANCE (This is the magic fix) ---
    public static GlassCarryManager Instance;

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
    private int startupFrames = 0;
    private const int GraceFrames = 5;

    public bool IsBroken => isBroken;
    public System.Action OnGlassBroken;
    public enum PlayerSide { A, B }

    public void SetRaiseInputA(float input) { raiseInputA = Mathf.Clamp(input, -1f, 1f); }
    public void SetRaiseInputB(float input) { raiseInputB = Mathf.Clamp(input, -1f, 1f); }

    void Awake()
    {
        // Register this manager as the active one in the scene
        Instance = this;
    }

    void OnDestroy()
    {
        // Unregister when leaving the level
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (glass != null) fixedGlassScale = glass.localScale;
    }

    void LateUpdate()
    {
        // Safety net: if players weren't assigned in the inspector, find them
        if (playerA == null || playerB == null)
        {
            PlayerMovement[] players = FindObjectsOfType<PlayerMovement>();
            foreach (var p in players)
            {
                if (p.inputScheme == InputScheme.WASD && playerA == null) playerA = p.transform;
                if (p.inputScheme == InputScheme.ArrowKeys && playerB == null) playerB = p.transform;
            }
        }

        // Safety net: if glass wasn't assigned, find it
        if (glass == null)
        {
            GameObject g = GameObject.Find("Glass");
            if (g != null)
            {
                glass = g.transform;
                fixedGlassScale = glass.localScale;
            }
        }

        if (isBroken || playerA == null || playerB == null || glass == null) return;

        // 1. Handle Raise/Lower Input
        float combinedInput = Mathf.Clamp(raiseInputA + raiseInputB, -1f, 1f);
        currentHeightOffset += combinedInput * glassRaiseSpeed * Time.deltaTime;
        currentHeightOffset = Mathf.Clamp(currentHeightOffset, -maxLowerHeight, maxRaiseHeight);

        // 2. Move Glass to Midpoint
        Vector3 midpoint = (playerA.position + playerB.position) * 0.5f;
        midpoint.y = ((playerA.position.y + playerB.position.y) * 0.5f) + carryHeightOffset + currentHeightOffset;

        Vector3 avgFacing = (playerA.forward + playerB.forward).normalized;
        avgFacing.y = 0f;
        if (avgFacing.sqrMagnitude < 0.001f) avgFacing = Vector3.forward;

        glass.position = midpoint + avgFacing * forwardOffset;

        Vector3 direction = (playerB.position - playerA.position).normalized;
        if (direction.sqrMagnitude > 0.001f)
            glass.rotation = Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up), Vector3.up);

        glass.localScale = fixedGlassScale;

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
        if (startupFrames < GraceFrames) return;

        ClampPlayer(playerA, -1f);
        ClampPlayer(playerB, 1f);
    }

    void ClampPlayer(Transform player, float side)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb == null) return;

        Vector3 gripPoint = glass.position + (glass.right * (fixedGlassScale.x * 0.5f * side));
        Vector3 toGrip = gripPoint - player.position;
        toGrip.y = 0f;
        float dist = toGrip.magnitude;

        if (dist > maxGripDistance)
        {
            Vector3 pullDir = toGrip.normalized;
            Vector3 allowedPos = gripPoint - pullDir * maxGripDistance;
            rb.MovePosition(new Vector3(allowedPos.x, player.position.y, allowedPos.z));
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
        Vector3 localOffset = side == PlayerSide.A ? -rightAxis * halfLength : rightAxis * halfLength;
        return glass.position + localOffset;
    }
}