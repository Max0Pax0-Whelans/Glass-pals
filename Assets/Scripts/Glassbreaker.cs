using UnityEngine;

public class GlassHazard : MonoBehaviour
{
    public LayerMask hazardLayers;
    private GlassCarryManager manager;

    void Start()
    {
        manager = FindObjectOfType<GlassCarryManager>();
    }

    void Update()
    {
        if (manager == null || manager.IsBroken) return;

        // Check if the glass is currently overlapping any hazard
        Collider[] hits = Physics.OverlapBox(transform.position, transform.localScale * 0.5f, transform.rotation, hazardLayers);

        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            if (hit.CompareTag("Shard")) continue;

            manager.BreakGlass(transform.position, Vector3.zero, 0f);
            break;
        }
    }
}