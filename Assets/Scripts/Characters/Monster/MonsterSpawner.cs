using Dreamteck.Splines;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private MonsterUnit monsterPrefab;
    [SerializeField] private SplineComputer route;
    [SerializeField, Min(0f)] private float laneSpacing = 0.35f;

    private int nextLane;

    public MonsterUnit Spawn()
    {
        if (monsterPrefab == null || route == null || route.pointCount < 2)
        {
            Debug.LogError("Assign a monster prefab and a spline with at least two points.", this);
            return null;
        }

        MonsterUnit monster = Instantiate(monsterPrefab);
        monster.InitializeRoute(route, (nextLane - 1) * laneSpacing);
        nextLane = (nextLane + 1) % 3;
        return monster;
    }
}
