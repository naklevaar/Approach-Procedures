using System;
using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TutorialFramework.RuntimeComponents
{
    /// Stays tappable indefinitely. Uses 3D Physics.Raycast.
    /// The HotspotTapAction adds this at runtime - no need to add manually.
    [DisallowMultipleComponent]
    public class HotspotTappable : MonoBehaviour
    {
        public Action OnTapped;

        private Camera cam;
        private bool tapEnabled;

        public void Enable(Action callback)
        {
            OnTapped = callback;
            tapEnabled = true;
            cam = Camera.main;

            if (GetComponentInChildren<Collider>() == null)
                gameObject.AddComponent<BoxCollider>();

            if (cam != null && cam.GetComponent<PhysicsRaycaster>() == null)
                cam.gameObject.AddComponent<PhysicsRaycaster>();
        }

        public void Disable()
        {
            tapEnabled = false;
            OnTapped = null;
        }

        private void Update()
        {
            if (!tapEnabled) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = Vector2.zero;
            bool clicked = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                clicked = true;
                screenPos = Mouse.current.position.ReadValue();
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                clicked = true;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            }
#else
            if (Input.GetMouseButtonDown(0))
            {
                clicked = true;
                screenPos = Input.mousePosition;
            }
#endif

            if (!clicked) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity);
            if (hits.Length == 0) return;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    OnTapped?.Invoke();
                    return;
                }
            }
        }
    }
}