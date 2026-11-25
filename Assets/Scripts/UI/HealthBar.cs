using UnityEngine;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Transform fill;

    private float maxWidth;

    private void Start()
    {
        maxWidth = fill.localScale.x;
    }

    public void SetHealth(float currentHealth, float maxHealth)
    {
        float healthPercent = currentHealth / maxHealth;

        Vector3 scale = fill.localScale;
        scale.x = maxWidth * healthPercent;
        fill.localScale = scale;

        Vector3 position = fill.localPosition;
        position.x = (maxWidth - scale.x) / 2f;
        fill.localPosition = position;
    }
}
