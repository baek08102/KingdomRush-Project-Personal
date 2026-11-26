using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class SpellController : MonoBehaviour
{
    [Serializable]
    private struct Spell
    {
        [Min(1)] public int damage;
        [Min(0.01f)] public float radius;
        [Min(0f)] public float cooldown;
        public TowerDamageType damageType;
    }

    [SerializeField] private Spell[] spells;

    private readonly List<MonsterUnit> targets = new();
    private float[] readyTimes;

    private void Awake() => readyTimes = new float[spells?.Length ?? 0];

    public bool IsReady(int index) =>
        readyTimes != null && index >= 0 && index < readyTimes.Length &&
        CooldownRemaining(index) <= 0f;

    public float CooldownRemaining(int index) =>
        readyTimes != null && index >= 0 && index < readyTimes.Length
            ? Mathf.Max(0f, readyTimes[index] - Time.time) : 0f;

    public bool TryCast(int index, Vector2 position)
    {
        if (!IsReady(index)) return false;

        Spell spell = spells[index];
        if (spell.radius <= 0f || spell.damage <= 0) return false;

        float radiusSquared = spell.radius * spell.radius;
        targets.Clear();
        foreach (MonsterUnit monster in MonsterUnit.ActiveUnits)
        {
            if (monster != null && !monster.isDead && monster.gameObject.scene == gameObject.scene &&
                ((Vector2)monster.WorldPosition - position).sqrMagnitude <= radiusSquared)
                targets.Add(monster);
        }
        if (targets.Count == 0) return false;

        readyTimes[index] = Time.time + Mathf.Max(0f, spell.cooldown);
        foreach (MonsterUnit monster in targets)
        {
            if (monster != null && !monster.isDead)
                monster.OnDamage(spell.damage, spell.damageType);
        }
        targets.Clear();
        return true;
    }
}
