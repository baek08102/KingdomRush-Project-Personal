using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BattleHud : MonoBehaviour
{
    private const float SpellReadyFlashDuration = 0.25f;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private GoldWallet wallet;
    [SerializeField] private SpellController spells;
    [SerializeField] private TMP_Text waveLabel;
    [SerializeField] private TMP_Text livesLabel;
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private Button firstSpell;
    [SerializeField] private Button secondSpell;
    [SerializeField] private Camera battleCamera;
    [SerializeField] private Transform victoryWindow;
    [SerializeField] private Transform defeatWindow;

    private static BattleHud targetingHud;
    private static int lastTargetingFrame = -1;
    private int selectedSpell = -1;
    private Color goldColor;
    private float goldFlashEnd;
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
        goldColor = goldLabel.color;
        firstNormalSprite = firstSpell.image != null ? firstSpell.image.sprite : null;
        secondNormalSprite = secondSpell.image != null ? secondSpell.image.sprite : null;
    }

    private void OnEnable()
    {
        wallet.BalanceChanged += ShowGold;
        gameManager.StateChanged += ShowBattleState;
        firstSpell.onClick.AddListener(SelectFirstSpell);
        secondSpell.onClick.AddListener(SelectSecondSpell);
    }

    private void Start()
    {
        ShowGold(wallet.Balance, 0);
        ShowBattleState();
    }

    private void OnDisable()
    {
        firstCoolingDown = secondCoolingDown = false;
        firstReadyFlashEnd = secondReadyFlashEnd = 0f;
        if (targetingHud == this) ClearTargeting();
        else RefreshSpellSprites();
        wallet.BalanceChanged -= ShowGold;
        gameManager.StateChanged -= ShowBattleState;
        if (firstSpell != null) firstSpell.onClick.RemoveListener(SelectFirstSpell);
        if (secondSpell != null) secondSpell.onClick.RemoveListener(SelectSecondSpell);
    }

    private void Update()
    {
        if (goldFlashEnd > 0f && Time.unscaledTime >= goldFlashEnd)
        {
            goldLabel.color = goldColor;
            goldFlashEnd = 0f;
        }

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

    private void ShowBattleState()
    {
        int wave = Mathf.Max(1, gameManager.CurrentWave);
        GameManager.BattleState state = gameManager.State;
        waveLabel.text = state switch
        {
            GameManager.BattleState.Victory => "VICTORY",
            GameManager.BattleState.Defeat => "DEFEAT",
            _ => $"WAVE {wave}/{gameManager.TotalWaves}"
        };
        livesLabel.SetText("{0}", gameManager.Lives);
        if (victoryWindow != null) victoryWindow.gameObject.SetActive(state == GameManager.BattleState.Victory);
        if (defeatWindow != null) defeatWindow.gameObject.SetActive(state == GameManager.BattleState.Defeat);
        if (gameManager.IsFinished && targetingHud == this)
            ClearTargeting();
    }

    private void ShowGold(int balance, int delta)
    {
        goldLabel.text = balance.ToString();
        if (delta == 0) return;
        goldLabel.color = delta > 0 ? new Color(0.65f, 1f, 0.47f) : new Color(1f, 0.68f, 0.42f);
        goldFlashEnd = Time.unscaledTime + 0.45f;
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
