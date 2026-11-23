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
}
