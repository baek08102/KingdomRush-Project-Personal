using System;
using System.Collections;
using UnityEngine;

public sealed class WaveSpawner : MonoBehaviour
{
    private const float PatternGap = 1f;

    [SerializeField] private MonsterSpawner spawner;
    [SerializeField] private WaveSpawnTable spawnTable;
    [SerializeField, Min(0.01f)] private float monsterInterval = 0.3f;

    public int TotalWaves => spawnTable != null ? spawnTable.WaveCount : 0;

    public bool CanSpawnWave(int index) => TryGetSpawnableWave(index, out _);

    private bool TryGetSpawnableWave(int index, out WaveSpawnTable.Wave wave)
    {
        wave = default;
        if (spawner == null || spawnTable == null || !spawnTable.TryGetWave(index, out wave))
            return false;

        foreach (var pattern in wave.patterns)
        {
            if (pattern.monsters == null || pattern.monsters.Length == 0)
                return false;

            foreach (var entry in pattern.monsters)
            {
                if (entry.count < 1 || !spawner.CanSpawn(entry.prefab))
                    return false;
            }
        }
        return true;
    }

    public IEnumerator SpawnWave(int index, Action<MonsterUnit> onSpawn, Func<bool> shouldStop)
    {
        if (!TryGetSpawnableWave(index, out var wave))
            yield break;

        var patternWait = new WaitForSeconds(PatternGap);
        var monsterWait = new WaitForSeconds(Mathf.Max(0.01f, monsterInterval));
        for (int patternIndex = 0; patternIndex < wave.patterns.Length; patternIndex++)
        {
            if (patternIndex > 0)
                yield return patternWait;

            bool isFirstMonster = true;
            foreach (var entry in wave.patterns[patternIndex].monsters)
            {
                for (int i = 0; i < entry.count; i++)
                {
                    if (!isFirstMonster)
                        yield return monsterWait;
                    if (shouldStop()) yield break;

                    if (spawner.TrySpawn(entry.prefab, out MonsterUnit monster))
                        onSpawn(monster);
                    isFirstMonster = false;
                }
            }
        }
    }
}
