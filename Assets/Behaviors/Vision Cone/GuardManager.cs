using UnityEngine;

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

    private void Awake()
    {
        alertStage = AlertStage.Peaceful;
        alertLevel = 0;

    }

    private void Update()
    {
        bool thiefInFOV = false;
        Collider[] targetsInFOV = Physics.OverlapSphere(transform.position, fov);
        
        foreach (Collider c in targetsInFOV)
        {
            if (c.CompareTag("Thief"))
            {
                float signedAngle = Vector3.Angle(
                    transform.forward,
                    c.transform.position - transform.position);

                if (Mathf.Abs(signedAngle) < fovAngle / 2) thiefInFOV = true;
                break;
            }
        }
        UpdateAlertStage(thiefInFOV);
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
