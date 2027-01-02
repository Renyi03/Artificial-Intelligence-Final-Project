using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SoldierSquad : MonoBehaviour
{
    public enum Shape { Line, Grid, V, Circle }

    public List<NavMeshAgent> cadets = new();
    public float spacing = 2f;
    public float holdTime = 4f;
    public float arriveDistance = 0.5f;

    Shape shape = Shape.Line;
    float timer;

    void Update()
    {
        //The timer only runs while everybody is in place, so it is paused when someone is chasing
        if (!EveryoneInPlace())
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer >= holdTime)
        {
            shape = (Shape)(((int)shape + 1) % System.Enum.GetValues(typeof(Shape)).Length);
            timer = 0f;
        }
    }

    public Vector3 GetSlot(NavMeshAgent cadet)
    {
        int i = cadets.IndexOf(cadet);
        if (i < 0) return cadet.transform.position;

        Vector3 world = transform.TransformPoint(LocalSlot(i, cadets.Count));
        return NavMesh.SamplePosition(world, out var hit, 2f, NavMesh.AllAreas) ? hit.position : world;
    }

    Vector3 LocalSlot(int i, int count) //i is the cadet number in the list
    {
        switch (shape)
        {
            case Shape.Line:
                return new Vector3((i - (count - 1) / 2f) * spacing, 0, 0);

            case Shape.Grid:
                int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
                return new Vector3((i % columns - (columns - 1) / 2f) * spacing, 0, -(i / columns) * spacing);

            case Shape.V:
                int row = (i + 1) / 2; 
                int side = i % 2 == 0 ? 1 : -1; //to know what side of the V shape has to be (0, 1, 1, 2, 2...)
                return new Vector3(side * row * spacing, 0, -row * spacing);

            default: //Circle
                float angle = i * Mathf.PI * 2f / count;
                float radius = Mathf.Max(spacing, count * spacing / (2f * Mathf.PI));
                return new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
        }
    }

    bool EveryoneInPlace()
    {
        foreach (var cadet in cadets)
        {
            Vector3 offset = GetSlot(cadet) - cadet.transform.position;
            offset.y = 0;
            if (offset.magnitude > arriveDistance) return false;
        }
        return true;
    }
}