using UnityEngine;

[CreateAssetMenu(fileName = "monsterData", menuName = "ScriptableObjects/MonsterData")]
public class MonsterData : ScriptableObject
{
    public int health;
    public int atkMin;
    public int atkMax;
    public int physicalDefense;
    public int magicDefense;
    public float moveSpeed;
    public float atkSpeed;
    public int reward;

    [Header("공중 전투")]
    [Tooltip("이 몬스터가 공중 유닛인지 지정합니다.")]
    public bool isFlying;
    [Tooltip("이 아군 유닛이 공중 몬스터를 공격하고 저지할 수 있는지 지정합니다.")]
    public bool canAttackFlying = false;

    [Header("아군 병사 비전투 회복")]
    public bool recoverHealthOutOfCombat = true;
    [Min(0f)] public float recoveryDelay = 5f;
    [Min(1)] public int recoveryAmount = 5;
    [Min(0.01f)] public float recoveryInterval = 1f;
}
