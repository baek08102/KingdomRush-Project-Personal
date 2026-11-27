using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class SpellController : MonoBehaviour
{
    private const int Meteor = 0;
    private const int Reinforcements = 1;
    private const float GroundAspect = 0.65f;

    [Serializable]
    private struct Spell
    {
        [Min(1)] public int damage;
        [Min(0.01f)] public float radius;
        [Min(0f)] public float cooldown;
        public TowerDamageType damageType;
    }

    [SerializeField] private Spell[] spells;
    [SerializeField] private bool useTargetedSpells;
    [SerializeField] private Sprite meteorTarget;
    [SerializeField] private Sprite[] meteorFall;
    [SerializeField] private Sprite[] meteorImpact;
    [SerializeField, Min(0.01f)] private float meteorBlastRadius = 0.55f;
    [SerializeField, Min(0.01f)] private float meteorFallSpeed = 9f;
    [SerializeField, Min(0f)] private float meteorInterval = 0.14f;
    [SerializeField] private float markerRotationSpeed = 65f;
    [SerializeField] private GuardRallyRoad rallyRoad;
    [SerializeField] private GuardSoldier reinforcementPrefab;
    [SerializeField, Min(0.01f)] private float reinforcementLifetime = 30f;
    [SerializeField] private Sprite reinforcementArrow;
    [SerializeField] private Sprite invalidPlacement;
    [SerializeField, Min(0.01f)] private float reinforcementArrowScale = 0.12f;
    [SerializeField, Min(0.01f)] private float invalidPlacementScale = 0.38f;
    [SerializeField] private Vector2 firstSoldierOffset = new(-0.12f, 0.09f);
    [SerializeField] private Vector2 secondSoldierOffset = new(0.12f, -0.03f);

    private readonly List<MonsterUnit> targets = new();
    private float[] readyTimes;
    private Transform preview;
    private Transform spinningMarker;
    private SpriteRenderer firstPreview;
    private SpriteRenderer secondPreview;
    private SpriteRenderer placementMarker;
    private int previewSpell = -1;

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
        if (!useTargetedSpells)
        {
            if (spell.radius <= 0f || spell.damage <= 0 ||
                !ApplyAreaDamage(position, spell.radius, spell.damage, spell.damageType))
                return false;
        }
        else if (index == Meteor)
        {
            if (spell.radius <= 0f || meteorFall == null || meteorFall.Length == 0 ||
                meteorImpact == null || meteorImpact.Length == 0)
                return false;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spread = Mathf.Max(0f, spell.radius - meteorBlastRadius);
            for (int i = 0; i < 3; i++)
            {
                float direction = angle + i * Mathf.PI * 2f / 3f;
                Vector2 offset = new(Mathf.Cos(direction), Mathf.Sin(direction) * GroundAspect);
                StartCoroutine(DropMeteor(position + offset * spread, spell.damageType, i * meteorInterval));
            }
        }
        else if (index == Reinforcements && reinforcementPrefab != null &&
                 reinforcementPrefab.data != null && CanDeploy(position))
        {
            SpawnSoldier(position + firstSoldierOffset);
            SpawnSoldier(position + secondSoldierOffset);
        }
        else
        {
            return false;
        }

        readyTimes[index] = Time.time + Mathf.Max(0f, spell.cooldown);
        if (index == Meteor)
            GameAudio.PlayBattle(BattleSound.MeteorCast, position);
        else if (index == Reinforcements)
            GameAudio.PlayBattle(BattleSound.ReinforcementsCast, position);
        return true;
    }

    internal void UpdatePreview(int index, Vector2 position)
    {
        if (!useTargetedSpells) return;
        if (previewSpell != index || preview == null)
            BuildPreview(index);

        preview.position = position;
        preview.gameObject.SetActive(true);
        if (index == Meteor)
        {
            spinningMarker.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * markerRotationSpeed);
            return;
        }

        bool valid = CanDeploy(position);
        placementMarker.sprite = valid ? reinforcementArrow : invalidPlacement;
        placementMarker.transform.localPosition = valid ? new Vector3(-0.15f, -0.15f) : Vector3.zero;
        placementMarker.transform.localRotation = valid ? Quaternion.Euler(0f, 0f, -45f) : Quaternion.identity;
        placementMarker.transform.localScale = Vector3.one * (valid ? reinforcementArrowScale : invalidPlacementScale);
        firstPreview.color = secondPreview.color = valid
            ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 0.5f, 0.5f, 0.45f);
    }

    internal void HidePreview()
    {
        if (preview != null) preview.gameObject.SetActive(false);
    }

    private bool CanDeploy(Vector2 position) =>
        rallyRoad != null && rallyRoad.Contains(position) &&
        rallyRoad.Contains(position + firstSoldierOffset) &&
        rallyRoad.Contains(position + secondSoldierOffset);

    private void SpawnSoldier(Vector2 position)
    {
        GuardSoldier soldier = Instantiate(reinforcementPrefab, position, Quaternion.identity);
        if (soldier.gameObject.scene != gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(soldier.gameObject, gameObject.scene);
        soldier.InitializeReinforcement(position, Mathf.Max(0.01f, reinforcementLifetime));
    }

    private void BuildPreview(int index)
    {
        HidePreview();
        if (preview != null) Destroy(preview.gameObject);

        preview = new GameObject("Spell Target Preview").transform;
        preview.SetParent(transform, false);
        previewSpell = index;
        if (index == Meteor)
        {
            float diameter = spells[index].radius * 2f;
            preview.localScale = new Vector3(diameter, diameter * GroundAspect, 1f);
            spinningMarker = new GameObject("Marker Rotation").transform;
            spinningMarker.SetParent(preview, false);
            SpriteRenderer ring = CreateArt("Meteor Target", meteorTarget, spinningMarker, 20);
            if (meteorTarget != null)
            {
                // Compensate for transparent padding before rotating in the ground plane.
                Vector2 size = meteorTarget.rect.size / meteorTarget.pixelsPerUnit;
                ring.transform.localScale = new Vector3(1f / (size.x * 0.91f), 1f / (size.y * 0.60f), 1f);
            }
            return;
        }

        Sprite sprite = reinforcementPrefab != null &&
            reinforcementPrefab.TryGetComponent(out SpriteRenderer body) ? body.sprite : null;
        Vector3 scale = reinforcementPrefab != null ? reinforcementPrefab.transform.localScale : Vector3.one;
        firstPreview = CreateArt("First Soldier", sprite, preview, 21);
        firstPreview.transform.localPosition = firstSoldierOffset;
        firstPreview.transform.localScale = scale;
        secondPreview = CreateArt("Second Soldier", sprite, preview, 22);
        secondPreview.transform.localPosition = secondSoldierOffset;
        secondPreview.transform.localScale = scale;
        placementMarker = CreateArt("Placement Arrow", reinforcementArrow, preview, 23);
    }

    private IEnumerator DropMeteor(Vector2 impact, TowerDamageType damageType, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector2 fallOffset = new(1.15f, 2.8f);
        Vector2 start = impact + fallOffset;
        float duration = fallOffset.magnitude / Mathf.Max(0.01f, meteorFallSpeed);
        SpriteRenderer art = CreateArt("Meteor", meteorFall[0], transform, 25);
        art.transform.rotation = Quaternion.FromToRotation(Vector3.up, fallOffset);
        art.transform.localScale = Vector3.one * 0.22f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            art.transform.position = Vector2.Lerp(start, impact, elapsed / duration);
            art.sprite = meteorFall[Mathf.FloorToInt(elapsed * 15f) % meteorFall.Length];
            yield return null;
        }

        art.transform.position = impact;
        ApplyAreaDamage(impact, meteorBlastRadius, Random.Range(30, 61), damageType, GroundAspect);
        art.transform.rotation = Quaternion.identity;
        Sprite reference = meteorImpact[Mathf.Min(1, meteorImpact.Length - 1)];
        art.transform.localScale = Vector3.one * (meteorBlastRadius * 2f / reference.bounds.size.x);
        var frameDuration = new WaitForSeconds(1f / 15f);
        foreach (Sprite frame in meteorImpact)
        {
            art.sprite = frame;
            yield return frameDuration;
        }
        Destroy(art.gameObject);
    }

    private bool ApplyAreaDamage(Vector2 position, float radius, int damage, TowerDamageType damageType,
        float groundAspect = 1f)
    {
        float radiusSquared = radius * radius;
        targets.Clear();
        foreach (MonsterUnit monster in MonsterUnit.ActiveUnits)
        {
            if (monster == null || monster.isDead || monster.gameObject.scene != gameObject.scene)
                continue;

            Vector2 delta = (Vector2)monster.WorldPosition - position;
            delta.y /= groundAspect;
            if (delta.sqrMagnitude <= radiusSquared)
                targets.Add(monster);
        }

        bool hit = targets.Count > 0;
        foreach (MonsterUnit monster in targets)
        {
            if (monster != null && !monster.isDead)
                monster.OnDamage(damage, damageType);
        }
        targets.Clear();
        return hit;
    }

    private static SpriteRenderer CreateArt(string name, Sprite sprite, Transform parent, int order)
    {
        var art = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        art.transform.SetParent(parent, false);
        art.sprite = sprite;
        art.sortingLayerName = "TowerUI";
        art.sortingOrder = order;
        return art;
    }
}
