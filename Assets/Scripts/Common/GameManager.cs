using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public sealed class GameManager : MonoBehaviour
{
    public enum BattleState { WaitingForWave, WaveInProgress, Victory, Defeat }

    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private GoldWallet wallet;
    internal GoldWallet Wallet => wallet;
    [SerializeField, Min(1)] private int startingLives = 20;
    [SerializeField, Min(0.1f)] private float waveDuration = 50f;
    [SerializeField, Min(0f)] private float earlyStartWindow = 10f;
    [SerializeField, Min(0f)] private float earlyStartGoldPerSecond = 1f;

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

    private void OnEnable()
    {
        MonsterUnit.Died += OnMonsterDied;
        MonsterUnit.ReachedEnd += OnMonsterReachedEnd;
    }

    private void OnDisable()
    {
        MonsterUnit.Died -= OnMonsterDied;
        MonsterUnit.ReachedEnd -= OnMonsterReachedEnd;
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (TryDebugFinishBattle())
            return;
#endif

        if (HasNextWave && CurrentWave > 0 && Time.timeAsDouble >= nextWaveAt)
            BeginWave(0);

        TryCompleteStage();
    }

#if UNITY_EDITOR
    private bool TryDebugFinishBattle()
    {
        Keyboard keyboard = Keyboard.current;
        if (IsFinished || keyboard == null)
            return false;

        if (keyboard.f9Key.wasPressedThisFrame)
        {
            SetState(BattleState.Victory);
            return true;
        }

        if (!keyboard.f10Key.wasPressedThisFrame)
            return false;

        Lives = 0;
        SetState(BattleState.Defeat);
        return true;
    }
#endif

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
        yield return waveSpawner.SpawnWave(index, () => IsFinished);
        spawningWaves--;
    }

    private void OnMonsterDied(Scene scene, int reward)
    {
        if (scene == gameObject.scene && !IsFinished)
            wallet.Add(reward);
    }

    private void OnMonsterReachedEnd(Scene scene)
    {
        if (scene != gameObject.scene || IsFinished) return;

        Lives--;
        if (Lives == 0)
            SetState(BattleState.Defeat);
        else
            StateChanged?.Invoke();
    }

    private void TryCompleteStage()
    {
        if (!IsFinished && CurrentWave > 0 && CurrentWave == TotalWaves &&
            spawningWaves == 0 && Lives > 0 && MonsterUnit.CountLivingInScene(gameObject.scene) == 0)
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

    public bool TryUpgradeTower(GameObject tower)
    {
        ITowerDataProvider provider = GetTowerForTrade(tower);
        if (provider?.Data == null || !provider.CanUpgrade)
            return false;

        int cost = provider.Data.GetLevelStats(provider.Level + 1).buildCost;
        if (!wallet.TrySpend(cost))
            return false;

        provider.Upgrade();
        return true;
    }

    public bool TrySellTower(GameObject tower)
    {
        ITowerDataProvider provider = GetTowerForTrade(tower);
        if (provider?.Data == null)
            return false;

        wallet.Add(provider.Data.GetLevelStats(provider.Level).sellPrice);
        return true;
    }

    private ITowerDataProvider GetTowerForTrade(GameObject tower) =>
        !IsFinished && wallet != null && tower != null && tower.scene == gameObject.scene
            ? tower.GetComponent<ITowerDataProvider>() : null;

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
}
