using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MM
{
    /// <summary>Diagnóstico de entrada (-mmInputDebug): registra qué ve Unity al tocar/clicar, por cada vía de entrada.</summary>
    public class InputProbe : MonoBehaviour
    {
        float _next;

        void Start()
        {
            Debug.Log($"[MM][input] touchSupported={Input.touchSupported} mousePresent={Input.mousePresent} multiTouch={Input.multiTouchEnabled}");
#if ENABLE_INPUT_SYSTEM
            foreach (var d in InputSystem.devices) Debug.Log($"[MM][input] dispositivo: {d.layout} · {d.name} · {d.description.product}");
            InputSystem.onDeviceChange += (d, c) => Debug.Log($"[MM][input] {c}: {d.layout} · {d.name}");
#endif
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            string s = "";
            if (Input.touchCount > 0) s += $" legacyTouch={Input.touchCount}@{Input.GetTouch(0).position}";
            if (Input.GetMouseButton(0)) s += $" legacyMouse@{Input.mousePosition}";
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                s += $" isTouch@{Touchscreen.current.primaryTouch.position.ReadValue()}";
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) s += $" isMouse@{Mouse.current.position.ReadValue()}";
            if (Pointer.current != null && Pointer.current.press.isPressed) s += $" isPointer({Pointer.current.layout})";
#endif
            if (s.Length > 0) { Debug.Log("[MM][input]" + s); _next = Time.unscaledTime + 0.25f; }
        }
    }
}
