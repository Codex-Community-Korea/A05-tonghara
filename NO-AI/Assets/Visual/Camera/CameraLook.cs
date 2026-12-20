using UnityEngine;

namespace Signa.Visual
{
    // Read once per Update. The caller owns framing and movement direction.
    internal sealed class CameraLook
    {
        // Both legacy mouse axes already scale pixel deltas by 0.1.
        internal const float Horizontal = 1.68f, Vertical = 1.45f;
        const float MinPitch = -60f, MaxPitch = 65f;
        bool autoCapture = !Application.isEditor;
        bool captured;
        int lockFrame;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Reset(float yaw, float pitch)
        {
            // A retry must respect a previous Escape.
            Yaw = Mathf.Repeat(yaw, 360f);
            Pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, pitch), MinPitch, MaxPitch);
        }

        public bool Read(float takeoverYaw, float takeoverPitch)
        {
            if (Application.isBatchMode) return false;
            if (!Application.isFocused)
            {
                if (captured) Release();
                return false;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Release();
                return false;
            }
            if (captured && Cursor.lockState != CursorLockMode.Locked)
                Release();

            if (!captured)
            {
                if (!autoCapture && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1))
                    return false;
                autoCapture = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                captured = true;
                lockFrame = Time.frameCount;
                // The click's pre-lock cursor motion is unrelated to camera rotation.
                return false;
            }

            Vector2 delta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            if (delta.sqrMagnitude < .0004f) return false;
            // Some window systems report a one-frame warp when centring the pointer.
            if (Time.frameCount <= lockFrame + 1 && delta.sqrMagnitude > 24f * 24f)
                return false;

            // Work from the actual displayed angle even midway through a flight.
            // Mouse deltas are per frame, so no extra deltaTime scaling is needed.
            Reset(takeoverYaw + delta.x * Horizontal, takeoverPitch - delta.y * Vertical);
            return true;
        }

        public void Release()
        {
            if (!captured) return;
            captured = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
