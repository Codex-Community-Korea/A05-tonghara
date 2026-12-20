using UnityEngine;

namespace Signa
{
    sealed class CityDisplayControls : MonoBehaviour
    {
        static readonly Vector2Int[] WindowSizes = { new(1280, 720), new(1600, 900), new(1920, 1080) };
        int sizeIndex;

        void Update()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            if (Input.GetKeyDown(KeyCode.F11))
            {
                if (Screen.fullScreenMode == FullScreenMode.Windowed)
                {
                    Resolution desktop = Screen.currentResolution;
                    Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
                }
                else
                    ResizeWindow();
            }
            else if (Input.GetKeyDown(KeyCode.F10))
            {
                if (Screen.fullScreenMode == FullScreenMode.Windowed)
                    sizeIndex = (sizeIndex + 1) % WindowSizes.Length;
                ResizeWindow();
            }
        }

        void ResizeWindow()
        {
            Vector2Int target = WindowSizes[sizeIndex];
            Resolution desktop = Screen.currentResolution;
            Screen.SetResolution(Mathf.Min(target.x, desktop.width), Mathf.Min(target.y, desktop.height),
                FullScreenMode.Windowed);
        }
    }
}
