using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Follow Formation", story: "[Self] keeps its place in [Squad]", category: "Action", id: "7f3a9c2e5b814d60a1e4c8b92d5f6a13")]
public partial class FollowFormationAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Squad;
    [SerializeReference] public BlackboardVariable<float> Speed = new(3f);

    NavMeshAgent agent;
    SoldierSquad squad;

    protected override Status OnStart()
    {
        agent = Self.Value.GetComponent<NavMeshAgent>();
        squad = Squad.Value.GetComponent<SoldierSquad>();
        if (agent == null || squad == null) return Status.Failure;

        agent.speed = Speed.Value;
        agent.stoppingDistance = 0.1f;
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        agent.SetDestination(squad.GetSlot(agent));

        //Once stopped, turn to face the same way as the squad object
        if (!agent.pathPending && agent.remainingDistance <= 0.3f)
        {
            agent.transform.rotation = Quaternion.RotateTowards(
                agent.transform.rotation, squad.transform.rotation, 180f * Time.deltaTime);
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (agent != null && agent.isOnNavMesh) agent.ResetPath();
    }
}