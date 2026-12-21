using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using LiquidSort.Core;
using LiquidSort.Gameplay;
using LiquidSort.UI;
using LiquidSort.Visuals;

namespace LiquidSort.Bootstrap
{
    /// <summary>
    /// Automatically initializes the Liquid Sort game for portrait mobile when any scene loads.
    /// </summary>
    public static class GameBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeGame()
        {
            if (GameManager.Instance != null) return;

            Screen.orientation = ScreenOrientation.Portrait;

            ConfigureCamera();
            EnsureEventSystem();
            SpawnLabBackground();

            var root = new GameObject("LiquidSort_App");
            Object.DontDestroyOnLoad(root);

            root.AddComponent<AudioManager>();
            root.AddComponent<GameManager>();
            root.AddComponent<EventManager>();
            root.AddComponent<BoardController>();
            root.AddComponent<UIManager>();
        }

        private static void ConfigureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                camGo.transform.position = new Vector3(0f, 0f, -10f);
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.055f, 0.149f, 1f); // #0E0E26
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static void SpawnLabBackground()
        {
            var bgGo = new GameObject("LabBackground");
            var sr = bgGo.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetLabBackgroundSprite();
            sr.sortingOrder = -100;

            Camera cam = Camera.main;
            if (cam != null && sr.sprite != null)
            {
                float worldH = cam.orthographicSize * 2f;
                float worldW = worldH * cam.aspect;
                Vector2 spriteSize = sr.sprite.bounds.size;
                float scale = Mathf.Max(worldW / spriteSize.x, worldH / spriteSize.y) * 1.15f;
                bgGo.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
