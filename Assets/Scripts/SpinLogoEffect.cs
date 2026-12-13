using UnityEngine;

/// <summary>
/// Memutar logo secara halus pada sumbunya tanpa gerakan naik-turun.
/// </summary>
public class SpinLogoEffect : MonoBehaviour
{
    [SerializeField] private Vector3 spinAxis = new Vector3(0f, 1f, 0f);
    [SerializeField] private float spinSpeed = 55f;

    private void Update()
    {
        transform.Rotate(spinAxis, spinSpeed * Time.unscaledDeltaTime, Space.Self);
    }
}
