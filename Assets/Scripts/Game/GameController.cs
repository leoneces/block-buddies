using System;
using BlockBuddies.Audio;
using BlockBuddies.Core;
using BlockBuddies.Data;
using BlockBuddies.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlockBuddies.Game
{
    /// <summary>Runs the app: menus, a game in progress, input, sounds, celebrations and high scores.</summary>
    public class GameController : MonoBehaviour, IMenuActions
    {
        enum State { Menu, Playing, Paused, Ending, GameOver }

        const float Das = 0.17f;   // delay before auto-repeat
        const float Arr = 0.05f;   // auto-repeat interval
        const float EndDelay = 1.3f;

        GameHud hud;
        Menus menus;
        Effects fx;
        HighScoreStore store;
        GameRules rules;
        State state = State.Menu;
        MenuId backTarget = MenuId.Title;

        int bestAtStart;
        bool announcedBest;
        float endTimer;
        int horizontalDir;
        float dasTimer;

        static readonly string[] SingleWords = { "Nice!", "Cool!", "Yay!", "Great!", "Woo!" };
        static readonly string[] TryAgain =
        {
            "Great try, {0}!", "Good game, {0}!", "Well played, {0}!", "You're getting better, {0}!",
        };

        AudioManager Audio => AudioManager.Instance;

        /// <summary>Battery: 60 fps only while a game is actually running, 30 everywhere else.</summary>
        static void SetActiveFrameRate(bool playing) => Application.targetFrameRate = playing ? 60 : 30;

        public void Init(GameHud gameHud, Menus menuScreens, Effects effects, HighScoreStore scores)
        {
            hud = gameHud;
            menus = menuScreens;
            fx = effects;
            store = scores;

            hud.gameObject.SetActive(false);
            menus.Show(Settings.HasName ? MenuId.Title : MenuId.Name);
        }

        // ---------- game flow ----------

        void StartGame()
        {
            fx.ClearAll();
            rules = new GameRules(Environment.TickCount);
            rules.LinesCleared += OnLinesCleared;
            rules.LevelChanged += OnLevelChanged;
            rules.HardDropped += OnHardDropped;
            rules.Locked += OnLocked;
            rules.Held += () => Audio?.Play(Sfx.Hold);
            rules.GameOver += OnGameOver;

            bestAtStart = store.Best;
            announcedBest = false;
            horizontalDir = 0;
            menus.SetHighlightRank(-1);
            menus.SetDimBehind(false);

            hud.gameObject.SetActive(true);
            hud.SetControlsVisible(true);
            hud.SetNewBest(false);
            hud.Board.SetCelebrating(false);
            hud.Board.ForceRefresh();
            hud.ForceLayout();
            menus.Show(MenuId.None);

            rules.Start();
            hud.Refresh(rules, bestAtStart);
            Audio?.SetLevelTempo(1);
            Audio?.SetMusicDucked(false);
            fx.PopCenter($"Go, {Settings.DisplayName}!", Palette.Gold, 96, 1.2f);
            Audio?.Play(Sfx.LevelUp, 0.7f);

            state = State.Playing;
            SetActiveFrameRate(true);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Debug.Log("[BB] Game started");
        }

        void PauseGame()
        {
            if (state != State.Playing) return;
            state = State.Paused;
            SetActiveFrameRate(false);
            Debug.Log("[BB] Paused");
            Audio?.Play(Sfx.Pause);
            Audio?.SetMusicDucked(true);
            hud.SetControlsVisible(false);
            menus.Show(MenuId.Pause);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void ResumeGame()
        {
            if (state != State.Paused) return;
            state = State.Playing;
            SetActiveFrameRate(true);
            Audio?.SetMusicDucked(false);
            hud.SetControlsVisible(true);
            menus.Show(MenuId.None);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnGameOver()
        {
            state = State.Ending;
            endTimer = EndDelay;
            hud.SetControlsVisible(false);
            hud.Board.Shake(14);
            hud.Board.SetCelebrating(true); // never sad: the blocks grin "good game!"
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        void ShowResults()
        {
            state = State.GameOver;
            SetActiveFrameRate(false);
            int score = rules.Score;
            var entry = new ScoreEntry
            {
                score = score,
                lines = rules.Lines,
                level = rules.Level,
                date = DateTime.Now.ToString("yyyy-MM-dd"),
            };
            int rank = store.Submit(entry);
            menus.SetHighlightRank(rank);
            CrashLog.Note($"Game over: score {score}, level {rules.Level}, lines {rules.Lines}, rank {(rank >= 0 ? (rank + 1).ToString() : "-")}");

            string name = Settings.DisplayName;
            bool newHigh = rank == 0 && score > bestAtStart;
            string message;
            if (newHigh)
            {
                message = bestAtStart > 0
                    ? $"Amazing, {name}! You beat your best score!"
                    : $"Awesome, {name}! Your first high score!";
                Audio?.Play(Sfx.HighScoreFanfare);
                fx.Confetti(140);
                fx.Flash(0.5f);
            }
            else if (rank > 0)
            {
                message = $"Super, {name}! You're #{rank + 1} on the list!";
                Audio?.Play(Sfx.NewBest);
                fx.Confetti(50);
            }
            else
            {
                message = string.Format(TryAgain[UnityEngine.Random.Range(0, TryAgain.Length)], name);
                Audio?.Play(Sfx.GameOver);
            }

            Audio?.SetMusicDucked(true);
            menus.ShowGameOver(new GameOverInfo
            {
                Score = score,
                Lines = rules.Lines,
                Level = rules.Level,
                Best = store.Best,
                Rank = rank,
                NewHighScore = newHigh,
                Message = message,
            });
        }

        // ---------- rule events ----------

        void OnLinesCleared(int lines, int points)
        {
            float avgRow = 0;
            foreach (var r in rules.ClearingRows) avgRow += r;
            avgRow /= Mathf.Max(1, rules.ClearingRows.Count);
            var pos = hud.Board.CellCenter(5, Mathf.RoundToInt(avgRow)) - new Vector2(hud.Board.CellSize / 2, 0);
            hud.Cheer(lines >= 4 ? 1.8f : 0.9f + lines * 0.2f); // the blocks grin

            switch (lines)
            {
                case 1:
                    Audio?.Play(Sfx.Clear1);
                    fx.Pop(SingleWords[UnityEngine.Random.Range(0, SingleWords.Length)], Palette.Green, pos, 80);
                    break;
                case 2:
                    Audio?.Play(Sfx.Clear2);
                    fx.Pop("Double!", Palette.Blue, pos, 90);
                    fx.Confetti(20, pos);
                    break;
                case 3:
                    Audio?.Play(Sfx.Clear3);
                    fx.Pop("Triple!", Palette.Orange, pos, 100);
                    fx.Confetti(40, pos);
                    hud.Board.Shake(8);
                    break;
                default:
                    Audio?.Play(Sfx.Clear4);
                    fx.Pop("SUPER!", Palette.Gold, pos, 130, 1.6f);
                    fx.Confetti(90, pos);
                    fx.Flash(0.45f);
                    hud.Board.Shake(16);
                    break;
            }
            fx.Pop("+" + points, Color.white, pos - new Vector2(0, 90), 54, 1.1f);
        }

        void OnLevelChanged(int level)
        {
            Debug.Log($"[BB] Level {level}");
            Audio?.Play(Sfx.LevelUp);
            Audio?.SetLevelTempo(level);
            fx.PopCenter($"Level {level}!", Palette.Pink, 110, 1.6f);
            fx.Confetti(30);
        }

        bool hardDropThisFrame;

        void OnHardDropped(int rows)
        {
            hardDropThisFrame = true;
            Audio?.Play(Sfx.HardDrop);
            hud.Board.Shake(Mathf.Clamp(rows * 0.6f, 3, 9));
        }

        void OnLocked()
        {
            if (!hardDropThisFrame) Audio?.Play(Sfx.Lock, 0.8f);
            hardDropThisFrame = false;
        }

        // ---------- frame loop ----------

        void Update()
        {
            if (BackPressed()) HandleBack();

            float dt = Time.unscaledDeltaTime;
            dt = Mathf.Min(dt, 0.1f); // avoid huge jumps after hiccups

            switch (state)
            {
                case State.Playing:
                    HandleInput(dt);
                    if (state != State.Playing) break;
                    rules.Tick(dt);
                    CheckNewBest();
                    break;
                case State.Ending:
                    endTimer -= dt;
                    if (endTimer <= 0) ShowResults();
                    break;
            }

            if (rules != null && hud.gameObject.activeSelf)
                hud.Refresh(rules, bestAtStart);
        }

        void CheckNewBest()
        {
            if (announcedBest || bestAtStart <= 0 || rules.Score <= bestAtStart) return;
            announcedBest = true;
            hud.SetNewBest(true);
            hud.Cheer(1.6f);
            Audio?.Play(Sfx.NewBest);
            fx.PopCenter("NEW BEST!", Palette.Gold, 110, 1.6f);
            fx.Confetti(60);
        }

        void HandleInput(float dt)
        {
            var kb = Keyboard.current;
            bool K(Func<Keyboard, bool> f) => kb != null && f(kb);

            if (hud.Pause.ConsumePress() || K(k => k.pKey.wasPressedThisFrame))
            {
                PauseGame();
                return;
            }

            // Horizontal movement with auto-repeat.
            bool leftPressed = hud.Left.ConsumePress() | K(k => k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame);
            bool rightPressed = hud.Right.ConsumePress() | K(k => k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame);
            bool leftHeld = hud.Left.IsHeld || K(k => k.leftArrowKey.isPressed || k.aKey.isPressed);
            bool rightHeld = hud.Right.IsHeld || K(k => k.rightArrowKey.isPressed || k.dKey.isPressed);

            if (leftPressed) { horizontalDir = -1; Shift(-1); dasTimer = Das; }
            if (rightPressed) { horizontalDir = 1; Shift(1); dasTimer = Das; }

            if (horizontalDir == -1 && !leftHeld) horizontalDir = rightHeld ? 1 : 0;
            if (horizontalDir == 1 && !rightHeld) horizontalDir = leftHeld ? -1 : 0;

            if (horizontalDir != 0 && !leftPressed && !rightPressed)
            {
                dasTimer -= dt;
                while (dasTimer <= 0)
                {
                    if (!Shift(horizontalDir)) { dasTimer = Arr; break; }
                    dasTimer += Arr;
                }
            }

            if (hud.RotateCW.ConsumePress() | K(k => k.upArrowKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame))
                if (rules.RotateClockwise()) Audio?.Play(Sfx.Rotate);
            if (hud.RotateCCW.ConsumePress() | K(k => k.zKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame))
                if (rules.RotateCounterClockwise()) Audio?.Play(Sfx.Rotate);
            if (hud.HoldTap.ConsumePress() | K(k => k.cKey.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame))
                rules.Hold();
            if (hud.HardDrop.ConsumePress() | K(k => k.spaceKey.wasPressedThisFrame))
                rules.HardDrop();

            rules.SoftDrop = hud.Down.IsHeld || K(k => k.downArrowKey.isPressed || k.sKey.isPressed);
            hud.Down.ConsumePress();
        }

        bool Shift(int dir)
        {
            bool moved = dir < 0 ? rules.MoveLeft() : rules.MoveRight();
            if (moved) Audio?.Play(Sfx.Move, 0.6f);
            return moved;
        }

        // ---------- Android back button / app focus ----------

        // Android Back (button or gesture) arrives as the Escape key. We watch the raw input events
        // instead of Keyboard.current.escapeKey.wasPressedThisFrame: on Android the keyboard device is
        // only created by the first key event, so that first Back press was missed (two swipes to exit).
        int pendingBack;

        void OnEnable() => InputSystem.onEvent += OnInputEvent;
        void OnDisable() => InputSystem.onEvent -= OnInputEvent;

        void OnInputEvent(UnityEngine.InputSystem.LowLevel.InputEventPtr e, InputDevice device)
        {
            if (!(device is Keyboard kb)) return;
            if (!e.IsA<UnityEngine.InputSystem.LowLevel.StateEvent>() &&
                !e.IsA<UnityEngine.InputSystem.LowLevel.DeltaStateEvent>()) return;
            var key = kb.escapeKey;
            // Count only the moment it goes down (the event isn't applied yet, so isPressed is the old state).
            if (key.ReadValueFromEvent(e, out float v) && v > 0.5f && !key.isPressed) pendingBack++;
        }

        bool BackPressed()
        {
            if (pendingBack == 0) return false;
            pendingBack = 0;
            return true;
        }

        void HandleBack()
        {
            if (menus.HandleBack()) return;
            switch (state)
            {
                case State.Playing: PauseGame(); return;
                case State.Paused:
                    if (menus.Current == MenuId.Pause) ResumeGame();
                    else Back();
                    return;
            }
            switch (menus.Current)
            {
                case MenuId.Options:
                case MenuId.HighScores:
                    Back();
                    break;
                case MenuId.GameOver:
                    GoHome();
                    break;
                case MenuId.Name:
                    if (Settings.HasName) menus.Show(MenuId.Title);
                    break;
                case MenuId.Title:
                    // Owner's choice: Back on the title screen closes the game right away.
                    Quit();
                    break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) PauseGame();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) PauseGame();
        }

        // ---------- IMenuActions ----------

        public void Play() => StartGame();

        public void Quit()
        {
            Debug.Log("[BB] Exit");
#if UNITY_ANDROID && !UNITY_EDITOR
            // Close the screen the normal Android way (with the system's close animation) and drop it
            // from Recents. Application.Quit() kills the process instead, so the window vanished
            // abruptly and left a "shadow" on the owner's phone.
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() => activity.Call("finishAndRemoveTask")));
                return;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BB] finishAndRemoveTask failed, quitting: " + e.Message);
            }
#endif
            Application.Quit();
        }

        public void Resume() => ResumeGame();

        public void EndGame()
        {
            if (state != State.Paused) return;
            menus.Show(MenuId.None);
            Audio?.SetMusicDucked(false);
            OnGameOver();
            endTimer = 0.4f;
        }

        public void GoHome()
        {
            state = State.Menu;
            SetActiveFrameRate(false);
            rules = null;
            fx.ClearAll();
            hud.gameObject.SetActive(false);
            menus.SetDimBehind(false);
            Audio?.SetMusicDucked(false);
            Audio?.SetLevelTempo(1);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            menus.Show(MenuId.Title);
        }

        public void OpenOptions()
        {
            backTarget = menus.Current == MenuId.None ? MenuId.Title : menus.Current;
            menus.SetDimBehind(state != State.Menu);
            menus.Show(MenuId.Options);
        }

        public void OpenHighScores()
        {
            backTarget = menus.Current == MenuId.None ? MenuId.Title : menus.Current;
            menus.SetDimBehind(state != State.Menu);
            menus.Show(MenuId.HighScores);
        }

        public void Back()
        {
            menus.Show(backTarget);
        }

        public void NameEntered(string name)
        {
            Settings.PlayerName = name;
            // Changing the name from Options during a paused game returns to Options.
            menus.Show(state == State.Menu ? MenuId.Title : MenuId.Options);
        }

        public void ChangeName()
        {
            menus.Show(MenuId.Name);
        }

        public void ResetScores()
        {
            store.ResetAll();
            menus.SetHighlightRank(-1);
        }
    }
}
