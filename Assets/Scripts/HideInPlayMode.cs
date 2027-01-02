using UnityEngine;

public class HideInPlayMode : MonoBehaviour
{
    void Awake()
    {
        foreach (Renderer childRenderer in GetComponentsInChildren<Renderer>(true))
        {
            childRenderer.enabled = false;
        }
    }
}
