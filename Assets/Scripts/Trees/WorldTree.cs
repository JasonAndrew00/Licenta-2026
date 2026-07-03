using UnityEngine;
using UnityEngine.AI;

public class WorldTree : MonoBehaviour
{
    [HideInInspector] public int spotIndex = -1;

    private void Start()
    {
        AutoSizeNavMeshObstacle();
    }

    public void Chop()
    {
        TreePlacer.Instance?.OnTreeChopped(spotIndex);
    }

    // copy the trunk collider's size onto the NavMeshObstacle so you never have to size it
    // by hand per prefab. animals path around the trunk, not the whole canopy.
    private void AutoSizeNavMeshObstacle()
    {
        NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle == null) return;

        CapsuleCollider col = GetComponentInChildren<CapsuleCollider>();
        if (col != null)
        {
            Vector3 worldCenter  = col.transform.TransformPoint(col.center);
            Vector3 localCenter  = transform.InverseTransformPoint(worldCenter);
            float   scaledRadius = col.radius * Mathf.Max(col.transform.lossyScale.x, col.transform.lossyScale.z);
            float   scaledHeight = col.height * col.transform.lossyScale.y;

            obstacle.shape  = NavMeshObstacleShape.Capsule;
            obstacle.radius = scaledRadius;
            obstacle.height = scaledHeight;
            obstacle.center = localCenter;
        }
        else
        {
            Collider[] cols = GetComponentsInChildren<Collider>();
            if (cols.Length == 0) return;

            Bounds bounds = cols[0].bounds;
            foreach (var c in cols) bounds.Encapsulate(c.bounds);

            Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
            obstacle.shape  = NavMeshObstacleShape.Box;
            obstacle.size   = bounds.size;
            obstacle.center = localCenter;
        }

        obstacle.carveOnlyStationary = false;
    }
}
