using BlockBuddies.Audio;
using BlockBuddies.Data;
using BlockBuddies.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>
    /// Builds the whole game in code when the first scene loads: camera, canvas, background,
    /// HUD, menus, effects and audio. No scene setup is needed.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        CanvasScaler scaler;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("Block Buddies");
            DontDestroyOnLoad(go);
            go.AddComponent<GameBootstrap>().Build();
        }

        void Build()
        {
            // Battery: menus run at 30 fps, gameplay at 60 (GameController switches it).
            Application.targetFrameRate = 30;
            // Battery: there is no physics in this game, so don't step the physics engines.
            Physics.simulationMode = SimulationMode.Script;
            Physics2D.simulationMode = SimulationMode2D.Script;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = true;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            SetupCamera();
            SetupEventSystem();

            gameObject.AddComponent<AudioManager>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateScalerMatch();
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = (RectTransform)canvasGo.transform;

            var background = Background.Create(canvasRt);
            // Battery: things that animate every frame get their own nested Canvas, so their
            // movement doesn't force the rest of the UI to be rebuilt each frame.
            background.gameObject.AddComponent<Canvas>();

            var safe = UiFactory.Stretch(UiFactory.Rect("SafeArea", canvasRt));
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var hud = GameHud.Create(safe);
            var fx = Effects.Create(safe);
            var store = new HighScoreStore(HighScoreStore.DefaultPath);
            var controller = gameObject.AddComponent<GameController>();
            var menus = Menus.Create(safe, controller, store);
            menus.gameObject.AddComponent<Canvas>();
            menus.gameObject.AddComponent<GraphicRaycaster>(); // nested canvas needs its own raycaster for taps
            fx.gameObject.AddComponent<Canvas>();
            fx.transform.SetAsLastSibling(); // confetti on top of everything
            controller.Init(hud, menus, fx, store);
        }

        void Update() => UpdateScalerMatch();

        /// <summary>The short side of the screen is always 1080 UI units.</summary>
        void UpdateScalerMatch()
        {
            if (scaler == null) return;
            float match = Screen.width >= Screen.height ? 1f : 0f;
            if (scaler.matchWidthOrHeight != match) scaler.matchWidthOrHeight = match;
        }

        static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            // Battery: the camera only clears the screen; all visuals are overlay UI.
            cam.cullingMask = 0;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.backgroundColor = new Color32(0x6C, 0x8C, 0xFF, 0xFF);
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        static void SetupEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            DontDestroyOnLoad(es);
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }
}
