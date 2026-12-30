using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "CheckPatrol", story: "Manage [Self] [State] according to [Treasure] , [Police] , [Flock] , [knowsFlock] , [ThiefDistanceWithFlock] , and [TreasureDistanceWithPolice]", category: "Action", id: "c21d19d95281c132801e34dd0b899b38")]
public partial class ThiefWander : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Treasure;
    [SerializeReference] public BlackboardVariable<GameObject> Police;
    [SerializeReference] public BlackboardVariable<GameObject> Flock;
    [SerializeReference] public BlackboardVariable<ThiefState> State;
    [SerializeReference] public BlackboardVariable<bool> knowsFlock;
    [SerializeReference] public BlackboardVariable<int> ThiefDistanceWithFlock;
    [SerializeReference] public BlackboardVariable<int> TreasureDistanceWithPolice;

    protected override Status OnUpdate()
    {
        //Something else changed the state (e.g. evading), so leave Wander
        if (State.Value != ThiefState.Wander)
        {
            return Status.Success;
        }

        if (!knowsFlock.Value && Distance(Self.Value, Flock.Value) <= ThiefDistanceWithFlock.Value)
        {
            knowsFlock.Value = true;
        }

        if (knowsFlock.Value && Distance(Treasure.Value, Police.Value) > TreasureDistanceWithPolice.Value)
        {
            State.Value = ThiefState.Guided;
            return Status.Success;
        }

        return Status.Running; //Keep patrolling
    }

    static float Distance(GameObject a, GameObject b)
    {
        return Vector3.Distance(a.transform.position, b.transform.position);
    }
}
