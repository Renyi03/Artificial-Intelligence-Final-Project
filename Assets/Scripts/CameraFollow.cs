using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform thief;

    // Update is called once per frame
    void Update()
    {
        transform.position = thief.transform.position + new Vector3(0, 30, 0);
    }
}
