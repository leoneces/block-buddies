using System;
using System.Collections.Generic;
using BlockBuddies.Data;
using BlockBuddies.Game;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBuddies.UI
{
    public enum MenuId { None, Name, Title, Pause, Options, GameOver, HighScores, Diagnostics }

    /// <summary>What the menus ask the game to do.</summary>
    public interface IMenuActions
    {
        void Play();
        void Resume();
        void EndGame();
        void GoHome();
        void OpenOptions();
        void OpenHighScores();
        void Back();
        void NameEntered(string name);
        void ChangeName();
        void ResetScores();
        void Quit();
    }

    /// <summary>Info shown on the Game Over card.</summary>
    public struct GameOverInfo
    {
        public int Score, Lines, Level, Best, Rank;
        public bool NewHighScore;
        public string Message;
    }

    public class Menus : MonoBehaviour
    {
        IMenuActions actions;
        RectTransform root;
        Image dimmer;
        readonly Dictionary<MenuId, RectTransform> cards = new Dictionary<MenuId, RectTransform>();
        public MenuId Current { get; private set; } = MenuId.None;

        // dynamic bits
        InputField nameInput;
        Text titleGreeting;
        GameObject titleFooter;
        Button sfxButton, musicButton, resetButton;
        bool resetArmed;
        Text goTitle, goMessage, goScore, goStats;
        Transform scoresList;
        HighScoreStore store;
        int highlightRank = -1;
        readonly List<RectTransform> highlightRows = new List<RectTransform>();
        int versionTaps;
        float lastVersionTap;
        Text diagInfo, diagSession, diagLog;
        ScrollRect diagScroll;
        int diagIndex;

        public static Menus Create(RectTransform parent, IMenuActions actions, HighScoreStore store)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect("Menus", parent));
            var m = rt.gameObject.AddComponent<Menus>();
            m.actions = actions;
            m.store = store;
            m.root = rt;
            m.Build();
            return m;
        }

        void Build()
        {
            dimmer = UiFactory.Image("Dimmer", root, null, new Color(0.12f, 0.06f, 0.25f, 0.55f));
            UiFactory.Stretch(dimmer.rectTransform);
            dimmer.raycastTarget = true; // blocks taps on the game behind
            dimmer.gameObject.AddComponent<FillScreen>(); // reach behind the camera hole too
            dimmer.gameObject.SetActive(false);

            BuildName();
            BuildTitle();
            BuildPause();
            BuildOptions();
            BuildGameOver();
            BuildHighScores();
            BuildDiagnostics();
            Show(MenuId.None);
        }

        RectTransform Card(MenuId id, float width = 860, bool transparent = false)
        {
            var img = UiFactory.Panel(id + "Card", root, transparent ? new Color(1, 1, 1, 0) : new Color(1, 1, 1, 0.95f));
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 100);

            var layout = img.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(50, 50, 44, 54);
            layout.spacing = 26;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = img.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            img.gameObject.AddComponent<FitInParent>();
            cards[id] = rt;
            return rt;
        }

        // ---------- screens ----------

        void BuildName()
        {
            var c = Card(MenuId.Name);
            UiFactory.LayoutText(c, UiFactory.Rainbow("Hello!"), 110, Color.white, 140, true);
            UiFactory.LayoutText(c, "What's your name?", 56, Palette.Ink, 80);

            var bg = UiFactory.Panel("NameField", c, new Color32(0xF1, 0xEC, 0xFF, 0xFF));
            bg.raycastTarget = true;
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 130;
            var text = UiFactory.Text("Text", bg.rectTransform, "", 64, Palette.Ink);
            UiFactory.Stretch(text.rectTransform, 20);
            text.supportRichText = false;
            var placeholder = UiFactory.Text("Placeholder", bg.rectTransform, "Type here", 56, Palette.Gray);
            UiFactory.Stretch(placeholder.rectTransform, 20);
            placeholder.fontStyle = FontStyle.Italic;

            nameInput = bg.gameObject.AddComponent<InputField>();
            nameInput.textComponent = text;
            nameInput.placeholder = placeholder;
            nameInput.targetGraphic = bg;
            nameInput.characterLimit = 14;
            nameInput.lineType = InputField.LineType.SingleLine;
            nameInput.contentType = InputField.ContentType.Name;
            nameInput.onEndEdit.AddListener(_ => { });

            UiFactory.Spacer(c, 10);
            UiFactory.MenuButton(c, "Let's play!", Palette.Green, () => actions.NameEntered(nameInput.text), 60, 150);
        }

        const float TitleBuddyCell = 42, TitleBuddyGap = 20;

        static int PieceWidth(Core.PieceType t)
        {
            int min = 9, max = -9;
            foreach (var c in Core.Tetromino.GetCells(t, 0)) { min = Mathf.Min(min, c.X); max = Mathf.Max(max, c.X); }
            return max - min + 1;
        }

        /// <summary>One whole piece as a single bouncing buddy: joined cells, one face.</summary>
        static RectTransform TitleBuddy(RectTransform parent, Core.PieceType t, float phase)
        {
            var cellsDef = Core.Tetromino.GetCells(t, 0);
            int minX = 9, maxX = -9, minY = 9, maxY = -9;
            foreach (var c in cellsDef)
            {
                minX = Mathf.Min(minX, c.X); maxX = Mathf.Max(maxX, c.X);
                minY = Mathf.Min(minY, c.Y); maxY = Mathf.Max(maxY, c.Y);
            }
            const float cell = TitleBuddyCell;
            float w = (maxX - minX + 1) * cell, h = (maxY - minY + 1) * cell;
            var piece = UiFactory.Rect("Buddy" + t, parent);
            piece.anchorMin = piece.anchorMax = new Vector2(0.5f, 0.5f);
            piece.sizeDelta = new Vector2(w, h);

            var imgs = new Image[cellsDef.Length];
            var boardCells = new System.Collections.Generic.List<Core.Cell>();
            for (int i = 0; i < cellsDef.Length; i++)
            {
                var c = cellsDef[i];
                var img = UiFactory.Image("b" + i, piece, null, Color.white);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cell, cell);
                rt.anchoredPosition = new Vector2((c.X - minX + 0.5f) * cell - w / 2, h / 2 - (c.Y - minY + 0.5f) * cell);
                imgs[i] = img;
                boardCells.Add(new Core.Cell(c.X, -c.Y)); // y up, as on the board
            }
            var joins = new int[imgs.Length];
            for (int i = 0; i < joins.Length; i++) joins[i] = Core.Board.JoinMask(boardCells, i);

            var anim = piece.gameObject.AddComponent<Game.FaceAnimator>();
            anim.Targets = imgs;
            anim.Joins = joins;
            anim.FaceTarget = Core.Board.FaceIndex(boardCells);
            anim.SetPiece(t);
            var bob = piece.gameObject.AddComponent<Bob>();
            bob.Phase = phase;
            bob.Height = 10;
            return piece;
        }

        void BuildTitle()
        {
            var c = Card(MenuId.Title, 900, true);
            ((VerticalLayoutGroup)c.GetComponent<LayoutGroup>()).spacing = 30;
            var title = UiFactory.LayoutText(c, UiFactory.Rainbow("Block Buddies"), 130, Color.white, 170, true);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.GetComponent<Outline>().effectDistance = new Vector2(6, -6);

            // Two rows of bouncing buddies: every piece, whole, one face each (like in the game).
            var area = UiFactory.Rect("Buddies", c);
            var rle = area.gameObject.AddComponent<LayoutElement>();
            rle.preferredHeight = 230;
            var rows = new[]
            {
                new[] { Core.PieceType.I, Core.PieceType.O, Core.PieceType.T, Core.PieceType.S, Core.PieceType.Z, Core.PieceType.J },
                new[] { Core.PieceType.L, Core.PieceType.Mini, Core.PieceType.Star, Core.PieceType.Cup, Core.PieceType.Corner },
            };
            float[] rowY = { 70, -49 }; // row 1 is 2 cells tall, row 2 (with the Star) 3 cells
            int n = 0;
            foreach (var row in rows)
            {
                float total = -TitleBuddyGap;
                foreach (var t in row) total += PieceWidth(t) * TitleBuddyCell + TitleBuddyGap;
                float x = -total / 2;
                foreach (var t in row)
                {
                    float w = PieceWidth(t) * TitleBuddyCell;
                    var piece = TitleBuddy(area, t, n * 0.6f);
                    piece.anchoredPosition = new Vector2(x + w / 2, rowY[System.Array.IndexOf(rows, row)]);
                    x += w + TitleBuddyGap;
                    n++;
                }
            }

            titleGreeting = UiFactory.LayoutText(c, "", 58, Color.white, 80, true);
            UiFactory.MenuButton(c, "PLAY", Palette.Green, actions.Play, 80, 170);
            UiFactory.MenuButton(c, "High Scores", Palette.Blue, actions.OpenHighScores);
            UiFactory.MenuButton(c, "Options", Palette.Orange, actions.OpenOptions);
            UiFactory.MenuButton(c, "Exit", Palette.Gray, actions.Quit, 46, 105);

            // Promise to parents, pinned to the bottom of the screen (title screen only).
            const float footerHeight = 80;
            c.GetComponent<FitInParent>().ReserveBottom = footerHeight;
            var footer = UiFactory.Text("NoAdsFooter", root, "No ads, ever. This game never collects any data.", 34,
                new Color(1, 1, 1, 0.95f), TextAnchor.MiddleCenter, true);
            var frt = footer.rectTransform;
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(1, 0);
            frt.pivot = new Vector2(0.5f, 0);
            frt.offsetMin = new Vector2(20, 10);
            frt.offsetMax = new Vector2(-20, 10 + footerHeight - 20);
            footer.resizeTextForBestFit = true;
            footer.resizeTextMinSize = 18;
            footer.resizeTextMaxSize = 34;
            titleFooter = footer.gameObject;
        }

        void BuildPause()
        {
            var c = Card(MenuId.Pause, 760);
            UiFactory.LayoutText(c, "Paused", 90, Palette.Purple, 120);
            UiFactory.MenuButton(c, "Keep Playing", Palette.Green, actions.Resume, 60, 150);
            UiFactory.MenuButton(c, "Options", Palette.Blue, actions.OpenOptions);
            UiFactory.MenuButton(c, "End Game", Palette.Orange, actions.EndGame);
        }

        void BuildOptions()
        {
            var c = Card(MenuId.Options, 820);
            UiFactory.LayoutText(c, "Options", 90, Palette.Blue, 120);
            sfxButton = UiFactory.MenuButton(c, "", Palette.Green, () => { Settings.SoundEffects = !Settings.SoundEffects; RefreshOptions(); });
            musicButton = UiFactory.MenuButton(c, "", Palette.Green, () => { Settings.Music = !Settings.Music; RefreshOptions(); });
            UiFactory.MenuButton(c, "Change Name", Palette.Purple, actions.ChangeName);
            resetButton = UiFactory.MenuButton(c, "Reset High Scores", Palette.Red, () =>
            {
                if (!resetArmed)
                {
                    resetArmed = true;
                    RefreshOptions();
                    return;
                }
                resetArmed = false;
                actions.ResetScores();
                RefreshOptions();
                UiFactory.SetButtonLabel(resetButton, "Scores cleared!");
            }, 46);
            UiFactory.Spacer(c, 6);
            UiFactory.MenuButton(c, "Back", Palette.Orange, actions.Back);

            // Hidden door to the Diagnostics screen: tap the version 5 times.
            var version = UiFactory.LayoutText(c, $"Version {Application.version}", 30, Palette.Gray, 44);
            version.raycastTarget = true;
            var vb = version.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(OnVersionTapped);
        }

        void OnVersionTapped()
        {
            if (Time.unscaledTime - lastVersionTap > 1.5f) versionTaps = 0;
            lastVersionTap = Time.unscaledTime;
            if (++versionTaps < 5) return;
            versionTaps = 0;
            diagIndex = 0;
            Show(MenuId.Diagnostics);
        }

        void BuildDiagnostics()
        {
            var c = Card(MenuId.Diagnostics, 960);
            ((VerticalLayoutGroup)c.GetComponent<LayoutGroup>()).spacing = 14;
            UiFactory.LayoutText(c, "Diagnostics", 70, Palette.Purple, 90);
            diagInfo = UiFactory.LayoutText(c, "", 24, Palette.Ink, 100);
            diagInfo.supportRichText = false;

            var nav = UiFactory.Rect("Nav", c);
            var navLe = nav.gameObject.AddComponent<LayoutElement>();
            navLe.preferredHeight = 100;
            var h = nav.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            UiFactory.MenuButton(nav, "< Older", Palette.Blue, () => { diagIndex++; RefreshDiagnostics(); }, 38, 100);
            diagSession = UiFactory.Text("Session", nav, "", 28, Palette.Ink);
            diagSession.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            UiFactory.MenuButton(nav, "Newer >", Palette.Blue, () => { diagIndex--; RefreshDiagnostics(); }, 38, 100);

            var area = UiFactory.Panel("LogArea", c, Palette.Well, 0.5f);
            area.raycastTarget = true;
            var areaLe = area.gameObject.AddComponent<LayoutElement>();
            areaLe.preferredHeight = 480;
            var viewport = UiFactory.Stretch(UiFactory.Rect("Viewport", area.rectTransform), 16);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = UiFactory.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            diagLog = content.gameObject.AddComponent<Text>();
            diagLog.font = UiFactory.Font;
            diagLog.fontSize = 22;
            diagLog.color = new Color(0.92f, 0.92f, 1f);
            diagLog.alignment = TextAnchor.UpperLeft;
            diagLog.supportRichText = false;
            diagLog.horizontalOverflow = HorizontalWrapMode.Wrap;
            diagLog.verticalOverflow = VerticalWrapMode.Overflow;
            diagLog.raycastTarget = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            diagScroll = area.gameObject.AddComponent<ScrollRect>();
            diagScroll.viewport = viewport;
            diagScroll.content = content;
            diagScroll.horizontal = false;
            diagScroll.movementType = ScrollRect.MovementType.Clamped;
            diagScroll.scrollSensitivity = 40;

            var tools = UiFactory.Rect("Tools", c);
            tools.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
            var th = tools.gameObject.AddComponent<HorizontalLayoutGroup>();
            th.spacing = 16;
            th.childControlWidth = true;
            th.childControlHeight = true;
            th.childForceExpandWidth = true;
            th.childForceExpandHeight = true;
            UiFactory.MenuButton(tools, "Test error", Palette.Pink, () =>
            {
                // Deliberately throws, to check that errors are captured. The game keeps running.
                Invoke(nameof(RefreshDiagnostics), 0.1f);
                throw new InvalidOperationException("Test error from the Diagnostics screen (this is fine)");
            }, 38, 100);
            UiFactory.MenuButton(tools, "Clear old logs", Palette.Red, () =>
            {
                CrashLog.ClearOldSessions();
                diagIndex = 0;
                RefreshDiagnostics();
            }, 38, 100);

            UiFactory.MenuButton(c, "Back", Palette.Orange, () => Show(MenuId.Options), 50, 110);
        }

        void RefreshDiagnostics()
        {
            diagInfo.text = $"{SystemInfo.deviceModel} • {SystemInfo.operatingSystem}\n" +
                            $"v{Application.version} • logs: {CrashLog.LogDirectory}";
            var files = CrashLog.SessionFiles();
            if (files.Count == 0)
            {
                diagSession.text = "No logs";
                diagLog.text = "No log files yet.";
                return;
            }
            diagIndex = Mathf.Clamp(diagIndex, 0, files.Count - 1);
            var file = files[diagIndex];
            bool current = file == CrashLog.CurrentSessionFile;
            int errs = CrashLog.HasErrors(file) ? 1 : 0;
            diagSession.text = $"Session {diagIndex + 1} of {files.Count}\n" +
                               (current ? "(this one)" : "(earlier)") + (errs > 0 ? " • has errors" : " • no errors");
            diagSession.color = errs > 0 ? Palette.Red : Palette.Green;
            diagLog.text = CrashLog.ReadFile(file);
            Canvas.ForceUpdateCanvases();
            diagScroll.verticalNormalizedPosition = 1;
        }

        /// <summary>Back button handling for screens the menus manage themselves.</summary>
        public bool HandleBack()
        {
            if (Current != MenuId.Diagnostics) return false;
            Show(MenuId.Options);
            return true;
        }

        void RefreshOptions()
        {
            UiFactory.SetButtonLabel(sfxButton, "Sound Effects: " + (Settings.SoundEffects ? "ON" : "OFF"));
            UiFactory.SetButtonColor(sfxButton, Settings.SoundEffects ? Palette.Green : Palette.Gray);
            UiFactory.SetButtonLabel(musicButton, "Music: " + (Settings.Music ? "ON" : "OFF"));
            UiFactory.SetButtonColor(musicButton, Settings.Music ? Palette.Green : Palette.Gray);
            UiFactory.SetButtonLabel(resetButton, resetArmed ? "Tap again to erase!" : "Reset High Scores");
        }

        void BuildGameOver()
        {
            var c = Card(MenuId.GameOver, 880);
            ((VerticalLayoutGroup)c.GetComponent<LayoutGroup>()).spacing = 18;
            goTitle = UiFactory.LayoutText(c, "Game Over", 90, Palette.Purple, 120, false);
            goTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            goMessage = UiFactory.LayoutText(c, "", 46, Palette.Ink, 120);
            goScore = UiFactory.LayoutText(c, "0", 110, Palette.Ink, 130);
            goStats = UiFactory.LayoutText(c, "", 40, Palette.Gray, 60);
            UiFactory.Spacer(c, 4);
            UiFactory.MenuButton(c, "Play Again", Palette.Green, actions.Play, 60, 150);
            UiFactory.MenuButton(c, "High Scores", Palette.Blue, actions.OpenHighScores);
            UiFactory.MenuButton(c, "Home", Palette.Orange, actions.GoHome);
        }

        void BuildHighScores()
        {
            var c = Card(MenuId.HighScores, 900);
            ((VerticalLayoutGroup)c.GetComponent<LayoutGroup>()).spacing = 10;
            UiFactory.LayoutText(c, UiFactory.Rainbow("High Scores"), 84, Color.white, 110, true);
            var list = UiFactory.Rect("List", c);
            var v = list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8;
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            scoresList = list;
            UiFactory.Spacer(c, 10);
            UiFactory.MenuButton(c, "Back", Palette.Orange, actions.Back);
        }

        void RefreshHighScores()
        {
            foreach (Transform child in scoresList) Destroy(child.gameObject);
            highlightRows.Clear();
            var entries = store.Entries;
            for (int i = 0; i < HighScoreStore.MaxEntries; i++)
            {
                bool has = i < entries.Count;
                bool hl = has && i == highlightRank;
                var rowImg = UiFactory.Panel("Row" + i, scoresList,
                    hl ? Palette.Gold : i % 2 == 0 ? new Color32(0xF1, 0xEC, 0xFF, 0xFF) : new Color32(0xFF, 0xF4, 0xFA, 0xFF), 0.5f);
                var le = rowImg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 66;
                var rt = rowImg.rectTransform;
                Color ink = hl ? Color.white : Palette.Ink;

                Col(rt, $"{i + 1}.", 0f, 0.14f, TextAnchor.MiddleCenter, i < 3 && has ? Medal(i) : ink, hl);
                Col(rt, has ? entries[i].score.ToString("N0") : "-", 0.14f, 0.5f, TextAnchor.MiddleRight, ink, hl);
                Col(rt, has ? "Lv " + entries[i].level : "", 0.52f, 0.7f, TextAnchor.MiddleCenter, ink, hl, 32);
                Col(rt, has ? (hl ? "NEW!" : entries[i].date) : "", 0.7f, 0.98f, TextAnchor.MiddleCenter, ink, hl, 30);
                if (hl) highlightRows.Add(rt);
            }
        }

        static Color Medal(int i) => i == 0 ? new Color32(0xF5, 0xB3, 0x00, 0xFF)
            : i == 1 ? new Color32(0x9A, 0xA4, 0xB5, 0xFF) : new Color32(0xCD, 0x7F, 0x32, 0xFF);

        static void Col(RectTransform row, string text, float x0, float x1, TextAnchor anchor, Color color, bool outline, int size = 40)
        {
            var t = UiFactory.Text("Col", row, text, size, color, anchor, outline);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(x0, 0);
            rt.anchorMax = new Vector2(x1, 1);
            rt.offsetMin = new Vector2(10, 0);
            rt.offsetMax = new Vector2(-10, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ---------- show / update ----------

        public void Show(MenuId id)
        {
            Current = id;
            foreach (var kv in cards) kv.Value.gameObject.SetActive(kv.Key == id);
            titleFooter.SetActive(id == MenuId.Title);
            dimmer.gameObject.SetActive(id == MenuId.Pause || id == MenuId.GameOver ||
                                        ((id == MenuId.Options || id == MenuId.HighScores || id == MenuId.Diagnostics) && dimBehind));

            switch (id)
            {
                case MenuId.Name:
                    nameInput.text = Settings.PlayerName;
                    break;
                case MenuId.Title:
                    titleGreeting.text = Settings.HasName ? $"Hi, {Settings.PlayerName}!" : "Hi there!";
                    break;
                case MenuId.Options:
                    resetArmed = false;
                    RefreshOptions();
                    break;
                case MenuId.HighScores:
                    RefreshHighScores();
                    break;
                case MenuId.Diagnostics:
                    RefreshDiagnostics();
                    break;
            }
            if (cards.TryGetValue(id, out var card))
                LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        bool dimBehind;
        /// <summary>Dim the game when Options/High Scores open on top of a game.</summary>
        public void SetDimBehind(bool on) => dimBehind = on;

        public void SetHighlightRank(int rank) => highlightRank = rank;

        public void ShowGameOver(GameOverInfo info)
        {
            if (info.NewHighScore)
            {
                goTitle.text = UiFactory.Rainbow("NEW HIGH SCORE!");
                goTitle.fontSize = 84;
                goTitle.color = Color.white;
                AddOutlineOnce(goTitle);
            }
            else
            {
                goTitle.text = "Game Over";
                goTitle.fontSize = 90;
                goTitle.color = Palette.Purple;
            }
            goMessage.text = info.Message;
            goScore.text = info.Score.ToString("N0");
            goScore.color = info.NewHighScore ? Palette.Orange : Palette.Ink;
            goStats.text = $"Level {info.Level}  •  {info.Lines} lines  •  Best {info.Best:N0}";
            Show(MenuId.GameOver);
        }

        static void AddOutlineOnce(Text t)
        {
            if (t.GetComponent<Outline>() == null) UiFactory.AddOutline(t.gameObject, new Color(0.16f, 0.08f, 0.32f, 0.9f), 4);
        }

        void Update()
        {
            if (Current == MenuId.HighScores)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                foreach (var r in highlightRows)
                {
                    var img = r.GetComponent<Image>();
                    img.color = Color.Lerp(Palette.Gold, Palette.Orange, p);
                    float s = 1 + 0.02f * p;
                    r.localScale = new Vector3(s, s, 1);
                }
            }
            if (Current == MenuId.GameOver && goScore.color != Palette.Ink)
            {
                float s = 1 + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
                goScore.rectTransform.localScale = new Vector3(s, s, 1);
            }
        }
    }

    /// <summary>Gentle up-and-down bobbing.</summary>
    public class Bob : MonoBehaviour
    {
        public float Phase;
        public float Height = 14;
        Vector2 start;
        bool init;

        void Update()
        {
            var rt = (RectTransform)transform;
            if (!init) { start = rt.anchoredPosition; init = true; }
            float t = Time.unscaledTime * 3f + Phase;
            rt.anchoredPosition = start + new Vector2(0, Mathf.Abs(Mathf.Sin(t)) * Height);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t) * 6f);
        }
    }
}
