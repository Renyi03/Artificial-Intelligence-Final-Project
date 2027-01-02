using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;

public class ThiefEvasion : MonoBehaviour
{
    public LayerMask obstacleMask;
    public float searchRadius = 25f;
    public float safeTime = 3f; 
    public float margin = 1.5f; // gap between the obstacle and the hiding spot
    public float minGuardDistance = 5f; // minimum distance of hiding spot to a guard

    private BehaviorGraphAgent agent;
    private GameObject spot; // empty game object that the thief will navigate to hide
    private GuardManager[] guards; // all the guards in the scene
    private Transform guard; // the guard that saw the thief most recently
    private float lastSeen; // time of the last sighting
    private float nextSearch; // time of the next re-check
    private bool isEvading;

    private bool spotIsCover;
    private float refreshEscape;

    private void Awake()
    {
        agent = GetComponent<BehaviorGraphAgent>();
        spot = new GameObject("EvadeSpot");
        guards = FindObjectsByType<GuardManager>(FindObjectsSortMode.None);
    }

    // called by script GuardManager every frame a guard sees the thief
    public void Seen(Transform seenBy)
    {
        guard = seenBy;
        lastSeen = Time.time;
        
        // choose a hiding spot and hand it to the graph
        if(!isEvading)
        {
            isEvading = true;
            FindSpot();
            agent.SetVariableValue("EvadeSpot", spot);
        }

        // makes the graph leave its current branch and sets state to "Evading"
        agent.SetVariableValue("ThiefState", ThiefState.Evading);
    }

    private void Update()
    {
        if (!isEvading) return;

        // if the thief has been unseen for long enough, go back to wander/hiding
        if (Time.time - lastSeen > safeTime)
        {
            isEvading = false;
            agent.GetVariable("HasTreasure", out BlackboardVariable<bool> hasTreasure);
            agent.SetVariableValue("ThiefState", hasTreasure.Value ? ThiefState.Hiding : ThiefState.Wander);
        }

        // otherwise, re-checks the spot 4 times x second
        else if (Time.time >= nextSearch)
        {
            nextSearch = Time.time + 0.25f;
            bool seenNow = Time.time - lastSeen < 0.3f;

            // distance to the spot, ignoring the height
            bool arrived = Vector3.ProjectOnPlane(spot.transform.position - transform.position, Vector3.up).magnitude < 1f;

            // Move on if the spot is exposed, or if the thief got there and is still seen
            bool isExposed = spotIsCover && !IsHidden(spot.transform.position);
            bool isStale = !spotIsCover && Time.time >= refreshEscape;

            if (isExposed || isStale || (arrived && seenNow)) FindSpot();
        }
    }

    // tests several points behind an obstacle and keeps the best one
    private void FindSpot()
    {
        bool seenNow = Time.time - lastSeen < 0.3f;
        Vector3 best = Vector3.zero;
        float bestScore = float.MaxValue; // score of how good the spot is, lower = better

        // iterates through every collider near the thief
        foreach (Collider col in Physics.OverlapSphere(transform.position, searchRadius, obstacleMask))
        {
            Vector3 center = col.bounds.center;

            // horizontal direction from the guard through the obstacle
            Vector3 away = Vector3.ProjectOnPlane(center - guard.position, Vector3.up).normalized;
            float radius = Mathf.Max(col.bounds.extents.x, col.bounds.extents.z);

            // tries 3 points: straight behind, and slightly to each side
            foreach (float angle in new[] { -35f, 0f, 35f })
            {
                Vector3 point = center + Quaternion.Euler(0, angle, 0) * away * (radius + margin);
                point.y = transform.position.y;

                // discards points with no walkable navmesh
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                if (Physics.CheckSphere(hit.position + Vector3.up, 0.4f, obstacleMask, QueryTriggerInteraction.Ignore)) continue;

                float distThiefToSpot = Vector3.Distance(transform.position, hit.position);
                float distGuardToSpot = NearestGuard(hit.position);

                if (seenNow && distThiefToSpot < 3f) continue; // current area is exposed
                if (distGuardToSpot < minGuardDistance || distGuardToSpot < distThiefToSpot) continue; // too risky
                if (!IsHidden(hit.position)) continue; // a guard could see it

                // preferes spots close to the thief and far from guards
                float score = distThiefToSpot - distGuardToSpot * 0.5f;
                if (score < bestScore) 
                { 
                    bestScore = score; best = hit.position; 
                }
            }
        }

        spotIsCover = bestScore < float.MaxValue;
        refreshEscape = Time.time + 1.5f;

        // if nothing safe: run to whichever nearby point is farthest from the guards
        if (bestScore == float.MaxValue)
        {
            float farthest = -1f;

            // tries 8 directions around the thief, 8 units away
            for (int a = 0; a < 360; a += 45)
            {
                Vector3 point = transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 8f;
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                if (Physics.CheckSphere(hit.position + Vector3.up, 0.4f, obstacleMask, QueryTriggerInteraction.Ignore)) continue;

                float distance = NearestGuard(hit.position);
                if (distance > farthest) 
                { 
                    farthest = distance; 
                    best = hit.position; 
                }
            }
            if (farthest < 0f) return; // if there's no walkable point, keep the old spot
        }

        // moving this object changes where the thief is heading
        spot.transform.position = best;
    }

    // distrance from a point to the closest guard
    private float NearestGuard(Vector3 point)
    {
        float nearest = float.MaxValue;
        foreach (GuardManager g in guards)
        {
            nearest = Mathf.Min(nearest, Vector3.Distance(g.transform.position, point));
        }

        return nearest;
    }

    // returns true if obstacle blocks every guard's view of that point
    private bool IsHidden(Vector3 point)
    {
        foreach (GuardManager g in guards)
        {
            // guards that are too far away cannot see it
            if (Vector3.Distance(g.transform.position, point) > g.fov + 2f) continue;

            Vector3 eyes = g.transform.position + Vector3.up * g.eyeHeight;
            Vector3 body = point + Vector3.up; // thief's center above the ground
            // Half a unit sideways, to check the edges of the thief's body
            Vector3 side = Vector3.Cross(Vector3.up, (body - eyes).normalized) * 0.5f;

            // if any of the 3 lines is clear, the thief would be visible
            foreach (Vector3 target in new[] { body, body + side, body - side })
            {
                // Linecast checks whether any collider lies between two points
                if (!Physics.Linecast(eyes, target, obstacleMask, QueryTriggerInteraction.Ignore)) return false;
            }

        }
        return true;
    }

    private void OnDrawGizmos()
    {
        if (!isEvading || spot == null) return;
        Gizmos.color = spotIsCover ? Color.green : Color.yellow;
        Gizmos.DrawSphere(spot.transform.position, 0.5f);
        Gizmos.DrawLine(transform.position, spot.transform.position);
    }
}
