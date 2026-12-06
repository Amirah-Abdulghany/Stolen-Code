using UnityEngine;

public class Puzzle
{
    public string title;
    public string question;

    public string[] choices;
    public int correctChoice;
    public string[] wrongMessages;

    public string answer;
    public string wrongMessage;

    public string hint;
    public string clue;

    public bool IsTyped
    {
        get { return choices == null || choices.Length == 0; }
    }
}

public class PuzzleWindow
{
    public enum Result { None, Solved, Wrong, WantsHint, Closed }

    public readonly Puzzle puzzle;
    public string LastWrongMessage { get; private set; }
    public bool HintVisible { get; private set; }

    readonly string hintButtonText;
    readonly bool[] alreadyTried;
    readonly int openedOnFrame;
    string typed = "";
    bool focusedTextBox;

    public PuzzleWindow(Puzzle puzzle, string hintButtonText)
    {
        this.puzzle = puzzle;
        this.hintButtonText = hintButtonText;
        alreadyTried = new bool[puzzle.IsTyped ? 0 : puzzle.choices.Length];
        openedOnFrame = Time.frameCount;
    }

    public void RevealHint()
    {
        HintVisible = true;
    }

    public Result Draw()
    {
        Event input = Event.current;
        if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
            return Result.Closed;

        float width = Mathf.Min(860, Screen.width - 40);
        float inner = width - 50;
        float questionHeight = GameUI.TextHeight(puzzle.question, 18, inner);
        float hintHeight = HintVisible ? GameUI.TextHeight("HINT: " + puzzle.hint, 17, inner) + 10 : 0;
        float answerHeight = puzzle.IsTyped ? 60 : puzzle.choices.Length * 50;
        float height = 70 + questionHeight + 15 + hintHeight + answerHeight + 70;

        Rect area = GameUI.Centered(width, height);
        GameUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.45f));
        GameUI.Panel(area, GameUI.Cyan);

        float x = area.x + 25;
        float y = area.y + 18;
        GameUI.Text(new Rect(x, y, inner, 34), puzzle.title, 22, GameUI.Cyan, TextAnchor.UpperLeft, true);
        y += 50;

        GameUI.Text(new Rect(x, y, inner, questionHeight), puzzle.question, 18, Color.white);
        y += questionHeight + 15;

        if (HintVisible)
        {
            GameUI.Text(new Rect(x, y, inner, hintHeight), "HINT: " + puzzle.hint, 17, GameUI.Yellow, TextAnchor.UpperLeft, true);
            y += hintHeight;
        }

        Result result = puzzle.IsTyped ? DrawTypedAnswer(x, y, inner, input) : DrawChoices(x, y, inner);

        float bottom = area.yMax - 55;
        if (!HintVisible && GameUI.Button(new Rect(x, bottom, 220, 38), hintButtonText, 16))
            result = Result.WantsHint;
        if (GameUI.Button(new Rect(area.xMax - 185, bottom, 160, 38), "Close  [Esc]", 16))
            result = Result.Closed;

        return result;
    }

    Result DrawChoices(float x, float y, float width)
    {
        for (int i = 0; i < puzzle.choices.Length; i++)
        {
            GUI.enabled = !alreadyTried[i];
            bool clicked = GameUI.Button(new Rect(x, y, width, 42), (i + 1) + ")  " + puzzle.choices[i], 17);
            GUI.enabled = true;
            y += 50;

            if (!clicked) continue;
            if (i == puzzle.correctChoice) return Result.Solved;

            alreadyTried[i] = true;
            LastWrongMessage = puzzle.wrongMessages != null && i < puzzle.wrongMessages.Length
                ? puzzle.wrongMessages[i]
                : "Wrong answer!";
            return Result.Wrong;
        }
        return Result.None;
    }

    Result DrawTypedAnswer(float x, float y, float width, Event input)
    {
        bool pressedEnter = input.type == EventType.KeyDown &&
                            (input.keyCode == KeyCode.Return || input.keyCode == KeyCode.KeypadEnter);

        GUIStyle box = new GUIStyle(GUI.skin.textField);
        box.fontSize = 24;
        box.alignment = TextAnchor.MiddleLeft;

        GUI.SetNextControlName("PuzzleAnswer");
        typed = GUI.TextField(new Rect(x, y, width - 170, 46), typed, 20, box);

        if (!focusedTextBox && Time.frameCount > openedOnFrame)
        {
            GUI.FocusControl("PuzzleAnswer");
            focusedTextBox = true;
        }

        bool submitted = GameUI.Button(new Rect(x + width - 155, y, 155, 46), "Submit  [Enter]", 16) || pressedEnter;
        if (!submitted || typed.Trim().Length == 0) return Result.None;

        if (Clean(typed) == Clean(puzzle.answer)) return Result.Solved;

        LastWrongMessage = string.IsNullOrEmpty(puzzle.wrongMessage) ? "Wrong answer!" : puzzle.wrongMessage;
        typed = "";
        return Result.Wrong;
    }

    static string Clean(string text)
    {
        return text.Replace(" ", "").Trim().ToLowerInvariant();
    }
}
