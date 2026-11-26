using System;
using UnityEngine;

public sealed class GoldWallet : MonoBehaviour
{
    [SerializeField, Min(0)] private int startingGold = 300;

    public int Balance { get; private set; }
    public event Action<int, int> BalanceChanged;

    private void Awake() => Balance = Mathf.Max(0, startingGold);

    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Balance) return false;
        ChangeBalance(Balance - amount);
        return true;
    }

    public void Add(int amount)
    {
        if (amount > 0)
            ChangeBalance((int)Math.Min(int.MaxValue, (long)Balance + amount));
    }

    private void ChangeBalance(int balance)
    {
        int delta = balance - Balance;
        if (delta == 0) return;
        Balance = balance;
        BalanceChanged?.Invoke(Balance, delta);
    }
}
