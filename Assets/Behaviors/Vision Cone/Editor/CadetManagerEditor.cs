using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CadetManager))]
public class CadetManagerEditor : Editor
{
    private void OnSceneGUI()
    {
        CadetManager cadet = (CadetManager)target;

        Color c = Color.green;
        if (cadet.alertStage == AlertStage.Intrigued)
            c = Color.Lerp(Color.green, Color.red, cadet.alertLevel / 100f);
        else if (cadet.alertStage == AlertStage.Alerted)
            c = Color.red;

        Handles.color = new Color(c.r, c.g, c.b, 0.3f);
        Handles.DrawSolidArc(
            cadet.transform.position,
            cadet.transform.up,
            Quaternion.AngleAxis(-cadet.fovAngle / 2f, cadet.transform.up) * cadet.transform.forward,
            cadet.fovAngle,
            cadet.fov);

        Handles.color = c;
        cadet.fov = Handles.ScaleValueHandle(
            cadet.fov,
            cadet.transform.position + cadet.transform.forward * cadet.fov,
            cadet.transform.rotation,
            3,
            Handles.SphereHandleCap,
            1);
    }
}
