public interface ITowerDataProvider
{
    TowerData Data { get; }
    int Level { get; }
    bool CanUpgrade { get; }
    void Upgrade();
}
