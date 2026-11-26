using System;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveSpawnTable", menuName = "Kingdom Rush/Wave Spawn Table")]
public sealed class WaveSpawnTable : ScriptableObject
{
    internal const int MaxPatterns = 5;

    [Serializable]
    internal struct MonsterEntry
    {
        public MonsterUnit prefab;
        [Min(1)] public int count;
    }

    [Serializable]
    internal struct Pattern
    {
        public MonsterEntry[] monsters;
    }

    [Serializable]
    internal struct Wave
    {
        [Tooltip("Add between one and five patterns. They run from top to bottom.")]
        public Pattern[] patterns;
    }

    [SerializeField] private Wave[] waves;

    public int WaveCount => waves?.Length ?? 0;

    internal bool TryGetWave(int index, out Wave wave)
    {
        wave = default;
        if (index < 0 || index >= WaveCount)
            return false;

        wave = waves[index];
        return wave.patterns != null && wave.patterns.Length >= 1 &&
            wave.patterns.Length <= MaxPatterns;
    }
}
