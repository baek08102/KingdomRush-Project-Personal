using UnityEngine;
using UnityEngine.UI;

public sealed class WaveStartButton : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Button button;

    private Image countdown;
    private Texture2D ringTexture;
    private Sprite ringSprite;

    private void Awake() => CreateCountdown();

    private void OnEnable() => button.onClick.AddListener(gameManager.StartNextWave);

    private void OnDisable() => button.onClick.RemoveListener(gameManager.StartNextWave);

    private void LateUpdate()
    {
        bool available = gameManager.CanStartWave;
        if (button.gameObject.activeSelf != available)
            button.gameObject.SetActive(available);

        float window = gameManager.EarlyStartWindow;
        countdown.enabled = available && gameManager.CurrentWave > 0 && window > 0f;
        if (countdown.enabled)
            countdown.fillAmount = Mathf.Clamp01(gameManager.SecondsUntilNextWave / window);
    }

    private void CreateCountdown()
    {
        const int size = 96;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                float alpha = Mathf.Clamp01(Mathf.Min(radius - 40f, 47f - radius));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
            }
        }
        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ringTexture.wrapMode = TextureWrapMode.Clamp;
        ringTexture.SetPixels32(pixels);
        ringTexture.Apply(false, true);
        ringSprite = Sprite.Create(ringTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));

        var indicator = new GameObject("Next Wave Countdown", typeof(RectTransform), typeof(Image));
        countdown = indicator.GetComponent<Image>();
        RectTransform rect = countdown.rectTransform;
        rect.SetParent(button.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-7f, -7f);
        rect.offsetMax = new Vector2(7f, 7f);
        countdown.sprite = ringSprite;
        countdown.type = Image.Type.Filled;
        countdown.fillMethod = Image.FillMethod.Radial360;
        countdown.fillOrigin = (int)Image.Origin360.Top;
        countdown.fillClockwise = true;
        countdown.color = new Color(1f, 0.14f, 0.12f);
        countdown.raycastTarget = false;
        countdown.enabled = false;
    }

    private void OnDestroy()
    {
        if (countdown != null) Destroy(countdown.gameObject);
        Destroy(ringSprite);
        Destroy(ringTexture);
    }
}
