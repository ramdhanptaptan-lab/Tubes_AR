using UnityEngine;

public class FloatingTitleEffect : MonoBehaviour
{
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float floatDistance = 10f;
    private Vector3 _startPos;

    private void Start()
    {
        _startPos = transform.localPosition;
    }

    private void Update()
    {
        float newY = _startPos.y + Mathf.Sin(Time.time * floatSpeed) * floatDistance;
        transform.localPosition = new Vector3(_startPos.x, newY, _startPos.z);
    }
}