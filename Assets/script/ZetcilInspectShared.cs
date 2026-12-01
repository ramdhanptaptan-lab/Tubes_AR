using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Data yang dititipkan dari scene AR ke scene Inspect.
public static class ZetcilInspectData
{
    public static ZetcilInspectable Current;
}

// Pembaca input yang bekerja di Input Manager (Old) maupun Input System (New).
// Hasil dibaca SEKALI per frame lalu dibagikan, sehingga banyak script boleh memakainya bersamaan.
public static class ZetcilPointerInput
{
    private static Vector2 lastMousePos;

    private static int cachedFrame = -1;
    private static bool cHas;
    private static Vector2 cPos, cDelta;
    private static bool cDown, cHeld, cUp;

    public static bool Read(out Vector2 pos, out Vector2 delta, out bool down, out bool held, out bool up)
    {
        if (cachedFrame != Time.frameCount)
        {
            cachedFrame = Time.frameCount;
            cHas = ReadRaw(out cPos, out cDelta, out cDown, out cHeld, out cUp);
        }
        pos = cPos; delta = cDelta; down = cDown; held = cHeld; up = cUp;
        return cHas;
    }

    private static bool ReadRaw(out Vector2 pos, out Vector2 delta, out bool down, out bool held, out bool up)
    {
        pos = Vector2.zero; delta = Vector2.zero; down = false; held = false; up = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            pos = t.position;
            delta = t.deltaPosition;
            down = t.phase == TouchPhase.Began;
            up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            held = !up;
            return true;
        }
        pos = Input.mousePosition;
        delta = pos - lastMousePos;
        lastMousePos = pos;
        down = Input.GetMouseButtonDown(0);
        up = Input.GetMouseButtonUp(0);
        held = Input.GetMouseButton(0);
        return true;
#elif ENABLE_INPUT_SYSTEM
        Pointer p = Pointer.current;
        if (p == null) return false;
        pos = p.position.ReadValue();
        delta = p.delta.ReadValue();
        down = p.press.wasPressedThisFrame;
        up = p.press.wasReleasedThisFrame;
        held = p.press.isPressed;
        return true;
#else
        return false;
#endif
    }

    public static bool TryGetPinch(out float distance)
    {
        distance = 0f;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount >= 2)
        {
            distance = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
            return true;
        }
#elif ENABLE_INPUT_SYSTEM
        Touchscreen screen = Touchscreen.current;
        if (screen != null)
        {
            int count = 0;
            Vector2 a = Vector2.zero, b = Vector2.zero;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                if (count == 0) a = touch.position.ReadValue();
                else if (count == 1) b = touch.position.ReadValue();
                count++;
            }
            if (count >= 2)
            {
                distance = Vector2.Distance(a, b);
                return true;
            }
        }
#endif
        return false;
    }

    public static float GetScroll()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mouseScrollDelta.y;
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        return 0f;
#endif
    }

    public static bool IsOverUI()
    {
        if (EventSystem.current == null) return false;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
            return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
#endif
        return EventSystem.current.IsPointerOverGameObject();
    }
}