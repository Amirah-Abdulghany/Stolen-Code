using System.Collections.Generic;
using UnityEngine;

// LEVEL 2 - SERVER ROOM INFILTRATION
//
// The traitor slipped out through the fire exit, but he left an upload running: our
// source code is being sent to the rival company, NovaByte. The player has 3 minutes
// to hack 3 terminals and cut the upload before it reaches 100%.
//
//   * The timer IS the upload. At 00:00 the upload is complete and you lose.
//   * A wrong answer costs a heart AND speeds the upload up (time penalty).
//   * Hacking a terminal cuts one upload channel and wins back a few seconds.
//   * Every terminal gives a clue that Level 3 needs.
//
// The room builds itself when you press Play. To change things:
//   timings  -> the Inspector (select "Level 2 - Server Room" in the scene)
//   layout   -> BuildRoom() and CreateTerminals()
//   puzzles  -> UploadProcessPuzzle(), GateLogPuzzle(), UploadScriptPuzzle()
public class ServerRoomLevel : MonoBehaviour
{
    [Header("Timing (seconds)")]
    public float uploadTime = 180f;
    public float wrongAnswerPenalty = 15f;
    public float hintCost = 10f;
    public float terminalBonus = 10f;

    [Header("Health")]
    public int maxHealth = 3;

    [Header("Office props (optional - empty slots are skipped)")]
    public GameObject officeChair;
    public GameObject pcCase;
    public GameObject plant;
    public GameObject trashCan;
    public GameObject waterDispenser;

    enum Stage { Briefing, Playing, Won, Lost }
    Stage stage = Stage.Briefing;

    // Everything we need to remember about one terminal.
    class Terminal
    {
        public string name;
        public Puzzle puzzle;
        public Renderer screen;
        public Light glow;
        public TextMesh label;
        public Interactable button;
        public bool hacked;
    }

    readonly List<Terminal> terminals = new List<Terminal>();
    readonly List<string> notebook = new List<string>();
    GameTimer timer;
    int health;
    bool showNotebook;

    Terminal openTerminal;      // whose puzzle is on screen right now (null = none)
    PuzzleWindow puzzleWindow;

    string endTitle = "";
    string endMessage = "";
    int stoppedAtPercent;
    int lastWarning;            // 1 = already warned at 25%, 2 = at 50%, 3 = at 75%
    float redFlashUntil;

    // Things in the room that react to the countdown
    readonly List<Light> alarmLights = new List<Light>();
    readonly List<Renderer> leds = new List<Renderer>();
    Material ledGreen, ledBlue, ledRed, ledOff;
    float nextBlink;
    TextMesh screenStatus, screenPercent, screenTime;
    Transform progressFill;
    const float BarWidth = 5.4f;
    const float BarHeight = 2.25f;

    // ==================================================================
    // Start, Update, OnGUI
    // ==================================================================

    void Start()
    {
        health = maxHealth;
        GameUI.ClearToast();

        Transform room = BuildRoom();
        CreateTerminals(room);
        WorldKit.SpawnPlayer(new Vector3(0, 0, -4.8f), Vector3.forward, new Color(0.02f, 0.03f, 0.06f));

        timer = gameObject.AddComponent<GameTimer>();
        timer.warningSeconds = 30f;
        timer.OnTimeUp += OnUploadComplete;
        timer.OnSecondPassed += OnSecondPassed;

        PlayerLock.Freeze(); // read the briefing first
    }

