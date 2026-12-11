using UnityEngine;

public sealed class UnitHitFlash : MonoBehaviour
{
    private const float FlashDuration = 0.1f;
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

    [SerializeField] private SpriteRenderer body;

    private MaterialPropertyBlock properties;
    private float flashEndsAt;

    private void Awake() => properties = new MaterialPropertyBlock();

    internal void Play()
    {
        if (!isActiveAndEnabled || body == null)
            return;

        flashEndsAt = Time.time + FlashDuration;
        SetFlash(1f);
    }

    private void Update()
    {
        if (flashEndsAt <= 0f)
            return;

        float flash = Mathf.Clamp01((flashEndsAt - Time.time) / FlashDuration);
        SetFlash(flash);
        if (flash <= 0f)
            flashEndsAt = 0f;
    }

    private void OnDisable()
    {
        if (flashEndsAt <= 0f)
            return;

        flashEndsAt = 0f;
        SetFlash(0f);
    }

    private void SetFlash(float amount)
    {
        body.GetPropertyBlock(properties);
        properties.SetFloat(HitFlashId, amount);
        body.SetPropertyBlock(properties);
    }
}
