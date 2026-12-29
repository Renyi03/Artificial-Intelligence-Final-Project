using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CapsuleCollider), typeof(NavMeshAgent))]
public class FlockAgent : MonoBehaviour
{
    CapsuleCollider agentCollider;
    public CapsuleCollider AgentCollider { get { return agentCollider; } }


    public bool IsLeader { get; private set; }
    public Vector3 WanderTarget { get; set; }   // Used by the leader's wander behavior
    public bool HasWanderTarget { get; set; }

    Renderer rend;
    NavMeshAgent nav;

    [Header("Flight")]
    public float flutterHeight = 0.6f;    // how high they rise above the normal height
    public float flutterSpeed = 2f;       // how quickly they go up and down
    float baseHeight;
    public float flightHeight = 2f;
    public float Seed { get; private set; }

    // Awake instead of Start so the collider is ready before Flock uses it
    void Awake()
    {
        agentCollider = GetComponent<CapsuleCollider>();
        rend = GetComponentInChildren<Renderer>();
        nav = GetComponent<NavMeshAgent>();
        Seed = Random.Range(0f, 100f);
        baseHeight = nav.baseOffset;
        nav.updateRotation = false;   // the flock decides where to face
        nav.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    void Update()
    {
        // Raises and lowers the whole GameObject while it stays on the NavMesh
        float flutter = (Mathf.PerlinNoise(Time.time * flutterSpeed, Seed) - 0.5f) * 2f;
        nav.baseOffset = baseHeight + flightHeight + flutter * flutterHeight;
    }

    public void SetLeader(bool isLeader, Color color)
    {
        IsLeader = isLeader;
        HasWanderTarget = false;
        if (rend != null) rend.material.color = color;
    }

    public void Move(Vector3 velocity)
    {
        if (!nav.isOnNavMesh) return;
        velocity.y = 0f;
        if (velocity.sqrMagnitude > 0.0001f)
            transform.forward = velocity;
        nav.Move(velocity * Time.deltaTime);   // cannot leave the NavMesh
    }
}