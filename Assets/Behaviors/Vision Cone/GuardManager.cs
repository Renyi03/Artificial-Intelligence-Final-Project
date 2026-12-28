using Unity.Behavior;
using Unity.VisualScripting;
using UnityEngine;

[BlackboardEnum]
public enum GuardState
{
    Patrol,
    Chase
}

public enum AlertStage
{
    Peaceful,
    Intrigued,
    Alerted
}

public class GuardManager : MonoBehaviour
{
    public float fov;
    [Range(0, 360)] public float fovAngle; // angle in degrees

    public AlertStage alertStage;
    [Range(0, 100)] public float alertLevel; // 0: peaceful, 100: alerted

    public float loseSightTime = 3f;
    public GuardState guardState = GuardState.Patrol;

    private BehaviorGraphAgent agent;
    private float timeWithoutSight;

    private void Awake()
    {
        alertStage = AlertStage.Peaceful;
        alertLevel = 0;
        agent = GetComponent<BehaviorGraphAgent>();
    }

    private void Update()
    {
        GameObject thief = null;

        foreach (Collider c in Physics.OverlapSphere(transform.position, fov))
        {
            if (!c.CompareTag("Thief")) continue;

            float angle = Vector3.Angle(transform.forward, c.transform.position - transform.position);
            if (angle < fovAngle / 2) thief = c.gameObject;
            break;
        }

        UpdateAlertStage(thief != null);
        UpdateGuardState(thief);
    }

    private void UpdateGuardState(GameObject thief)
    {
        if(thief != null)
        {
            timeWithoutSight = 0f;
            agent.SetVariableValue("Thief", thief);
            SetState(GuardState.Chase);
        }

        else if(guardState == GuardState.Chase)
        {
            timeWithoutSight += Time.deltaTime;
            if (timeWithoutSight >= loseSightTime) SetState(GuardState.Patrol);
        }
    }

    private void SetState(GuardState state)
    {
        guardState = state;
        agent.SetVariableValue("GuardState", state);
    }

    private void UpdateAlertStage(bool thiefInFOV)
    {
        switch (alertStage)
        {
            case AlertStage.Peaceful:
                if (thiefInFOV)
                    alertStage = AlertStage.Intrigued;
                break;
            case AlertStage.Intrigued:
                if (thiefInFOV)
                {
                    alertLevel++;
                    if (alertLevel >= 100)
                        alertStage = AlertStage.Alerted;
                }
                else
                {
                    alertLevel--;
                    if (alertLevel <= 0)
                        alertStage = AlertStage.Peaceful;
                }
                break;
            case AlertStage.Alerted:
                if (!thiefInFOV)
                    alertStage = AlertStage.Intrigued;
                break;
        }
    }

}
