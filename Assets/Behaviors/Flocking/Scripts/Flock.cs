using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Flock : MonoBehaviour
{
    public FlockAgent agentPrefab;
    List<FlockAgent> agents = new List<FlockAgent>();
    public FlockBehavior behavior;

    [Range(5, 50)]
    public int startingCount = 15;
    const float agentDensity = 0.2f;

    [Range(1f, 100f)]
    public float driveFactor = 10f;

    [Range(1f, 100f)]
    public float maxSpeed = 5f;

    [Range(1f, 20)]
    public float neighborRadius = 2f;

    [Range(0f, 1f)]
    public float avoidanceRadiusMultiplier = 0.5f;

    float sqMaxSpeed;
    float sqNeighborRadius;
    float sqAvoidanceRadius;
    public float SqAvoidanceRadius { get { return sqAvoidanceRadius; } }

    [Header("Leaders")]
    [Range(0, 10)] public int leaderCount = 1;          // the leader selector
    public FlockBehavior leaderBehavior;                 // wander + obstacle avoidance
    [Range(0.1f, 2f)] public float leaderSpeedMultiplier = 1.5f;
    public Color leaderColor = Color.red;
    public Color followerColor = Color.white;
    public float wanderRadius = 20f;                     // area the leaders roam in

    [Header("Patrol")]
    public Transform patrolCenter;       // the object that patrols; empty = this object
    public float homeRadius = 4f;
    public float homeWeight = 1f;
    [Header("Speed by distance")]
    public float nearSpeedFactor = 0.6f;  // speed multiplier at the centre
    public float farSpeedFactor = 2f;     // speed multiplier when far away
    public float farDistance = 8f;        // distance where the maximum is reached
    NavMeshPath path;

    [Header("Flight")]
    public float jitterAngle = 70f;                    // max swerve in degrees
    public float jitterFrequency = 1.5f;               // how often they change direction
    [Range(0f, 1f)] public float minSpeedRatio = 0.3f; // never hover completely still
    [Range(0f, 1f)] public float orbitWeight = 0.5f;
    Vector3 Center => patrolCenter != null ? patrolCenter.position : transform.position;

    public List<FlockAgent> Leaders { get; private set; } = new List<FlockAgent>();
    int appliedLeaderCount = -1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        path = new NavMeshPath();
        sqMaxSpeed = maxSpeed * maxSpeed;
        sqNeighborRadius = neighborRadius * neighborRadius;
        sqAvoidanceRadius = sqNeighborRadius * avoidanceRadiusMultiplier * avoidanceRadiusMultiplier;

        for (int i = 0; i < startingCount; i++)
        {
            Vector2 disc = Random.insideUnitCircle;   // spread on the ground plane
            Vector3 spawn = Center + new Vector3(disc.x, 0f, disc.y) * startingCount * agentDensity;
            if (!NavMesh.SamplePosition(spawn, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                continue;   // no NavMesh nearby: skip this agent

            FlockAgent newAgent = Instantiate(
                agentPrefab,
                hit.position,
                Quaternion.Euler(Vector3.forward * Random.Range(0f, 360f))
                );   // no parent, so moving the Flock object can't drag the agents
            newAgent.name = "Agent" + i;
            agents.Add(newAgent);
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Re-assign leaders live if the slider changed (also works in Play mode)
        if (leaderCount != appliedLeaderCount) ApplyLeaderCount();

        foreach (FlockAgent agent in agents)
        {
            List<Transform> context = GetNearbyObjects(agent);

            FlockBehavior b = (agent.IsLeader && leaderBehavior != null) ? leaderBehavior : behavior;
            float speedLimit = agent.IsLeader ? maxSpeed * leaderSpeedMultiplier : maxSpeed;

            Vector3 move = b.CalculateMove(agent, context, this) * driveFactor;
            move.y = 0f;
            move = Vector3.ClampMagnitude(move, speedLimit);
            // Each agent reads its own noise, so they swerve independently
            float noise = Mathf.PerlinNoise(agent.Seed, Time.time * jitterFrequency);
            float angle = Mathf.Clamp(noise * 2f - 1f, -1f, 1f) * jitterAngle;
            Vector3 heading = move.sqrMagnitude > 0.001f ? move.normalized : agent.transform.forward;
            float pace = Mathf.Max(move.magnitude, speedLimit * minSpeedRatio);
            move = Quaternion.Euler(0f, angle, 0f) * heading * pace;

            Vector3 toCenter = Center - agent.transform.position;
            toCenter.y = 0f;
            Vector3 orbit = Vector3.Cross(Vector3.up, toCenter.normalized);
            move = Vector3.Lerp(move, orbit * speedLimit, orbitWeight);
            move = ReturnToCenter(agent, move, speedLimit);

            // Progressive speed: slow near the centre, fast when far
            Vector3 offset = Center - agent.transform.position;
            offset.y = 0f;
            float far = Mathf.InverseLerp(0f, farDistance, offset.magnitude);
            move *= Mathf.Lerp(nearSpeedFactor, farSpeedFactor, far);

            agent.Move(move);
        }
    }

    // Blends from pure flocking (inside homeRadius) to pure return (1.5 x homeRadius)
    Vector3 ReturnToCenter(FlockAgent agent, Vector3 flockMove, float speed)
    {
        Vector3 from = agent.transform.position;
        Vector3 target = Center;
        bool blocked = false;

        bool agentFound = NavMesh.SamplePosition(from, out NavMeshHit a, 5f, NavMesh.AllAreas);
        bool centerFound = NavMesh.SamplePosition(Center, out NavMeshHit c, 20f, NavMesh.AllAreas);

        if (agentFound && centerFound)
        {
            target = c.position;
            from = a.position;
            if (NavMesh.Raycast(a.position, c.position, out _, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, c.position, NavMesh.AllAreas, path)
                && path.corners.Length > 1)
            {
                target = path.corners[1];   // next corner around the obstacle
                blocked = true;
            }
        }
        else Debug.LogWarning("Flock: no NavMesh near " + (centerFound ? agent.name : "the patrol center"), this);

        Vector3 offset = Center - agent.transform.position;
        offset.y = 0f;
        float weight = blocked ? 1f :
            Mathf.InverseLerp(homeRadius, homeRadius * 1.5f, offset.magnitude) * homeWeight;

        Vector3 direction = target - from;
        direction.y = 0f;
        //Debug.DrawLine(agent.transform.position, target, blocked ? Color.yellow : Color.green);
        return Vector3.Lerp(flockMove, direction.normalized * speed, weight);
    }

    List<Transform> GetNearbyObjects(FlockAgent agent)
    {
        List<Transform> context = new List<Transform>();
        Collider[] contextColliders = Physics.OverlapSphere(agent.transform.position, neighborRadius);
        foreach (Collider collider in contextColliders)
        {
            if (collider != agent.AgentCollider)
            {
                context.Add(collider.transform);
            }
        }
        return context;
    }

    void ApplyLeaderCount()
    {
        int count = Mathf.Clamp(leaderCount, 0, agents.Count);
        Leaders.Clear();
        for (int i = 0; i < agents.Count; i++)
        {
            bool isLeader = i < count;
            agents[i].SetLeader(isLeader, isLeader ? leaderColor : followerColor);
            if (isLeader) Leaders.Add(agents[i]);
        }
        appliedLeaderCount = leaderCount;
    }
}
