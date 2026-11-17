using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Memutar efek suara hover (AudioManager.PlayHoverSFX) saat kursor mouse menyentuh tombol.
/// </summary>
public class ButtonHoverSound : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHoverSFX();
        }
    }
}
