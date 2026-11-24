using Dreamteck.Splines;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private MonsterUnit[] monsterPrefab;
    [SerializeField] private SplineComputer route;
    [SerializeField, Min(0f)] private float laneSpacing = 0.28f;

    private int nextLane;

    [ContextMenu("Spawn")]
    public void Spawn()
    {
        if (!Application.isPlaying) return;

        if (monsterPrefab == null || monsterPrefab.Length == 0 || monsterPrefab[0] == null ||
            route == null || route.pointCount < 2)
        {
            Debug.LogWarning("Assign a monster prefab and a route with at least two points.", this);
            return;
        }

        MonsterUnit monster = Instantiate(monsterPrefab[0], transform, false);
        monster.InitializeRoute(route, (nextLane - 1) * laneSpacing);
        nextLane = (nextLane + 1) % 3;
    }
}
