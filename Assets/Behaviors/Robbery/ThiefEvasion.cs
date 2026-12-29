using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;

public class ThiefEvasion : MonoBehaviour
{
    public LayerMask obstacleMask;
    public float searchRadius = 25f;
    public float safeTime = 5f;
    public float margin = 1.5f;

    private BehaviorGraphAgent agent;
    private GameObject spot;
    private Transform guard;
    private float lastSeen, nextSearch;
    private bool isEvading;

    private void Awake()
    {
        agent = GetComponent<BehaviorGraphAgent>();
        spot = new GameObject("EvadeSpot");
    }

    public void Seen(Transform seenBy)
    {
        guard = seenBy;
        lastSeen = Time.time;
        
        if(!isEvading)
        {
            isEvading = true;
            FindSpot();
            agent.SetVariableValue("EvadeSpot", spot);
        }

        bool ok = agent.SetVariableValue("State", ThiefState.Evading);
        agent.GetVariable("State", out BlackboardVariable<ThiefState> current);
        //Debug.Log($"Seen by {seenBy.name} | set: {ok} | State is now: {current?.Value}");
    }

    private void Update()
    {
        if (!isEvading) return;

        if (Time.time - lastSeen > safeTime)
        {
            isEvading = false;
            agent.GetVariable("HasTreasure", out BlackboardVariable<bool> has);
            agent.SetVariableValue("State", has.Value ? ThiefState.Hiding : ThiefState.Wander);
        }

        else if (Time.time >= nextSearch) FindSpot();
    }

    private void FindSpot()
    {
        nextSearch = Time.time + 0.5f;

        // fallback: run directly away
        Vector3 best = transform.position + (transform.position - guard.position).normalized * 6f;
        float bestScore = float.MaxValue;

        foreach (Collider col in Physics.OverlapSphere(transform.position, searchRadius, obstacleMask))
        {
            Vector3 center = col.bounds.center;
            Vector3 away = Vector3.ProjectOnPlane(center - guard.position, Vector3.up).normalized;
            float radius = Mathf.Max(col.bounds.extents.x, col.bounds.extents.z);
            Vector3 point = center + away * (radius + margin);
            point.y = transform.position.y;

            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
            if (!Physics.Linecast(guard.position + Vector3.up * 0.5f, hit.position + Vector3.up,
                    obstacleMask, QueryTriggerInteraction.Ignore)) continue;

            float score = Vector3.Distance(transform.position, hit.position)
                        - Vector3.Distance(guard.position, hit.position) * 0.5f;

            if (score < bestScore) { bestScore = score; best = hit.position; }
        }

        spot.transform.position = best;
    }
}