    void Update()
    {
        // PlayerController locks the mouse when it starts, so while a window is open we keep it free.
        if (PlayerLock.IsFrozen) PlayerLock.Freeze();

        if (stage == Stage.Briefing && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
            StartUpload();

        if (stage == Stage.Playing && puzzleWindow == null && Input.GetKeyDown(KeyCode.Tab))
            showNotebook = !showNotebook;

        if ((stage == Stage.Won || stage == Stage.Lost) && Input.GetKeyDown(KeyCode.R))
            GameProgress.RestartCurrentLevel();

        if (stage == Stage.Playing)
            WarnAtMilestones();

        UpdateBigScreen();
        UpdateAlarmLights();
        BlinkLeds();
    }

    void OnGUI()
    {
        if (stage == Stage.Briefing)
        {
            DrawBriefing();
            return;
        }

        GameUI.Hearts(health, maxHealth);
        GameUI.Countdown("UPLOAD " + UploadPercent + "%   -   TIME LEFT", timer);
        GameUI.Objective(ObjectiveText());
        GameUI.DrawToast();
        GameUI.RedPulse(RedFlashStrength());

        if (stage == Stage.Won || stage == Stage.Lost)
        {
            DrawEndScreen();
            return;
        }

        if (puzzleWindow != null)
            DrawPuzzleWindow();
        else if (showNotebook)
            GameUI.Notebook("DETECTIVE NOTEBOOK", notebook);
    }

    // ==================================================================
    // The game rules
    // ==================================================================

    void StartUpload()
    {
        stage = Stage.Playing;
        timer.StartTimer(uploadTime);
        PlayerLock.Release();
        SoundFx.Alarm();
        GameUI.ShowToast("The upload has started! Find the 3 terminals.", GameUI.Red);
    }

    void OpenTerminal(Terminal terminal)
    {
        if (stage != Stage.Playing || terminal.hacked) return;

        openTerminal = terminal;
        puzzleWindow = new PuzzleWindow(terminal.puzzle, "Hint  (-" + hintCost + "s)");
        showNotebook = false;
        PlayerLock.Freeze();
    }

    void CloseTerminal()
    {
        openTerminal = null;
        puzzleWindow = null;
        if (stage == Stage.Playing)
            PlayerLock.Release();
    }

    void DrawPuzzleWindow()
    {
        PuzzleWindow.Result result = puzzleWindow.Draw();

        if (result == PuzzleWindow.Result.Solved)
        {
            HackTerminal(openTerminal);
        }
        else if (result == PuzzleWindow.Result.Wrong)
        {
            WrongAnswer(puzzleWindow.LastWrongMessage);
        }
        else if (result == PuzzleWindow.Result.WantsHint)
        {
            puzzleWindow.RevealHint();
            timer.RemoveTime(hintCost);
            GameUI.ShowToast("Hint bought: -" + hintCost + " seconds", GameUI.Yellow, 2f);
        }
        else if (result == PuzzleWindow.Result.Closed)
        {
            CloseTerminal();
        }
    }

    void HackTerminal(Terminal terminal)
    {
        terminal.hacked = true;
        terminal.button.canUse = false;
        terminal.glow.color = GameUI.Green;
        terminal.label.text = terminal.name + "\nCHANNEL CUT";
        terminal.label.color = GameUI.Green;
        WorldKit.SetGlow(terminal.screen, GameUI.Green);
        notebook.Add(terminal.puzzle.clue);
        CloseTerminal();

        int hacked = HackedCount();
        if (hacked == terminals.Count)
        {
            WinLevel();
            return;
        }

        timer.AddTime(terminalBonus);
        SoundFx.Success();
        GameUI.ShowToast("CHANNEL CUT!  +" + terminalBonus + "s   (" + hacked + "/" + terminals.Count +
                         " terminals hacked)\nNew clue in your notebook [Tab]", GameUI.Green);
    }

    void WrongAnswer(string message)
    {
        health--;
        redFlashUntil = Time.time + 0.6f;
        SoundFx.Error();

        if (health <= 0)
        {
            LoseLevel("LOCKED OUT",
                "Too many wrong answers. The security system locked you out of every terminal...\n" +
                "and the upload finished without you.");
            return;
        }

        GameUI.ShowToast(message + "\n-1 heart, and the upload speeds up (-" + wrongAnswerPenalty + "s)", GameUI.Red);
        timer.RemoveTime(wrongAnswerPenalty); // can end the level if time runs out
    }

    void OnUploadComplete()
    {
        LoseLevel("UPLOAD COMPLETE",
            "100%. Our source code is now sitting on NovaByte's servers.\nThe traitor wins this round...");
    }

    void WinLevel()
    {
        stage = Stage.Won;
        stoppedAtPercent = UploadPercent;
        timer.Pause();
        PlayerLock.Freeze();
        GameProgress.Unlock(3);
        GameUI.ClearToast();
        SoundFx.Victory();

        endTitle = "UPLOAD STOPPED!";
        endMessage = "You cut all three channels at " + stoppedAtPercent + "%. NovaByte got nothing.\n\n" +
                     "The fire exit only leads to the stairwell, and nobody has badged out of the building since.\n" +
                     "The thief is still inside. Security has sealed every exit.\n" +
                     "The clues from these terminals will expose him in Level 3.";
    }

    void LoseLevel(string title, string message)
    {
        if (stage != Stage.Playing) return;

        stage = Stage.Lost;
        timer.Pause();
        openTerminal = null;
        puzzleWindow = null;
        PlayerLock.Freeze();
        GameUI.ClearToast();
        SoundFx.Defeat();

        endTitle = title;
        endMessage = message;
    }

    // Ticking gets more urgent near the end.
    void OnSecondPassed(int secondsLeft)
    {
        if (stage != Stage.Playing) return;

        if (secondsLeft <= 10)
            SoundFx.UrgentBeep();
        else if (secondsLeft <= 30)
            SoundFx.Tick();

        if (secondsLeft == 30)
        {
            SoundFx.Alarm();
            GameUI.ShowToast("30 SECONDS LEFT!", GameUI.Red, 2.5f);
        }
    }

    // An alarm and a warning at 25%, 50% and 75%.
    void WarnAtMilestones()
    {
        int quarter = UploadPercent / 25;
        if (quarter <= lastWarning || quarter >= 4) return;

        lastWarning = quarter;
        SoundFx.Alarm();
        GameUI.ShowToast("WARNING: upload at " + (quarter * 25) + "%", GameUI.Yellow, 2.5f);
    }

    int UploadPercent
    {
        get { return stage == Stage.Won ? stoppedAtPercent : Mathf.FloorToInt(timer.FractionUsed * 100f); }
    }

    int HackedCount()
    {
        int count = 0;
        foreach (Terminal terminal in terminals)
            if (terminal.hacked) count++;
        return count;
    }

    string ObjectiveText()
    {
        return "Hack the 3 server terminals before the upload reaches 100%  (" +
               HackedCount() + "/" + terminals.Count + ")\n[Tab] Notebook";
    }

    float RedFlashStrength()
    {
        float strength = Time.time < redFlashUntil ? 1f : 0f;
        if (stage == Stage.Playing && timer.TimeLeft <= 10f)
            strength = Mathf.Max(strength, 0.3f + 0.3f * Mathf.Sin(Time.time * 10f));
        return strength;
    }

    // ==================================================================
    // Screens
    // ==================================================================

    void DrawBriefing()
    {
        string text =
            "The traitor ran up to the server room... then slipped out through the fire exit into the stairwell.\n" +
            "But he left an upload running. It is sending <b>our source code</b> to the rival company, NovaByte.\n\n" +
            "<b>Stop it before it reaches 100%.</b>\n\n" +
            "•  Find the <b>3 terminals</b> and hack them. Each one cuts an upload channel (+" + terminalBonus + "s).\n" +
            "•  Wrong answer = <color=#ff6666>-1 heart</color> and the upload speeds up (-" + wrongAnswerPenalty + "s).\n" +
            "•  Stuck? Buy a hint for " + hintCost + " seconds.\n" +
            "•  The clock does <b>not</b> stop while you think.\n\n" +
            "<color=#99aabb>[WASD] move    [Mouse] look    [E] hack    [Tab] notebook</color>";

        float width = 780;
        float height = 140 + GameUI.TextHeight(text, 19, width - 60) + 80;
        Rect area = GameUI.Centered(width, height);

        GameUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.6f));
        GameUI.Panel(area, GameUI.Red);
        GameUI.Text(new Rect(area.x, area.y + 20, area.width, 30), "LEVEL 2", 18, GameUI.Grey, TextAnchor.UpperCenter, true);
        GameUI.Text(new Rect(area.x, area.y + 45, area.width, 50), "SERVER ROOM INFILTRATION", 34, GameUI.Red, TextAnchor.UpperCenter, true);
        GameUI.Text(new Rect(area.x + 30, area.y + 115, area.width - 60, height - 200), text, 19, Color.white);

