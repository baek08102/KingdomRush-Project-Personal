using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BattleHud : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GoldWallet wallet;
    [SerializeField] private SpellController spells;
    [SerializeField] private TMP_Text waveLabel;
    [SerializeField] private TMP_Text livesLabel;
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private Button firstSpell;
    [SerializeField] private Button secondSpell;
    [SerializeField] private Camera battleCamera;

    private static BattleHud targetingHud;
    private static int lastTargetingFrame = -1;
    private int selectedSpell = -1;
    private Color goldColor;
    private float goldFlashEnd;
    private TMP_Text firstCooldown;
    private TMP_Text secondCooldown;

    internal static bool BlocksWorldInput => targetingHud != null || lastTargetingFrame == Time.frameCount;

    private void Awake()
    {
        goldColor = goldLabel.color;
        firstCooldown = CreateCooldownLabel(firstSpell);
        secondCooldown = CreateCooldownLabel(secondSpell);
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
        if (targetingHud == this) ClearTargeting();
        wallet.BalanceChanged -= ShowGold;
        gameManager.StateChanged -= ShowBattleState;
        firstSpell.onClick.RemoveListener(SelectFirstSpell);
        secondSpell.onClick.RemoveListener(SelectSecondSpell);
    }

    private void Update()
    {
        if (goldFlashEnd > 0f && Time.unscaledTime >= goldFlashEnd)
        {
            goldLabel.color = goldColor;
            goldFlashEnd = 0f;
        }

        ShowCooldown(0, firstSpell, firstCooldown);
        ShowCooldown(1, secondSpell, secondCooldown);
        if (selectedSpell < 0 || lastTargetingFrame == Time.frameCount) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            ClearTargeting();
            return;
        }

        if (!mouse.leftButton.wasReleasedThisFrame ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            return;

        Ray ray = battleCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance) &&
            spells.TryCast(selectedSpell, ray.GetPoint(distance)))
            ClearTargeting();
    }

    private void ShowBattleState()
    {
        int wave = Mathf.Max(1, gameManager.CurrentWave);
        waveLabel.text = gameManager.State switch
        {
            GameManager.BattleState.Victory => "VICTORY",
            GameManager.BattleState.Defeat => "DEFEAT",
            _ => $"WAVE {wave}/{gameManager.TotalWaves}"
        };
        livesLabel.SetText("{0}", gameManager.Lives);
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
        if (gameManager.IsFinished || !spells.IsReady(index)) return;
        if (selectedSpell == index)
        {
            ClearTargeting();
            return;
        }
        targetingHud = this;
        selectedSpell = index;
        lastTargetingFrame = Time.frameCount;
    }

    private void ClearTargeting()
    {
        selectedSpell = -1;
        targetingHud = null;
        lastTargetingFrame = Time.frameCount;
    }

    private void ShowCooldown(int index, Button button, TMP_Text label)
    {
        button.interactable = !gameManager.IsFinished && spells.IsReady(index);
        int seconds = Mathf.CeilToInt(spells.CooldownRemaining(index));
        bool visible = seconds > 0 || selectedSpell == index;
        label.enabled = visible;
        if (!visible) return;
        if (seconds > 0) label.SetText("{0}", seconds);
        else label.text = "AIM";
    }

    private TMP_Text CreateCooldownLabel(Button button)
    {
        var label = new GameObject("Skill Status", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        RectTransform rect = label.rectTransform;
        rect.SetParent(button.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        label.font = waveLabel.font;
        label.fontSize = 28f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.enabled = false;
        return label;
    }
}
