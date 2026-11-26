using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameManager : MonoBehaviour
{
    public enum BattleState { WaitingForWave, WaveInProgress, Victory, Defeat }

    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private GoldWallet wallet;
    [SerializeField, Min(1)] private int startingLives = 20;
    [SerializeField, Min(0.1f)] private float waveDuration = 50f;
    [SerializeField, Min(0f)] private float earlyStartWindow = 10f;
    [SerializeField, Min(0f)] private float earlyStartGoldPerSecond = 1f;

    private readonly HashSet<MonsterUnit> waveMonsters = new();
    private double nextWaveAt;
    private int spawningWaves;

    public int CurrentWave { get; private set; }
    public int TotalWaves => waveSpawner != null ? waveSpawner.TotalWaves : 0;
    public int Lives { get; private set; }
    public BattleState State { get; private set; }
    public bool IsFinished => State == BattleState.Victory || State == BattleState.Defeat;
    public bool HasNextWave => !IsFinished && CurrentWave < TotalWaves;
    public float EarlyStartWindow => Mathf.Clamp(earlyStartWindow, 0f, waveDuration);
    public float SecondsUntilNextWave => HasNextWave && CurrentWave > 0
        ? (float)Math.Max(0, nextWaveAt - Time.timeAsDouble) : 0f;
    public bool CanStartWave => HasNextWave &&
        (CurrentWave == 0 || (EarlyStartWindow > 0f && SecondsUntilNextWave <= EarlyStartWindow));

    public event Action StateChanged;

    private void Awake() => Lives = Mathf.Max(1, startingLives);

    private void Update()
    {
        if (HasNextWave && CurrentWave > 0 && Time.timeAsDouble >= nextWaveAt)
            BeginWave(0);
    }

    public void StartNextWave()
    {
        if (!CanStartWave) return;
        int bonus = CurrentWave == 0 ? 0
            : Mathf.FloorToInt(SecondsUntilNextWave * Mathf.Max(0f, earlyStartGoldPerSecond));
        BeginWave(bonus);
    }

    private void BeginWave(int bonus)
    {
        if (!waveSpawner.CanSpawnWave(CurrentWave))
        {
            // A bad schedule must not advance the counter or trigger victory.
            nextWaveAt = double.PositiveInfinity;
            Debug.LogError($"[GameManager] Wave {CurrentWave + 1} has an invalid spawn schedule.", this);
            return;
        }

        int waveIndex = CurrentWave++;
        double startedAt = Time.timeAsDouble;
        nextWaveAt = startedAt + Mathf.Max(0.1f, waveDuration);
        spawningWaves++;
        State = BattleState.WaveInProgress;
        if (bonus > 0) wallet.Add(bonus);
        StateChanged?.Invoke();
        StartCoroutine(RunWave(waveIndex));
    }

    private IEnumerator RunWave(int index)
    {
        yield return waveSpawner.SpawnWave(index, TrackMonster, () => IsFinished);
        spawningWaves--;
        TryCompleteStage();
    }

    private void TrackMonster(MonsterUnit monster)
    {
        waveMonsters.Add(monster);
        monster.Exited += OnMonsterExited;
    }

    private void OnMonsterExited(MonsterUnit monster, MonsterUnit.ExitReason reason)
    {
        monster.Exited -= OnMonsterExited;
        waveMonsters.Remove(monster);
        if (IsFinished) return;

        if (reason == MonsterUnit.ExitReason.Defeated) wallet.Add(monster.Reward);
        if (reason == MonsterUnit.ExitReason.ReachedEnd)
        {
            Lives--;
            if (Lives == 0)
            {
                SetState(BattleState.Defeat);
                return;
            }
            StateChanged?.Invoke();
        }

        TryCompleteStage();
    }

    private void TryCompleteStage()
    {
        if (!IsFinished && CurrentWave > 0 && CurrentWave == TotalWaves &&
            spawningWaves == 0 && waveMonsters.Count == 0 && Lives > 0)
            SetState(BattleState.Victory);
    }

    private void SetState(BattleState state)
    {
        State = state;
        StateChanged?.Invoke();
    }

    public bool TryPurchaseTower(GameObject prefab)
    {
        TowerData data = ReadTowerData(prefab);
        return !IsFinished && data != null && wallet != null && wallet.TrySpend(data.BuildCost);
    }

    public bool TrySellTower(GameObject tower)
    {
        if (IsFinished || tower == null || tower.scene != gameObject.scene || wallet == null)
            return false;

        TowerData data = ReadTowerData(tower);
        if (data == null) return false;
        wallet.Add(data.SellPrice);
        return true;
    }

    private static TowerData ReadTowerData(GameObject tower) =>
        tower != null ? tower.GetComponent<ITowerDataProvider>()?.Data : null;

    internal static GameManager FindForScene(Scene scene)
    {
        foreach (GameManager manager in FindObjectsByType<GameManager>(FindObjectsSortMode.None))
        {
            if (manager.gameObject.scene == scene)
                return manager;
        }
        return null;
    }

    private void OnDestroy()
    {
        foreach (MonsterUnit monster in waveMonsters)
        {
            if (monster != null)
                monster.Exited -= OnMonsterExited;
        }
    }
}