        if (GameUI.Button(new Rect(area.x + area.width / 2 - 150, area.yMax - 70, 300, 50), "START  [Enter]", 20))
            StartUpload();
    }

    void DrawEndScreen()
    {
        Color color = stage == Stage.Won ? GameUI.Green : GameUI.Red;
        EndChoice choice = GameUI.EndScreen(endTitle, endMessage, color, stage == Stage.Won);

        if (choice == EndChoice.PlayAgain) GameProgress.RestartCurrentLevel();
        if (choice == EndChoice.NextLevel) GameProgress.LoadLevel(3);
        if (choice == EndChoice.MainMenu) GameProgress.LoadMainMenu();
    }

    // ==================================================================
    // The puzzles (edit the text here)
    // ==================================================================

    Puzzle UploadProcessPuzzle()
    {
        Puzzle puzzle = new Puzzle();
        puzzle.title = "TERMINAL 1 - UPLOAD PROCESS";
        puzzle.question =
            "The upload is hiding among normal programs. Kill it by typing its PID (process ID).\n\n" +
            "PID 1408   |   antivirus.exe   |   CPU 2%    |   network 0.1 MB/s\n" +
            "PID 2231   |   svchost.exe     |   CPU 1%    |   network 0.0 MB/s\n" +
            "PID 4012   |   chrome.exe      |   CPU 6%    |   network 0.4 MB/s\n" +
            "PID 6660   |   sys_backup.exe  |   CPU 47%   |   network 38.2 MB/s\n" +
            "PID 7315   |   spotify.exe     |   CPU 3%    |   network 0.2 MB/s\n\n" +
            "Type the PID to kill:";
        puzzle.answer = "6660";
        puzzle.wrongMessage = "Process killed... but the upload is still running. Wrong process!";
        puzzle.hint = "An upload sends a LOT of data. Which program has a huge network number?";
        puzzle.clue = "UPLOAD PROCESS: 'sys_backup.exe' was started at 23:55 using IT admin Karim Nabil's account (k.nabil).";
        return puzzle;
    }

    Puzzle GateLogPuzzle()
    {
        Puzzle puzzle = new Puzzle();
        puzzle.title = "TERMINAL 2 - GATE ACCESS LOG";
        puzzle.question =
            "The building's gate log is locked with a PIN.\n" +
            "A sticky note on the monitor says:   PIN = 101101  (binary)\n\n" +
            "Type the PIN as a normal number.\n\n" +
            "Binary place values:     32    16    8    4    2    1";
        puzzle.answer = "45";
        puzzle.wrongMessage = "ACCESS DENIED. The firewall noticed you!";
        puzzle.hint = "Add the place values wherever there's a 1:  32 + 8 + 4 + 1";
        puzzle.clue = "GATE LOG: Karim Nabil badged OUT at 18:04 and hasn't come back. " +
                      "Omar, Youssef and Hany never left the building.";
        return puzzle;
    }

    Puzzle UploadScriptPuzzle()
    {
        Puzzle puzzle = new Puzzle();
        puzzle.title = "TERMINAL 3 - UPLOAD SCRIPT";
        puzzle.question =
            "The thief's upload script is running on this server:\n\n" +
            "      while (uploaded < totalSize)\n" +
            "      {\n" +
            "            SendChunk();\n" +
            "            uploaded = uploaded + chunkSize;\n" +
            "      }\n\n" +
            "Change ONE line to stop the upload right now:";
        puzzle.choices = new string[]
        {
            "uploaded = uploaded + chunkSize;     ->     uploaded = uploaded + chunkSize * 2;",
            "while (uploaded < totalSize)     ->     while (uploaded > totalSize)",
            "SendChunk();     ->     SendChunk(); SendChunk();"
        };
        puzzle.correctChoice = 1;
        puzzle.wrongMessages = new string[]
        {
            "You doubled the chunk size. The upload just got FASTER!",
            "",
            "Now it sends two chunks every loop. The upload just got FASTER!"
        };
        puzzle.hint = "The upload isn't finished, so 'uploaded' is smaller than 'totalSize'. Which loop condition is FALSE right away?";
        puzzle.clue = "CAMERA ARCHIVE, 23:50 - Kitchen: Omar on his laptop. Print room: Hany fixing the printer. " +
                      "Meeting Room B: lights OFF, nobody inside. Server corridor: a man in a grey hoodie, face hidden.";
        return puzzle;
    }

    // ==================================================================
    // Building the room
    // ==================================================================

    Transform BuildRoom()
    {
        WorldKit.SetMood(new Color(0.11f, 0.13f, 0.19f), new Color(0.02f, 0.03f, 0.06f), 0.02f);

        Transform room = new GameObject("Server Room").transform;
        Material floor = WorldKit.Paint(new Color(0.17f, 0.18f, 0.21f));
        Material walls = WorldKit.Paint(new Color(0.23f, 0.25f, 0.29f));
        Material ceiling = WorldKit.Paint(new Color(0.1f, 0.1f, 0.12f));
        Material metal = WorldKit.Paint(new Color(0.06f, 0.06f, 0.07f));
        WorldKit.Room(room, 16, 12, 3.2f, floor, walls, ceiling);

        // Raised-floor tiles: thin dark lines every metre.
        Material tileLine = WorldKit.Paint(new Color(0.09f, 0.09f, 0.11f));
        for (int x = -7; x <= 7; x++)
            WorldKit.Decoration("Tile line", new Vector3(x, 0.003f, 0), new Vector3(0.03f, 0.006f, 12f), tileLine, room);
        for (int z = -5; z <= 5; z++)
            WorldKit.Decoration("Tile line", new Vector3(0, 0.003f, z), new Vector3(16f, 0.006f, 0.03f), tileLine, room);

        // Server racks: two rows, with a walkway in the middle (x = -1.5 .. 1.5).
        ledGreen = WorldKit.Glow(new Color(0.2f, 1f, 0.4f), 2.5f);
        ledBlue = WorldKit.Glow(new Color(0.3f, 0.6f, 1f), 2.5f);
        ledRed = WorldKit.Glow(new Color(1f, 0.15f, 0.1f), 2.5f);
        ledOff = WorldKit.Paint(new Color(0.04f, 0.04f, 0.05f));
        float[] rowZ = { -0.8f, 2.4f };
        float[] rackX = { -6, -5, -4, -3, -2, 2, 3, 4, 5, 6 };
        foreach (float z in rowZ)
            foreach (float x in rackX)
                BuildRack(room, new Vector3(x, 0, z), metal);

        BuildBigScreen(room, metal);

        // Fire exit on the east wall - the way the traitor escaped.
        WorldKit.Box("Fire Exit Door", new Vector3(7.95f, 1.05f, 4.4f), new Vector3(0.1f, 2.1f, 1.1f), WorldKit.Paint(new Color(0.15f, 0.3f, 0.2f)), room);
        WorldKit.Decoration("Exit Sign", new Vector3(7.95f, 2.45f, 4.4f), new Vector3(0.06f, 0.25f, 0.7f), WorldKit.Glow(new Color(0.1f, 1f, 0.3f), 1.5f), room);
        WorldKit.Label("EXIT", new Vector3(7.9f, 2.45f, 4.4f), Vector3.right, 0.18f, Color.white, room);

        // Lighting: dim blue work lights + red alarm lights that pulse.
        Color workLight = new Color(0.6f, 0.75f, 1f);
        WorldKit.PointLight(new Vector3(0, 3f, -4f), workLight, 1.3f, 9f, room, true);
        WorldKit.PointLight(new Vector3(-5f, 3f, -3.5f), workLight, 0.9f, 7f, room, true);
        WorldKit.PointLight(new Vector3(5f, 3f, -3.5f), workLight, 0.9f, 7f, room, true);
        WorldKit.PointLight(new Vector3(0, 3f, 1f), workLight, 0.8f, 7f, room, true);
        WorldKit.PointLight(new Vector3(-5f, 3f, 4.5f), workLight, 0.9f, 7f, room, true);
        WorldKit.PointLight(new Vector3(5f, 3f, 4.5f), workLight, 0.9f, 7f, room, true);

        Vector3[] alarmSpots = { new Vector3(-4f, 3f, 0.8f), new Vector3(4f, 3f, 0.8f), new Vector3(0, 3f, 4.5f) };
        foreach (Vector3 spot in alarmSpots)
        {
            WorldKit.Decoration("Alarm Beacon", spot + Vector3.up * 0.12f, new Vector3(0.25f, 0.12f, 0.25f), ledRed, room);
            alarmLights.Add(WorldKit.PointLight(spot, new Color(1f, 0.1f, 0.05f), 0f, 9f, room));
        }

        // Office props (only if their slots are filled in the Inspector).
        WorldKit.Prop(waterDispenser, new Vector3(-7.4f, 0, -5.2f), Vector3.right, room);
        WorldKit.Prop(trashCan, new Vector3(-6.4f, 0, -5.5f), Vector3.right, room);
        WorldKit.Prop(plant, new Vector3(7.3f, 0, -5.3f), Vector3.left, room);
        WorldKit.Prop(plant, new Vector3(7.3f, 0, 5.4f), Vector3.left, room);
        WorldKit.Prop(pcCase, new Vector3(-7.5f, 0, 1.9f), Vector3.right, room);
        WorldKit.Prop(pcCase, new Vector3(7.5f, 0, -0.3f), Vector3.left, room);
        WorldKit.Prop(pcCase, new Vector3(-6.2f, 0, 5.5f), Vector3.back, room);
        WorldKit.Prop(officeChair, new Vector3(6.4f, 0, 1.9f), new Vector3(1, 0, -1), room);

        return room;
    }

    // One server rack: a tall black cabinet with blinking lights on the front (south side).
    void BuildRack(Transform room, Vector3 floorSpot, Material metal)
    {
        WorldKit.Box("Server Rack", floorSpot + new Vector3(0, 1.1f, 0), new Vector3(0.9f, 2.2f, 1f), metal, room);

        Material bay = WorldKit.Paint(new Color(0.13f, 0.13f, 0.15f));
        float front = floorSpot.z - 0.51f;
        for (int row = 0; row < 6; row++)
        {
            float y = 0.45f + row * 0.3f;
            WorldKit.Decoration("Drive Bay", new Vector3(floorSpot.x + 0.1f, y, front), new Vector3(0.5f, 0.1f, 0.02f), bay, room);

            for (int i = 0; i < 2; i++)
            {
                GameObject led = WorldKit.Decoration("LED", new Vector3(floorSpot.x - 0.3f + i * 0.1f, y, front - 0.005f),
                                                     new Vector3(0.05f, 0.03f, 0.02f), ledGreen, room);
                leds.Add(led.GetComponent<Renderer>());
            }
        }
    }

    // The big wall screen that shows the upload progress.
    void BuildBigScreen(Transform room, Material metal)
    {
        WorldKit.Decoration("Big Screen Frame", new Vector3(0, 2.05f, 5.94f), new Vector3(6.4f, 2.0f, 0.1f), metal, room);
        WorldKit.Decoration("Big Screen", new Vector3(0, 2.05f, 5.88f), new Vector3(6.2f, 1.8f, 0.02f), WorldKit.Glow(new Color(0.08f, 0.02f, 0.02f), 1f), room);

        Vector3 north = Vector3.forward; // the player reads it looking north
        screenStatus = WorldKit.Label("!!  UPLOAD IN PROGRESS  !!", new Vector3(0, 2.8f, 5.84f), north, 0.22f, GameUI.Red, room);
        WorldKit.Label("source_code_FINAL.zip   >>>   NovaByte Labs (185.62.11.9)", new Vector3(0, 2.52f, 5.84f), north, 0.12f, GameUI.Grey, room);
        WorldKit.Decoration("Progress Bar", new Vector3(0, BarHeight, 5.86f), new Vector3(BarWidth + 0.1f, 0.3f, 0.01f), WorldKit.Paint(new Color(0.15f, 0.02f, 0.02f)), room);
        progressFill = WorldKit.Decoration("Progress Fill", new Vector3(0, BarHeight, 5.85f), new Vector3(0.01f, 0.22f, 0.01f), ledRed, room).transform;
        screenPercent = WorldKit.Label("0%", new Vector3(0, 1.85f, 5.84f), north, 0.32f, Color.white, room);
        screenTime = WorldKit.Label("--:--", new Vector3(0, 1.5f, 5.84f), north, 0.15f, GameUI.Grey, room);
    }

    // A terminal: a desk with a glowing monitor, a label above it and a puzzle inside.
    void AddTerminal(Transform room, string name, string subtitle, Vector3 floorSpot, Vector3 facing, Puzzle puzzle)
    {
        // A holder turned so its forward (+Z) points the way the screen faces.
        Transform holder = new GameObject(name).transform;
        holder.SetParent(room, false);
        holder.position = floorSpot;
        holder.rotation = Quaternion.LookRotation(facing);

        Material body = WorldKit.Paint(new Color(0.2f, 0.22f, 0.26f));
        WorldKit.Box("Desk", new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1f, 0.7f), body, holder);
        WorldKit.Box("Monitor", new Vector3(0, 1.45f, -0.15f), new Vector3(1f, 0.65f, 0.08f), body, holder);
        GameObject screen = WorldKit.Decoration("Screen", new Vector3(0, 1.45f, -0.105f), new Vector3(0.92f, 0.57f, 0.01f), WorldKit.Glow(GameUI.Red, 1.2f), holder);
        WorldKit.Decoration("Keyboard", new Vector3(0, 1.01f, 0.12f), new Vector3(0.6f, 0.02f, 0.2f), WorldKit.Paint(Color.black), holder);

        Terminal terminal = new Terminal();
        terminal.name = name;
        terminal.puzzle = puzzle;
        terminal.screen = screen.GetComponent<Renderer>();
        terminal.glow = WorldKit.PointLight(new Vector3(0, 1.5f, 0.7f), GameUI.Red, 1.2f, 3f, holder);
        terminal.label = WorldKit.Label(name + "\n" + subtitle, floorSpot + Vector3.up * 2.15f - facing * 0.15f, -facing, 0.14f, GameUI.Red, room);

        terminal.button = holder.gameObject.AddComponent<Interactable>();
        terminal.button.prompt = "Hack " + name + " (" + subtitle.ToLower() + ")";
        terminal.button.onUse = () => OpenTerminal(terminal);

        terminals.Add(terminal);
    }

    void CreateTerminals(Transform room)
    {
        AddTerminal(room, "TERMINAL 1", "UPLOAD PROCESS", new Vector3(-7.3f, 0, 0.8f), Vector3.right, UploadProcessPuzzle());
        AddTerminal(room, "TERMINAL 2", "GATE ACCESS LOG", new Vector3(7.3f, 0, 0.8f), Vector3.left, GateLogPuzzle());
        AddTerminal(room, "TERMINAL 3", "UPLOAD SCRIPT", new Vector3(-5f, 0, 4.8f), Vector3.back, UploadScriptPuzzle());
    }

    // ==================================================================
    // Things that move with the countdown
    // ==================================================================

    void UpdateBigScreen()
    {
        if (screenPercent == null) return;

        float fraction = stage == Stage.Won ? stoppedAtPercent / 100f : timer.FractionUsed;
        float fillWidth = Mathf.Max(BarWidth * fraction, 0.01f);
        progressFill.localScale = new Vector3(fillWidth, 0.22f, 0.01f);
        progressFill.localPosition = new Vector3(-BarWidth / 2 + fillWidth / 2, BarHeight, 5.85f);

        screenPercent.text = UploadPercent + "%";

        if (stage == Stage.Briefing)
        {
            screenTime.text = "--:--";
        }
        else if (stage == Stage.Won)
        {
            screenStatus.text = "UPLOAD CANCELLED";
            screenStatus.color = GameUI.Green;
            screenTime.text = "connection closed";
        }
        else
        {
            screenTime.text = "TIME LEFT   " + timer.Display;
        }
    }

    void UpdateAlarmLights()
    {
        bool panic = stage == Stage.Playing && timer.IsRunningLow;
        float speed = panic ? 10f : 3f;
        float pulse = (Mathf.Sin(Time.time * speed) + 1f) / 2f; // goes 0 -> 1 -> 0

        foreach (Light light in alarmLights)
        {
            if (stage == Stage.Won)
            {
                light.color = GameUI.Green;
                light.intensity = 1f;
            }
            else
            {
                light.intensity = pulse * (panic ? 3f : 1.3f);
            }
        }
    }

    // Every few frames, flip a handful of LEDs on/off. More red when time is low.
    void BlinkLeds()
    {
        if (Time.time < nextBlink || leds.Count == 0) return;
        nextBlink = Time.time + 0.08f;

        bool panic = stage == Stage.Playing && timer.IsRunningLow;
        for (int i = 0; i < 8; i++)
        {
            Renderer led = leds[Random.Range(0, leds.Count)];
            float roll = Random.value;
            if (panic && roll < 0.4f) led.sharedMaterial = ledRed;
            else if (roll < 0.55f) led.sharedMaterial = ledGreen;
            else if (roll < 0.75f) led.sharedMaterial = ledBlue;
            else led.sharedMaterial = ledOff;
        }
    }
}
