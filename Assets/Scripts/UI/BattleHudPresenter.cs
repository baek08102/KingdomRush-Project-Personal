using UnityEngine;

public sealed class BattleHudPresenter : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GoldWallet wallet;
    [SerializeField] private BattleHudView view;

    private bool started;

    private void OnEnable()
    {
        gameManager.StateChanged += OnStateChanged;
        wallet.BalanceChanged += OnBalanceChanged;

        if (started)
            Refresh();
    }

    private void Start()
    {
        started = true;
        Refresh();
    }

    private void OnDisable()
    {
        gameManager.StateChanged -= OnStateChanged;
        wallet.BalanceChanged -= OnBalanceChanged;
    }

    private void Refresh()
    {
        OnBalanceChanged(wallet.Balance, 0);
        OnStateChanged();
    }

    private void OnStateChanged()
    {
        GameManager.BattleState state = gameManager.State;
        int wave = Mathf.Max(1, gameManager.CurrentWave);
        string waveText = state switch
        {
            GameManager.BattleState.Victory => "VICTORY",
            GameManager.BattleState.Defeat => "DEFEAT",
            _ => $"WAVE {wave}/{gameManager.TotalWaves}"
        };

        view.SetWaveText(waveText);
        view.SetLives(gameManager.Lives);
        view.SetResult(state == GameManager.BattleState.Victory, state == GameManager.BattleState.Defeat);
    }

    private void OnBalanceChanged(int balance, int delta) => view.SetGold(balance, delta);
}
