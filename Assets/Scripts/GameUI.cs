using System.Collections.Generic;
using UnityEngine;

// What the player picked on an end screen.
public enum EndChoice { None, PlayAgain, NextLevel, MainMenu }

// Shared on-screen drawing for Levels 2 and 3 (call these from OnGUI only).
// Keeps every window, heart counter and timer looking the same.
public static class GameUI
{
    public static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.13f, 0.95f);
    public static readonly Color Green = new Color(0.3f, 1f, 0.45f);
    public static readonly Color Red = new Color(1f, 0.3f, 0.3f);
    public static readonly Color Yellow = new Color(1f, 0.85f, 0.3f);
    public static readonly Color Cyan = new Color(0.4f, 0.9f, 1f);
    public static readonly Color Grey = new Color(0.65f, 0.7f, 0.78f);

    static Texture2D white;

    // ------------------------------------------------------------------
    // Building blocks
    // ------------------------------------------------------------------

    public static GUIStyle Style(int size, Color color, TextAnchor anchor, bool bold)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.normal.textColor = color;
        style.alignment = anchor;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.wordWrap = true;
        style.richText = true; // lets us write <b>bold</b> or <color=#ff5555>red</color> in text
        return style;
    }

    public static void Text(Rect area, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
    {
        GUI.Label(area, text, Style(size, color, anchor, bold));
    }

    // How tall a piece of text will be when wrapped inside the given width.
    public static float TextHeight(string text, int size, float width)
    {
        return Style(size, Color.white, TextAnchor.UpperLeft, false).CalcHeight(new GUIContent(text), width);
    }

    public static bool Button(Rect area, string text, int size = 18)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.fontSize = size;
        style.fontStyle = FontStyle.Bold;
        style.wordWrap = true;
        style.richText = true;

        bool pressed = GUI.Button(area, text, style);
        if (pressed) SoundFx.Click();
        return pressed;
    }

    // A plain coloured rectangle.
    public static void Fill(Rect area, Color color)
    {
        if (white == null)
        {
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
        }
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, white);
        GUI.color = old;
    }

    // A dark window with a thin coloured line on top.
    public static void Panel(Rect area, Color accent)
    {
        Fill(area, PanelColor);
        Fill(new Rect(area.x, area.y, area.width, 4), accent);
    }

    public static Rect Centered(float width, float height)
    {
        width = Mathf.Min(width, Screen.width - 20);
        height = Mathf.Min(height, Screen.height - 20);
        return new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
    }

    // ------------------------------------------------------------------
    // HUD pieces
    // ------------------------------------------------------------------

    public static void Hearts(int current, int max)
    {
        string hearts = "";
        for (int i = 0; i < max; i++)
            hearts += i < current ? " ♥" : " ♡";

        Rect area = new Rect(20, 20, 230, 45);
        Fill(area, PanelColor);
        Text(area, "Health:" + hearts, 22, current > 1 ? new Color(1f, 0.45f, 0.45f) : Red, TextAnchor.MiddleCenter, true);
    }

    public static void Objective(string text)
    {
        float width = Mathf.Min(460, Screen.width * 0.32f);
        float height = TextHeight(text, 16, width - 24) + 20;
        Rect area = new Rect(Screen.width - width - 20, 20, width, height);
        Panel(area, Cyan);
        Text(new Rect(area.x + 12, area.y + 10, width - 24, height - 10), text, 16, Color.white);
    }

    // The big countdown at the top. Flashes red when time is running low.
    public static void Countdown(string label, GameTimer timer)
    {
        bool low = timer.IsRunningLow;
        bool flash = low && Mathf.Repeat(Time.time, 0.5f) < 0.25f;

        Rect area = new Rect(Screen.width / 2 - 170, 15, 340, 78);
        Fill(area, flash ? new Color(0.55f, 0f, 0f, 0.95f) : PanelColor);
        Text(new Rect(area.x, area.y + 6, area.width, 22), label, 15, low ? Red : Grey, TextAnchor.UpperCenter, true);
        Text(new Rect(area.x, area.y + 26, area.width, 50), timer.Display, 38, low ? Red : Color.white, TextAnchor.UpperCenter, true);
    }

    // A red glow over the whole screen. strength 0 = invisible, 1 = very red.
    public static void RedPulse(float strength)
    {
        if (strength <= 0) return;
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(1f, 0f, 0f, 0.25f * strength));
    }

    public static void Crosshair()
    {
        Text(new Rect(Screen.width / 2 - 15, Screen.height / 2 - 15, 30, 30), "+", 26, Color.white, TextAnchor.MiddleCenter, true);
    }

    // "[E] Hack terminal" under the crosshair.
    public static void Prompt(string text)
    {
        Rect area = new Rect(Screen.width / 2 - 230, Screen.height / 2 + 40, 460, 42);
        Fill(area, PanelColor);
        Text(area, text, 18, Yellow, TextAnchor.MiddleCenter, true);
    }

    // ------------------------------------------------------------------
    // Short messages ("Channel cut! +10s") that fade away on their own
    // ------------------------------------------------------------------

    static string toastText = "";
    static Color toastColor = Color.white;
    static float toastHideTime;

    public static void ShowToast(string text, Color color, float seconds = 3.5f)
    {
        toastText = text;
        toastColor = color;
        toastHideTime = Time.time + seconds;
    }

    public static void ClearToast()
    {
        toastHideTime = 0;
    }

    public static void DrawToast()
    {
        if (Time.time > toastHideTime) return;

        float width = Mathf.Min(760, Screen.width - 40);
        float height = TextHeight(toastText, 20, width - 30) + 18;
        Rect area = new Rect((Screen.width - width) / 2, 105, width, height);
        Panel(area, toastColor);
        Text(new Rect(area.x + 15, area.y + 10, width - 30, height - 10), toastText, 20, toastColor, TextAnchor.UpperCenter, true);
    }

    // ------------------------------------------------------------------
    // Notebook (Tab) and end screens
    // ------------------------------------------------------------------

    public static void Notebook(string title, List<string> entries)
    {
        float width = Mathf.Min(620, Screen.width - 40);
        float y = 140;
        float height = 50;
        foreach (string entry in entries)
            height += TextHeight("• " + entry, 16, width - 30) + 8;
        if (entries.Count == 0)
            height += 30;

        Rect area = new Rect(20, y - 40, width, height);
        Panel(area, Yellow);
        Text(new Rect(area.x + 15, area.y + 10, width - 30, 30), title + "   <size=13>(Tab to close)</size>", 19, Yellow, TextAnchor.UpperLeft, true);

        if (entries.Count == 0)
            Text(new Rect(area.x + 15, y, width - 30, 30), "Nothing yet. Solve puzzles to collect clues.", 16, Grey);

        foreach (string entry in entries)
        {
            float h = TextHeight("• " + entry, 16, width - 30);
            Text(new Rect(area.x + 15, y, width - 30, h), "• " + entry, 16, Color.white);
            y += h + 8;
        }
    }

    // Returns what the player clicked (or EndChoice.None while they're still reading).
    public static EndChoice EndScreen(string title, string message, Color titleColor, bool offerNextLevel)
    {
        float width = 640;
        float height = 150 + TextHeight(message, 19, width - 60) + 80;
        Rect area = Centered(width, height);
        width = area.width;

        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.55f));
        Panel(area, titleColor);
        Text(new Rect(area.x, area.y + 25, width, 60), title, 40, titleColor, TextAnchor.UpperCenter, true);
        Text(new Rect(area.x + 30, area.y + 100, width - 60, height - 180), message, 19, Color.white, TextAnchor.UpperCenter);

        float buttonY = area.y + area.height - 70;
        int buttons = offerNextLevel ? 3 : 2;
        float buttonWidth = (width - 40 - (buttons - 1) * 15) / buttons;
        float x = area.x + 20;

        if (Button(new Rect(x, buttonY, buttonWidth, 48), "Play Again"))
            return EndChoice.PlayAgain;
        x += buttonWidth + 15;

        if (offerNextLevel)
        {
            if (Button(new Rect(x, buttonY, buttonWidth, 48), "Next Level  ►"))
                return EndChoice.NextLevel;
            x += buttonWidth + 15;
        }

        if (Button(new Rect(x, buttonY, buttonWidth, 48), "Main Menu"))
            return EndChoice.MainMenu;

        return EndChoice.None;
    }
}
