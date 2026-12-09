using System.Collections.Generic;
using System.Reflection;
using BlockBuddies.Core;
using BlockBuddies.Game;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Helps take Play Store screenshots of real gameplay in Play Mode, driven from the Unity CLI
/// (unity command script eval "StoreScreenshots.X(...)"). It plays genuine moves through GameRules
/// (rotate, shift, hard drop, hold), exactly what a player's buttons do; it never edits the board directly.
///
///   SetResolution(1080, 1920)   Game view size for the capture (phone portrait), via PlayModeWindow
///   Autoplay(n, keepWell)       places up to n pieces with a simple placement search; keepWell leaves the
///                               rightmost column empty and avoids clears, to build a stack for a big clear
///   ClearLines()                drops the current piece where it clears the most rows
///   PauseAfter(seconds)         pauses the Editor after a real-time delay, to freeze a moment for capture
///
/// Don't let a scripted game reach Game Over: it would submit a score to the Editor's own high score list.
/// Stop Play Mode instead.
/// </summary>
public static class StoreScreenshots
{
    public static void SetResolution(int width, int height) =>
        PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, $"Store {width}x{height}");

    public static string Resolution()
    {
        PlayModeWindow.GetRenderingResolution(out uint w, out uint h);
        return $"{w}x{h}";
    }

    static GameRules Rules()
    {
        var gc = Object.FindAnyObjectByType<GameController>();
        if (gc == null) return null;
        return (GameRules)typeof(GameController).GetField("rules", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(gc);
    }

    public static string Status()
    {
        var r = Rules();
        if (r == null) return "no game";
        int top = 0;
        for (int x = 0; x < Board.Width; x++)
            for (int y = Board.Height - 1; y >= 0; y--)
                if (r.Board[x, y] != 0) { top = Mathf.Max(top, y + 1); break; }
        return $"piece={(r.HasPiece ? r.Current.ToString() : "-")} held={r.HeldPiece?.ToString() ?? "-"} score={r.Score} " +
               $"lines={r.Lines} level={r.Level} stack={top} clearing={r.IsClearing} over={r.IsGameOver}";
    }

    public static bool Hold() => Rules()?.Hold() ?? false;

    /// <summary>Places up to <paramref name="count"/> pieces; stops early while rows are clearing (they need frames).</summary>
    public static string Autoplay(int count, bool keepWell, int maxStack = 12)
    {
        var r = Rules();
        if (r == null) return "no game";
        int placed = 0;
        while (placed < count && r.HasPiece && !r.IsClearing && !r.IsGameOver)
        {
            if (keepWell && StackHeight(r.Board) >= maxStack) break;
            var best = Best(r, keepWell, preferClears: false);
            if (best.rot < 0) break;
            Execute(r, best.rot, best.x);
            placed++;
        }
        return $"placed {placed}; " + Status();
    }

    /// <summary>Drops the current piece where it clears the most rows. Returns the rows cleared (0 if none possible).</summary>
    public static int ClearLines()
    {
        var r = Rules();
        if (r == null || !r.HasPiece) return 0;
        var best = Best(r, keepWell: false, preferClears: true);
        if (best.rot < 0 || best.lines == 0) return 0;
        Execute(r, best.rot, best.x);
        return best.lines;
    }

    /// <summary>Pauses the Editor (freezing Play Mode) once <paramref name="seconds"/> of real time have passed.</summary>
    public static void PauseAfter(float seconds)
    {
        double at = EditorApplication.timeSinceStartup + seconds;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at) return;
            EditorApplication.update -= Tick;
            EditorApplication.isPaused = true;
        }
        EditorApplication.update += Tick;
    }

    /// <summary>
    /// Saves the Game view at its full rendering resolution once <paramref name="seconds"/> of real time have passed
    /// (the CLI's capture command scales to the window size). The file is written at the end of that frame.
    /// </summary>
    public static void CaptureAfter(float seconds, string path)
    {
        double at = EditorApplication.timeSinceStartup + seconds;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at) return;
            EditorApplication.update -= Tick;
            ScreenCapture.CaptureScreenshot(path);
        }
        EditorApplication.update += Tick;
    }

    // ---------------- placement search ----------------

    static void Execute(GameRules r, int rot, int x)
    {
        for (int i = 0; i < 4 && r.Rotation != rot; i++) r.RotateClockwise();
        for (int i = 0; i < 12 && r.X > x; i++) if (!r.MoveLeft()) break;
        for (int i = 0; i < 12 && r.X < x; i++) if (!r.MoveRight()) break;
        r.HardDrop();
    }

    static (int rot, int x, int lines, double score) Best(GameRules r, bool keepWell, bool preferClears)
    {
        var board = r.Board;
        var best = (rot: -1, x: 0, lines: 0, score: double.MinValue);
        var cells = new List<BlockBuddies.Core.Cell>();
        for (int rot = 0; rot < 4; rot++)
        for (int x = -4; x < Board.Width + 4; x++)
        {
            int y = r.Y;
            if (!board.Fits(r.Current, rot, x, y) || !Reachable(board, r.Current, rot, r.X, x, y)) continue;
            while (board.Fits(r.Current, rot, x, y - 1)) y--;

            var copy = Copy(board);
            copy.Place(r.Current, rot, x, y, 1);
            Board.GetPieceCells(r.Current, rot, x, y, cells);
            bool inWell = false;
            foreach (var c in cells) if (c.X == Board.Width - 1) inWell = true;

            var full = new List<int>();
            copy.FindFullRows(full);
            int lines = full.Count;
            copy.RemoveRows(full);

            double score = -0.51 * AggregateHeight(copy) - 0.36 * Holes(copy) - 0.18 * Bumpiness(copy) + 0.76 * lines;
            if (keepWell && (inWell || lines > 0)) score -= 100;
            if (preferClears) score += 10 * lines;
            if (score > best.score) best = (rot, x, lines, score);
        }
        return best;
    }

    /// <summary>True when the piece can slide sideways at row y from its current column to x.</summary>
    static bool Reachable(Board b, PieceType t, int rot, int fromX, int toX, int y)
    {
        int step = toX >= fromX ? 1 : -1;
        for (int x = fromX; x != toX; x += step)
            if (!b.Fits(t, rot, x, y)) return false;
        return true;
    }

    static Board Copy(Board b)
    {
        var c = new Board();
        for (int x = 0; x < Board.Width; x++)
            for (int y = 0; y < Board.Height; y++)
                c[x, y] = b[x, y];
        return c;
    }

    static int ColumnHeight(Board b, int x)
    {
        for (int y = Board.Height - 1; y >= 0; y--) if (b[x, y] != 0) return y + 1;
        return 0;
    }

    static int StackHeight(Board b)
    {
        int h = 0;
        for (int x = 0; x < Board.Width; x++) h = Mathf.Max(h, ColumnHeight(b, x));
        return h;
    }

    static int AggregateHeight(Board b)
    {
        int sum = 0;
        for (int x = 0; x < Board.Width; x++) sum += ColumnHeight(b, x);
        return sum;
    }

    static int Holes(Board b)
    {
        int holes = 0;
        for (int x = 0; x < Board.Width; x++)
        {
            int h = ColumnHeight(b, x);
            for (int y = 0; y < h; y++) if (b[x, y] == 0) holes++;
        }
        return holes;
    }

    static int Bumpiness(Board b)
    {
        int sum = 0;
        for (int x = 0; x < Board.Width - 1; x++) sum += Mathf.Abs(ColumnHeight(b, x) - ColumnHeight(b, x + 1));
        return sum;
    }
}
