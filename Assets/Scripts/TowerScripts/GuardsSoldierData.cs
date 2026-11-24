using System;
using UnityEngine;
using UnityEngine.Serialization;

public enum SoldierArmorLevel
{
    None,
    Low,
    Medium
}

[CreateAssetMenu(fileName = "NewGuardsSoldierData", menuName = "Kingdom Rush/Guards Soldier Data")]
public class GuardsSoldierData : ScriptableObject
{
    [Serializable]
    public class LevelStats
    {
        public int cost;
        [FormerlySerializedAs("baseHealth")]
        public int health;
        public int minDamage;
        public int maxDamage;
        [FormerlySerializedAs("baseArmor")]
        public SoldierArmorLevel armor;
    }

    [Header("Militia 능력치")]
    public LevelStats militia = new LevelStats
    {
        cost = 70, health = 50,
        minDamage = 1, maxDamage = 3,
        armor = SoldierArmorLevel.None
    };

    [Header("충원 시간")]
    [Min(0.1f)] public float respawnSeconds = 10f;

    [Header("전투 데이터")]
    [Range(1, 6)] public int soldierCount = 3;
    [Min(0.01f)] public float attackInterval = 1f;
    [Min(0f)] public float meleeRange = 25f;
    [Min(0f)] public float detectionRange = 180f;
    [Min(0f)] public float moveSpeed = 120f;

}
