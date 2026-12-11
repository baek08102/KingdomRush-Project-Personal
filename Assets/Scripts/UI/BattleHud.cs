using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BattleHud : MonoBehaviour
{
    private const float SpellReadyFlashDuration = 0.25f;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private SpellController spells;
    [SerializeField] private Button firstSpell;
    [SerializeField] private Button secondSpell;
    [SerializeField] private Camera battleCamera;

    private static BattleHud targetingHud;
    private static int lastTargetingFrame = -1;
    private int selectedSpell = -1;
    private Sprite firstNormalSprite;
    private Sprite secondNormalSprite;
    private bool firstCoolingDown;
    private bool secondCoolingDown;
    private float firstReadyFlashEnd;
    private float secondReadyFlashEnd;
    private readonly List<RaycastResult> pointerHits = new();
    private bool worldPress;

    internal static bool BlocksWorldInput => targetingHud != null || lastTargetingFrame == Time.frameCount;

    private void Awake()
    {
        firstNormalSprite = firstSpell.image != null ? firstSpell.image.sprite : null;
        secondNormalSprite = secondSpell.image != null ? secondSpell.image.sprite : null;
    }

    private void OnEnable()
    {
        gameManager.StateChanged += OnBattleStateChanged;
        firstSpell.onClick.AddListener(SelectFirstSpell);
        secondSpell.onClick.AddListener(SelectSecondSpell);
    }

    private void OnDisable()
    {
        firstCoolingDown = secondCoolingDown = false;
        firstReadyFlashEnd = secondReadyFlashEnd = 0f;
        if (targetingHud == this) ClearTargeting();
        else RefreshSpellSprites();
        gameManager.StateChanged -= OnBattleStateChanged;
        if (firstSpell != null) firstSpell.onClick.RemoveListener(SelectFirstSpell);
        if (secondSpell != null) secondSpell.onClick.RemoveListener(SelectSecondSpell);
    }

    private void Update()
    {
        UpdateSpellButton(0, firstSpell, ref firstCoolingDown, ref firstReadyFlashEnd);
        UpdateSpellButton(1, secondSpell, ref secondCoolingDown, ref secondReadyFlashEnd);
        RefreshSpellSprites();
        if (selectedSpell < 0 || lastTargetingFrame == Time.frameCount) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            ClearTargeting();
            return;
        }

        Vector2 pointer = mouse.position.ReadValue();
        bool overUi = IsOverUi(pointer);
        if (mouse.leftButton.wasPressedThisFrame) worldPress = !overUi;
        bool cast = mouse.leftButton.wasReleasedThisFrame && worldPress;
        if (mouse.leftButton.wasReleasedThisFrame) worldPress = false;
        Ray ray = battleCamera.ScreenPointToRay(pointer);
        if (overUi || !new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance))
        {
            spells.HidePreview();
            return;
        }

        Vector2 position = ray.GetPoint(distance);
        spells.UpdatePreview(selectedSpell, position);
        if (cast && spells.TryCast(selectedSpell, position))
            ClearTargeting();
    }

    private bool IsOverUi(Vector2 position)
    {
        EventSystem events = EventSystem.current;
        if (events == null) return false;

        events.RaycastAll(new PointerEventData(events) { position = position }, pointerHits);
        foreach (RaycastResult hit in pointerHits)
        {
            if (hit.module is GraphicRaycaster)
                return true;
        }
        return false;
    }

    private void OnBattleStateChanged()
    {
        if (gameManager.IsFinished && targetingHud == this)
            ClearTargeting();
    }

    private void SelectFirstSpell() => SelectSpell(0);
    private void SelectSecondSpell() => SelectSpell(1);

    private void SelectSpell(int index)
    {
        if (gameManager.IsFinished || GuardTower.BlocksWorldBuildInput || !spells.IsReady(index)) return;
        if (selectedSpell == index)
        {
            ClearTargeting();
            return;
        }
        if (targetingHud != null && targetingHud != this)
            targetingHud.ClearTargeting();
        targetingHud = this;
        selectedSpell = index;
        worldPress = false;
        lastTargetingFrame = Time.frameCount;
        RefreshSpellSelection();
    }

    private void ClearTargeting()
    {
        selectedSpell = -1;
        worldPress = false;
        targetingHud = null;
        lastTargetingFrame = Time.frameCount;
        if (spells != null) spells.HidePreview();
        RefreshSpellSelection();
    }

    private void RefreshSpellSelection()
    {
        RefreshSpellSprites();

        EventSystem events = EventSystem.current;
        if (events == null) return;

        GameObject focused = events.currentSelectedGameObject;
        if (focused != null && ((firstSpell != null && focused == firstSpell.gameObject) ||
                                (secondSpell != null && focused == secondSpell.gameObject)))
            events.SetSelectedGameObject(null);
    }

    private void UpdateSpellButton(int index, Button button, ref bool wasCoolingDown, ref float flashEnd)
    {
        bool ready = !gameManager.IsFinished && spells.IsReady(index);
        bool coolingDown = spells.CooldownRemaining(index) > 0f;
        if (!ready)
            flashEnd = 0f;
        else if (wasCoolingDown && !coolingDown)
            flashEnd = Time.unscaledTime + SpellReadyFlashDuration;

        wasCoolingDown = coolingDown;
        button.interactable = ready;
    }

    private void RefreshSpellSprites()
    {
        SetSpellSprite(firstSpell, firstNormalSprite, selectedSpell == 0 || Time.unscaledTime < firstReadyFlashEnd);
        SetSpellSprite(secondSpell, secondNormalSprite, selectedSpell == 1 || Time.unscaledTime < secondReadyFlashEnd);
    }

    private static void SetSpellSprite(Button button, Sprite normal, bool highlight)
    {
        if (button != null && button.image != null)
            button.image.sprite = highlight ? button.spriteState.highlightedSprite ?? normal : normal;
    }
}
