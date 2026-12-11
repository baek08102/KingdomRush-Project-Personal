using UnityEngine;

// 타워 종류별로 공유할 '기본 능력치' 데이터.
// Assets > Create > Kingdom Rush > Tower Data에서 에셋을 만든다.
[CreateAssetMenu(fileName = "NewTowerData", menuName = "Kingdom Rush/Tower Data")]
public class TowerData : ScriptableObject
{
    [System.Serializable]
    public struct LevelStats
    {
        [Min(0), Tooltip("이 레벨로 올릴 때 필요한 골드")] public int buildCost;
        [Min(0)] public int sellPrice;
        [Min(0)] public int minDamage;
        [Min(0)] public int maxDamage;
        [Min(0.01f)] public float attackInterval;
        [Min(0f)] public float attackRange;
    }

    [Header("타워 정보")]
    public TowerType towerType;
    [SerializeField, Min(0)] private int buildCost;
    [SerializeField, Min(0), Tooltip("Lv.1 타워를 판매할 때 받는 골드")] private int sellPrice;

    public int BuildCost => buildCost;
    public int SellPrice => sellPrice;

    [Header("기본 공격 능력치")]
    [Min(0)] public int minDamage;
    [Min(0)] public int maxDamage;
    [Min(0.01f)] public float attackInterval = 1f;
    [Tooltip("월드 단위의 공격 반지름")]
    [Min(0f)] public float attackRange = 2.037037f;

    [Header("타워 업그레이드")]
    public LevelStats level2;
    public LevelStats level3;

    internal LevelStats GetLevelStats(int level) => level switch
    {
        3 => level3,
        2 => level2,
        _ => new LevelStats
        {
            buildCost = buildCost,
            sellPrice = sellPrice,
            minDamage = minDamage,
            maxDamage = maxDamage,
            attackInterval = attackInterval,
            attackRange = attackRange
        }
    };

    [Header("투사체")]
    public TowerBulletFactory bulletFactory;
    [Tooltip("초당 이동하는 월드 거리")]
    [Min(0.01f)] public float bulletSpeed = 7f;
    [Tooltip("월드 단위의 폭발 반지름. 0이면 단일 대상만 공격합니다.")]
    [Min(0f)] public float blastRadius;

    [Header("공격 속성")]
    public TowerDamageType damageType = TowerDamageType.Physical;

    // 실제 공중 몬스터 판정은 몬스터 시스템과 연결할 때 사용한다.
    public bool canAttackFlying = true;
}
