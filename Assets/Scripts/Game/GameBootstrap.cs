using UnityEngine;
using UnityEngine.InputSystem;

namespace CoverShooter.Game
{
    /// <summary>場景裡唯一的物件。暫時只顯示一個按住會變色的圓，用來確認輸入與畫面正常。</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private SpriteRenderer circle;

        private void Awake()
        {
            var cameraObject = new GameObject("Main Camera");
            var mainCamera = cameraObject.AddComponent<Camera>();
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 4.5f;
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.07f, 0.09f, 0.14f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            circle = new GameObject("Circle").AddComponent<SpriteRenderer>();
            circle.sprite = CreateCircle(256);
            circle.transform.localScale = Vector3.one * 3f;
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            bool held = pointer != null && pointer.press.isPressed;
            circle.color = held ? new Color(1f, 0.45f, 0.2f) : new Color(0.3f, 0.8f, 1f);
        }

        private static Sprite CreateCircle(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    byte alpha = (byte)(Mathf.Clamp01(size / 2f - 1f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
