using UnityEngine;
using UnityEngine.Serialization;

public sealed class GameAudioSettings : ScriptableObject
{
    [Header("Music")]
    [Tooltip("Shared by the lobby and stage selection scenes.")]
    [SerializeField] internal AudioClip menuMusic;
    [SerializeField] internal AudioClip battleMusic;
    [SerializeField, Range(0f, 1f)] internal float musicVolume = 0.55f;

    [Header("Battle Sound Effects")]
    [FormerlySerializedAs("towerBuilt")]
    [SerializeField] private AudioClip towerBuildStart;
    [SerializeField] private AudioClip arrowLaunch;
    [SerializeField] private AudioClip magicLaunch;
    [SerializeField] private AudioClip bombLaunch;
    [SerializeField] private AudioClip bombImpact;
    [SerializeField] private AudioClip allyAttack;
    [SerializeField] private AudioClip allyDeath;
    [SerializeField] private AudioClip monsterDeath;
    [SerializeField] private AudioClip heroSelected;
    [SerializeField] private AudioClip heroMoveOrdered;
    [SerializeField] private AudioClip meteorCast;
    [SerializeField] private AudioClip reinforcementsCast;
    [SerializeField, Range(0f, 1f)] internal float battleSfxVolume = 0.7f;

    [Header("UI Sound Effects")]
    [SerializeField] internal AudioClip buttonHover;
    [SerializeField, Range(0f, 1f)] internal float uiSfxVolume = 0.45f;

    [Header("Scene Transition")]
    [SerializeField] internal AudioClip gateImpact;
    [SerializeField, Range(0f, 1f)] internal float transitionVolume = 0.7f;

    internal AudioClip GetBattleClip(BattleSound sound) => sound switch
    {
        BattleSound.TowerBuildStart => towerBuildStart,
        BattleSound.ArrowLaunch => arrowLaunch,
        BattleSound.MagicLaunch => magicLaunch,
        BattleSound.BombLaunch => bombLaunch,
        BattleSound.BombImpact => bombImpact,
        BattleSound.AllyAttack => allyAttack,
        BattleSound.AllyDeath => allyDeath,
        BattleSound.MonsterDeath => monsterDeath,
        BattleSound.HeroSelected => heroSelected,
        BattleSound.HeroMoveOrdered => heroMoveOrdered,
        BattleSound.MeteorCast => meteorCast,
        BattleSound.ReinforcementsCast => reinforcementsCast,
        _ => null,
    };
}
