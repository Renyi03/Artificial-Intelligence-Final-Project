using Unity.Behavior;
using UnityEngine;

public class ThiefEvasion : MonoBehaviour
{
    public LayerMask obstacleMask;
    public float searchRadius = 25f;
    public float safeTime = 5f;
    public float margin = 1.5f;

    private BehaviorGraphAgent agent;
}
