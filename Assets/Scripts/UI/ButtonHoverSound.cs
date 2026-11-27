using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class ButtonHoverSound : MonoBehaviour, IPointerEnterHandler
{
    private Button button;

    private void Awake() => button = GetComponent<Button>();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.isActiveAndEnabled && button.IsInteractable())
            GameAudio.PlayHover();
    }
}
