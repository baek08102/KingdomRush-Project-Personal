using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class HeroMoveInput : MonoBehaviour
{
    [SerializeField] private HeroUnit hero;
    [SerializeField] private SpriteRenderer heroSprite;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private GameManager gameManager;

    private bool selected;
    private Color unselectedColor;

    private void Awake()
    {
        unselectedColor = heroSprite.color;
    }

    private void LateUpdate()
    {
        if (hero.isDead || gameManager.IsFinished)
        {
            if (selected) SetSelected(false);
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || Time.timeScale <= 0f || BattleHud.BlocksWorldInput ||
            GuardTower.BlocksWorldBuildInput || TowerActionMenu.BlocksBuildInput)
            return;

        bool selectPressed = mouse.leftButton.wasPressedThisFrame;
        bool movePressed = selected && mouse.rightButton.wasPressedThisFrame;
        if ((!selectPressed && !movePressed) ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            return;

        Ray ray = worldCamera.ScreenPointToRay(mouse.position.ReadValue());
        Plane plane = new Plane(Vector3.forward, hero.WorldPosition);
        if (!plane.Raycast(ray, out float distance)) return;

        Vector3 point = ray.GetPoint(distance);
        if (selectPressed)
        {
            Bounds bounds = heroSprite.bounds;
            point.z = bounds.center.z;
            SetSelected(bounds.Contains(point));
            if (selected)
                GameAudio.PlayBattle(BattleSound.HeroSelected, hero.WorldPosition);
        }
        else if (hero.TryMoveTo(point))
        {
            GameAudio.PlayBattle(BattleSound.HeroMoveOrdered, hero.WorldPosition);
        }
    }

    private void OnDisable()
    {
        if (selected) SetSelected(false);
    }

    private void SetSelected(bool value)
    {
        selected = value;
        heroSprite.color = selected ? unselectedColor * new Color(0.68f, 1f, 0.78f, 1f) : unselectedColor;
    }
}
