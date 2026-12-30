using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

[Serializable, GeneratePropertyBag]
[Condition(name: "Nearest Guard Distance",
    story: "distance between [Treasure] and nearest of [Guards] [Operator] than [Threshold]",
    category: "Conditions",
    id: "7c1e4b9a2f5d4c8e9a3b6d0f1e2a4c57")]
public partial class NearestGuardDistanceCondition : Condition
{
    [SerializeReference] public BlackboardVariable<GameObject> Treasure;
    [SerializeReference] public BlackboardVariable<List<GameObject>> Guards;
    [Comparison(comparisonType: ComparisonType.All)]
    [SerializeReference] public BlackboardVariable<ConditionOperator> Operator;
    [SerializeReference] public BlackboardVariable<int> Threshold;

    public override bool IsTrue()
    {
        float nearest = float.MaxValue;

        foreach (GameObject guard in Guards.Value)
        {
            if (guard == null) continue;
            float distance = Vector3.Distance(Treasure.Value.transform.position, guard.transform.position);
            nearest = Mathf.Min(nearest, distance);
        }

        return ConditionUtils.Evaluate(nearest, Operator, Threshold.Value);
    }
}