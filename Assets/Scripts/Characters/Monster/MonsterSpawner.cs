using Dreamteck.Splines;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private MonsterUnit[] monsterPrefab;
    [SerializeField] private SplineComputer route;
    [SerializeField, Min(0f)] private float laneSpacing = 0.28f;

    private int nextLane;

    [ContextMenu("Spawn")]
    public MonsterUnit Spawn()
    {
        if (monsterPrefab == null || route == null)
        {
            return null;
        }

        MonsterUnit monster = Instantiate(monsterPrefab[0]);
        monster.InitializeRoute(route, (nextLane - 1) * laneSpacing);
        nextLane = (nextLane + 1) % 3;
        return monster;
    }
}
