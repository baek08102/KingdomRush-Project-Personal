using Dreamteck.Splines;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private MonsterUnit[] monsterPrefab;
    [SerializeField] private SplineComputer route;
    [SerializeField] private MonsterOverlay overlay;
    [SerializeField, Min(0f)] private float laneSpacing = 0.28f;

    private int nextLane;

    [ContextMenu("Spawn")]
    public MonsterUnit Spawn()
    {
        if (!Application.isPlaying) return null;

        if (monsterPrefab == null || monsterPrefab.Length == 0 || monsterPrefab[0] == null ||
            route == null || route.pointCount < 2 || overlay == null || !overlay.IsConfigured)
        {
            Debug.LogWarning("Assign a monster prefab, a route with at least two points, and the battlefield overlay.", this);
            return null;
        }

        MonsterUnit monster = Instantiate(monsterPrefab[0], overlay.transform, false);
        monster.InitializeRoute(route, (nextLane - 1) * laneSpacing, overlay);
        nextLane = (nextLane + 1) % 3;
        return monster;
    }
}
