using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Nightline.UI
{
    /// <summary>
    /// Persistent UI: boots before the first scene, listens to GameEvents, owns pause, restart and the cursor.
    /// It survives reloads and clears its cached values when the old scene unloads, before the new one wakes.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class UIRoot : MonoBehaviour
    {
        enum State { Title, Playing, Paused, Controls, Dying, Dead, Complete, Loading }

        const float DeathDelay = 1.2f;
        const float ResultInputDelay = 0.6f;

        Hud hud;
        MenuScreen title, pause, controls, dead, complete, open;
        State state, controlsReturn;
        Scene mainScene;
        float health = -1f, playTime, deathScreenAt;
        bool died, completed, resumeQueued;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Nightline UI");
            DontDestroyOnLoad(go);
            go.AddComponent<UIRoot>();
        }

        void Awake()
        {
            BuildEventSystem();
            BuildCanvas();

            GameEvents.HealthChanged += OnHealth;
            GameEvents.TetherChanged += OnTether;
            GameEvents.RescueCountChanged += OnRescues;
            GameEvents.ObjectiveChanged += OnObjective;
            GameEvents.PromptChanged += OnPrompt;
            GameEvents.PlayerDied += OnDied;
            GameEvents.LevelCompleted += OnCompleted;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            Enter(State.Title);
        }

        void OnDestroy()
        {
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.TetherChanged -= OnTether;
            GameEvents.RescueCountChanged -= OnRescues;
            GameEvents.ObjectiveChanged -= OnObjective;
            GameEvents.PromptChanged -= OnPrompt;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.LevelCompleted -= OnCompleted;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void BuildEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(transform, false);
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            hud = new Hud(go.transform);

            title = new MenuScreen(go.transform, "NIGHTLINE", "Port Vesper has gone quiet.\nLevel 1: Dead Air", 0.45f)
                .Add("Start", Resume)
                .Add("Controls", OpenControls)
                .Add("Quit", Quit);
            pause = new MenuScreen(go.transform, "PAUSED", "Dead Air", 0.6f)
                .Add("Resume", Resume)
                .Add("Restart", Restart)
                .Add("Controls", OpenControls)
                .Add("Quit", Quit);
            controls = new MenuScreen(go.transform, "CONTROLS", "", 0.75f, 1100f)
                .Add("Back", CloseControls);
            BuildControlsTable(controls.Column);
            dead = new MenuScreen(go.transform, "SIGNAL LOST", "Kestrel is down.", 0.6f)
                .Add("Retry", Restart)
                .Add("Quit", Quit);
            complete = new MenuScreen(go.transform, "ON AIR", "", 0.6f)
                .Add("Replay", Restart)
                .Add("Quit", Quit);
        }

        static void BuildControlsTable(Transform column)
        {
            Row(column, 0, "ACTION", "KEYBOARD / MOUSE", "GAMEPAD", Kit.Sodium);
            var rows = ControlsList.Rows;
            for (int i = 0; i < rows.Length; i++)
                Row(column, i + 1, rows[i].action, rows[i].keyboard, rows[i].gamepad, Kit.Foam);
        }

        static void Row(Transform column, int index, string action, string keyboard, string gamepad, Color color)
        {
            float y = -260f - index * 54f;
            Cell(action, 60f, color == Kit.Foam ? Kit.Mist : color);
            Cell(keyboard, 400f, color);
            Cell(gamepad, 750f, color);

            void Cell(string text, float x, Color tint)
            {
                var label = Kit.Label(text, column, 28, tint);
                Kit.Place(label.rectTransform, 0f, 1f, x, y, 330f, 46f);
            }
        }

        // ---- game events (may arrive during a scene's first frame) ----

        void OnHealth(float current, float max)
        {
            if (current < (health < 0f ? max : health)) hud.Hurt();
            health = current;
            hud.SetHealth(max > 0f ? current / max : 0f);
        }

        void OnTether(float current, float max) => hud.SetTether(max > 0f ? current / max : 0f);
        void OnRescues(int rescued, int total) => hud.SetRescues(rescued, total);
        void OnObjective(string text) => hud.SetObjective(text);
        void OnPrompt(string text) => hud.SetPrompt(text);
        void OnDied() => died = true;
        void OnCompleted() => completed = true;

        // ---- scenes ----

        void OnSceneUnloaded(Scene scene)
        {
            if (mainScene.IsValid() && scene != mainScene) return; // an additive scene went away
            health = -1f;
            playTime = 0f;
            died = completed = resumeQueued = false;
            hud.Clear();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Covers our restart and a reload started by anyone else. The first load stays on the title.
            if (mode != LoadSceneMode.Single) return;
            mainScene = scene;
            if (state != State.Title) Enter(State.Playing);
        }

        void Restart()
        {
            Enter(State.Loading);
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // Lets restart work in the editor for a scene that is not in Build Settings.
            if (scene.buildIndex < 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.buildIndex);
        }

        // ---- state ----

        void Enter(State next)
        {
            state = next;
            resumeQueued = false;

            bool frozen = next == State.Title || next == State.Paused || next == State.Controls
                || next == State.Dead || next == State.Complete;
            Time.timeScale = frozen ? 0f : 1f;
            AudioListener.pause = next == State.Paused || (next == State.Controls && controlsReturn == State.Paused);

            open?.Hide();
            open = next == State.Title ? title
                : next == State.Paused ? pause
                : next == State.Controls ? controls
                : next == State.Dead ? dead
                : next == State.Complete ? complete
                : null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            open?.Show(next == State.Dead || next == State.Complete ? ResultInputDelay : 0f);

            hud.Visible = next == State.Playing || next == State.Dying || next == State.Paused;
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool menu = open != null;
            Cursor.lockState = menu ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menu;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && hud != null) ApplyCursor();
        }

        // Another script may lock the cursor behind an open menu.
        void LateUpdate()
        {
            if (open != null) ApplyCursor();
        }

        // Resuming waits one frame so the press that chose the button is not also read as jump or punch.
        void Resume() => resumeQueued = true;

        void OpenControls()
        {
            controlsReturn = state;
            Enter(State.Controls);
        }

        void CloseControls() => Enter(controlsReturn);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (resumeQueued) Enter(State.Playing);

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool escape = keys != null && keys.escapeKey.wasPressedThisFrame;
            bool start = pad != null && pad.startButton.wasPressedThisFrame;
            bool back = escape || (pad != null && pad.buttonEast.wasPressedThisFrame);

            switch (state)
            {
                case State.Title:
                    if (start) Resume();
                    break;
                case State.Playing:
                    playTime += Time.deltaTime;
                    if (completed) Enter(State.Complete);
                    else if (died)
                    {
                        deathScreenAt = Time.unscaledTime + DeathDelay;
                        Enter(State.Dying);
                    }
                    else if (escape || start) Enter(State.Paused);
                    break;
                case State.Dying:
                    if (Time.unscaledTime >= deathScreenAt) Enter(State.Dead);
                    break;
                case State.Paused:
                    if (back || start) Resume();
                    break;
                case State.Controls:
                    if (back || start) CloseControls();
                    break;
            }

            if (state == State.Complete)
                complete.Subtitle.text = $"The tower is broadcasting again.\nTime  {Clock(playTime)}";

            open?.KeepSelection();
            hud.Tick(Time.unscaledDeltaTime);
        }

        static string Clock(float seconds)
        {
            int tenths = Mathf.FloorToInt(seconds * 10f);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
