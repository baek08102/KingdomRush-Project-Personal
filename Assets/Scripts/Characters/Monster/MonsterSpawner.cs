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

        if (!TrySpawn(0, out _))
            Debug.LogWarning("Assign a monster prefab and a route with at least two points.", this);
    }

    public bool CanSpawn(int prefabIndex) =>
        CanSpawn(GetPrefab(prefabIndex));

    public bool CanSpawn(MonsterUnit prefab) =>
        isActiveAndEnabled && prefab != null && route != null && route.pointCount >= 2;

    public bool TrySpawn(int prefabIndex, out MonsterUnit monster) =>
        TrySpawn(GetPrefab(prefabIndex), out monster);

    public bool TrySpawn(MonsterUnit prefab, out MonsterUnit monster)
    {
        monster = null;
        if (!Application.isPlaying || !CanSpawn(prefab)) return false;

        monster = Instantiate(prefab, transform, false);
        if (!monster.gameObject.activeSelf)
            monster.gameObject.SetActive(true);
        monster.InitializeRoute(route, (nextLane - 1) * laneSpacing);
        nextLane = (nextLane + 1) % 3;
        return true;
    }

    private MonsterUnit GetPrefab(int index) =>
        monsterPrefab != null && index >= 0 && index < monsterPrefab.Length
            ? monsterPrefab[index] : null;
}
