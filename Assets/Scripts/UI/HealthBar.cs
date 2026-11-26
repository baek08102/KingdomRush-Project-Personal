using UnityEngine;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Transform fill;

    private float maxWidth;

    public void SetHealth(float currentHealth, float maxHealth)
    {
        // 최초 호출 시 Fill의 원래 너비 저장
        if (maxWidth <= 0f)
        {
            maxWidth = fill.localScale.x;
        }

        Debug.Log($"[HPBar] Current: {currentHealth}, Max: {maxHealth}, Width: {maxWidth}");

        if (maxHealth <= 0)
        {
            Debug.LogWarning("MaxHealth is 0 or less!");
            return;
        }

        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);

        Vector3 scale = fill.localScale;
        scale.x = maxWidth * healthPercent;
        fill.localScale = scale;

        Vector3 position = fill.localPosition;
        position.x = (maxWidth - scale.x) / 2f;
        fill.localPosition = position;
    }
}