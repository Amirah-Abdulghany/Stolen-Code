using UnityEngine;

public class Conversation
{
    public readonly string speaker;
    readonly string[] lines;
    readonly System.Action onFinished;
    readonly int openedOnFrame;
    int index;

    public Conversation(string speaker, string[] lines, System.Action onFinished)
    {
        this.speaker = speaker;
        this.lines = lines;
        this.onFinished = onFinished;
        openedOnFrame = Time.frameCount;
    }

    public bool IsFinished
    {
        get { return index >= lines.Length; }
    }

    public void HandleInput()
    {
        if (Time.frameCount == openedOnFrame || IsFinished) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            Next();
    }

    public void Next()
    {
        if (IsFinished) return;

        index++;
        SoundFx.Click();
        if (IsFinished && onFinished != null)
            onFinished();
    }

    public void Draw()
    {
        if (IsFinished) return;

        float width = Mathf.Min(860, Screen.width - 40);
        float textHeight = GameUI.TextHeight(lines[index], 20, width - 40);
        float height = textHeight + 95;
        Rect area = new Rect((Screen.width - width) / 2, Screen.height - height - 30, width, height);

        GameUI.Panel(area, GameUI.Cyan);
        GameUI.Text(new Rect(area.x + 20, area.y + 12, width - 40, 28), speaker, 20, GameUI.Cyan, TextAnchor.UpperLeft, true);
        GameUI.Text(new Rect(area.x + 20, area.y + 44, width - 40, textHeight), lines[index], 20, Color.white);

        string next = (index + 1) + "/" + lines.Length + "   [E] continue";
        if (GameUI.Button(new Rect(area.xMax - 250, area.yMax - 42, 230, 32), next, 14))
            Next();
    }
}
