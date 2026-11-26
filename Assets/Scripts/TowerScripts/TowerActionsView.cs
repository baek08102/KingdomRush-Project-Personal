using UnityEngine;

public sealed class TowerActionsView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer upgradeButton;
    [SerializeField] private TextMesh upgradeLabel;
    [SerializeField] private BoxCollider2D upgradeHitbox;
    [SerializeField] private BoxCollider2D sellHitbox;
    [SerializeField] private BoxCollider2D rallyHitbox;

    internal SpriteRenderer UpgradeButton => upgradeButton;
    internal TextMesh UpgradeLabel => upgradeLabel;
    internal BoxCollider2D UpgradeHitbox => upgradeHitbox;
    internal BoxCollider2D SellHitbox => sellHitbox;
    internal BoxCollider2D RallyHitbox => rallyHitbox;

    private void Awake()
    {
        foreach (TextMesh label in GetComponentsInChildren<TextMesh>(true))
        {
            if (label.font != null)
                label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        }
    }
}
