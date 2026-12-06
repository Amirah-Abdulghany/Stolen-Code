using System.Collections.Generic;
using UnityEngine;

// LEVEL 3 - EXPOSING THE TRAITOR
//
// Security sealed the building with three senior engineers inside, and the manager called
// back Karim, the IT admin whose account ran the upload. One of these four stole the code.
// Their lawyer arrives in 4 minutes; after that, nobody talks.
//
//   1. Question all four suspects (each statement goes into the case file, [Tab]).
//   2. Compare the statements with the evidence from Levels 1 and 2.
//   3. At the evidence board, accuse ONE suspect and present the evidence that breaks
//      their alibi. A wrong accusation costs a heart and 20 seconds.
//
// The solution (spoiler!): Youssef says he was on a video call in Meeting Room B,
// but the Camera Archive shows Meeting Room B was empty at 23:50.
//
// To change things:
//   timings          -> the Inspector (select "Level 3 - Interrogation" in the scene)
//   story and people -> CreateCase()
//   room layout      -> BuildRoom()
public class InterrogationLevel : MonoBehaviour
{
    [Header("Timing (seconds)")]
    public float timeLimit = 240f;
    public float wrongAccusationPenalty = 20f;
    public float hintCost = 15f;

    [Header("Health")]
    public int maxHealth = 3;

    [Header("People (optional - capsules are used if empty)")]
    public GameObject characterModel;
    public RuntimeAnimatorController idleAnimation;

    [Header("Office props (optional - empty slots are skipped)")]
    public GameObject conferenceTable;
    public GameObject officeChair;
    public GameObject plant;
    public GameObject waterDispenser;
    public GameObject vendingMachine;

    class Suspect
    {
        public string name;
        public string role;
        public Color tint;
        public string[] lines;      // what they say when questioned
        public string statement;    // short version for the case file
        public string whyInnocent;  // shown if you wrongly accuse them (empty for the traitor)
        public bool questioned;
        public bool ruledOut;       // wrongly accused once = proven innocent
        public TextMesh nameTag;
    }

    class EvidenceItem
    {
        public string name;
        public string detail;
        public string traitorReaction; // what the traitor says if you show him this (wrong) evidence
    }

    enum Stage { Briefing, Playing, Confession, Won, Lost }
    Stage stage = Stage.Briefing;

    readonly List<Suspect> suspects = new List<Suspect>();
    readonly List<EvidenceItem> evidence = new List<EvidenceItem>();
    Suspect traitor;
    EvidenceItem proof;
    string[] managerHints;
    int nextHint;

    GameTimer timer;
    int health;
    Conversation conversation;  // dialogue on screen right now (null = none)
    bool showCaseFile;
    bool accusing;              // the accusation window is open
    Suspect chosenSuspect;      // picked in step 1 of the accusation
    float redFlashUntil;
    string endTitle = "";
    string endMessage = "";

    TextMesh wallClock;
    TextMesh managerTag;
    Transform playerEyes;

    // ==================================================================
    // The story: who's who, what they say, and the evidence
    // ==================================================================

    void CreateCase()
    {
        suspects.Add(new Suspect
        {
            name = "Karim Nabil",
            role = "IT Administrator",
            tint = new Color(0.35f, 0.55f, 1f),
            lines = new string[]
            {
                "You pulled me out of my daughter's school play for THIS?",
                "Yes, the upload used MY admin account. I know how that looks. But I went home at six!",
                "My password... I kept it on a sticky note under my keyboard. Anyone could have taken it. I know, I know."
            },
            statement = "KARIM (IT Admin): \"I left at 6 PM and only came back when the manager called me. " +
                        "Someone stole my password from the sticky note under my keyboard.\"",
            whyInnocent = "Karim is innocent. The GATE LOG shows he badged out at 18:04 and was gone when the upload started. " +
                          "Someone used his password to frame him."
        });

        suspects.Add(new Suspect
        {
            name = "Omar Fathy",
            role = "Senior Backend Engineer",
            tint = new Color(0.35f, 0.9f, 0.45f),
            lines = new string[]
            {
                "Me? I was in the kitchen downstairs all night, fixing a bug on my laptop.",
                "After ten o'clock the coffee machine is the only one who keeps me company.",
                "I never went upstairs. Check whatever you want."
            },
            statement = "OMAR (Backend): \"I was in the kitchen all night, working on my laptop. I never went upstairs.\"",
            whyInnocent = "Omar is innocent. The CAMERA ARCHIVE shows him in the kitchen at 23:50, exactly where he said."
        });

        suspects.Add(new Suspect
        {
            name = "Youssef Samir",
            role = "Senior Frontend Engineer",
            tint = new Color(1f, 0.6f, 0.25f),
            lines = new string[]
            {
                "I was in a video call with our clients in Meeting Room B. From eleven until midnight.",
                "Camera on, the whole time. Ask them if you don't believe me.",
                "Honestly, I don't know why I'm even here. Can I go home now?"
            },
            statement = "YOUSSEF (Frontend): \"I was in a video call in Meeting Room B from 11 PM to midnight, camera on.\"",
            whyInnocent = ""
        });

        suspects.Add(new Suspect
        {
            name = "Hany Adel",
            role = "Lead Data Engineer",
            tint = new Color(0.75f, 0.45f, 1f),
            lines = new string[]
            {
                "The big printer on the ground floor jammed again. I spent an hour taking it apart.",
                "When the alarm went off upstairs, I ran up to see what was happening.",
                "Ask Omar. He walked past the print room every time he went for coffee."
            },
            statement = "HANY (Data): \"I was fixing the printer in the print room downstairs until the alarm went off.\"",
            whyInnocent = "Hany is innocent. The CAMERA ARCHIVE shows him in the print room at 23:50, fixing the printer."
        });

        // Evidence from Level 1 ...
        evidence.Add(new EvidenceItem
        {
            name = "USB Drive",
            detail = "Level 1: found on the manager's desk. It holds a full copy of our source code.",
            traitorReaction = "Youssef laughs: \"A USB drive? Everyone in this building has one.\""
        });
        evidence.Add(new EvidenceItem
        {
            name = "Client Email",
            detail = "Level 1: a client says NovaByte's new product looks identical to ours.",
            traitorReaction = "Youssef shrugs: \"So NovaByte copied us. That doesn't mean I helped them.\""
        });
        evidence.Add(new EvidenceItem
        {
            name = "Changelog File",
            detail = "Level 1: the code was copied BEFORE the official release, so it was an insider.",
            traitorReaction = "Youssef: \"An insider, sure. There are four of us in this room. Why me?\""
        });
        // ... and from Level 2 (the same clues the terminals gave).
        evidence.Add(new EvidenceItem
        {
            name = "Upload Process",
            detail = "Level 2: the upload was started at 23:55 with IT admin Karim Nabil's account.",
            traitorReaction = "Youssef points at Karim: \"That's HIS account, not mine!\""
        });
        evidence.Add(new EvidenceItem
        {
            name = "Gate Access Log",
            detail = "Level 2: Karim badged out at 18:04 and was away until the manager called him back. " +
                     "Omar, Youssef and Hany never left the building.",
            traitorReaction = "Youssef: \"So I stayed late. So did Omar and Hany.\""
        });
        evidence.Add(new EvidenceItem
        {
            name = "Camera Archive",
            detail = "Level 2, 23:50: Omar in the kitchen. Hany in the print room. Meeting Room B: lights off, nobody inside. " +
                     "Server corridor: a man in a grey hoodie.",
            traitorReaction = ""
        });

        traitor = suspects[2];   // Youssef
        proof = evidence[5];     // the Camera Archive breaks his alibi

        managerHints = new string[]
        {
            "The upload used Karim's account... but where was Karim at 23:55? Look at the Gate Access Log.",
            "Each of them told you where they were around midnight. The Camera Archive saw almost all of those places.",
            "Youssef says he was in Meeting Room B. What did the cameras see in Meeting Room B at 23:50?"
        };
    }

    // ==================================================================
    // Start, Update, OnGUI
    // ==================================================================

    void Start()
    {
        health = maxHealth;
        GameUI.ClearToast();

        CreateCase();
        BuildRoom();
        GameObject player = WorldKit.SpawnPlayer(new Vector3(0, 0, -3.8f), Vector3.forward, new Color(0.02f, 0.02f, 0.04f));
        playerEyes = player.GetComponentInChildren<Camera>().transform;

        timer = gameObject.AddComponent<GameTimer>();
        timer.warningSeconds = 30f;
        timer.OnTimeUp += OnTimeUp;
        timer.OnSecondPassed += OnSecondPassed;

        PlayerLock.Freeze();
        conversation = new Conversation("Manager", new string[]
        {
            "Detective! The upload is dead. You did it.",
            "But the traitor is still in this building. Security sealed every exit when the alarm went off.",
            "Three senior engineers were still inside: Omar, Youssef and Hany.",
            "And I called Karim, our IT admin, back in. The upload ran on his account, so he has some explaining to do.",
            "One of these four sold us out. I never saw his face: the glass room locks were triggered remotely, from the security server.",
            "Their lawyer arrives in " + Mathf.RoundToInt(timeLimit / 60f) + " minutes. After that, nobody talks.",
            "Question all four. Check your case file [Tab]. When you're sure, make your accusation at the evidence board.",
            "And Detective... every wrong accusation costs us. Be sure."
        }, StartInterrogation);
    }

    void Update()
    {
        // PlayerController locks the mouse when it starts, so while a window is open we keep it free.
        if (PlayerLock.IsFrozen) PlayerLock.Freeze();

        if (conversation != null)
            conversation.HandleInput();

        if (stage == Stage.Playing && conversation == null && !accusing && Input.GetKeyDown(KeyCode.Tab))
            showCaseFile = !showCaseFile;

        if ((stage == Stage.Won || stage == Stage.Lost) && Input.GetKeyDown(KeyCode.R))
            GameProgress.RestartCurrentLevel();

        TurnNameTagsToPlayer();
        UpdateWallClock();
    }

    void OnGUI()
    {
        if (stage == Stage.Briefing)
        {
            GameUI.Text(new Rect(0, 30, Screen.width, 30), "LEVEL 3", 18, GameUI.Grey, TextAnchor.UpperCenter, true);
            GameUI.Text(new Rect(0, 55, Screen.width, 50), "EXPOSING THE TRAITOR", 36, GameUI.Yellow, TextAnchor.UpperCenter, true);
            if (conversation != null) conversation.Draw();
            return;
        }

        GameUI.Hearts(health, maxHealth);
        GameUI.Countdown("LAWYER ARRIVES IN", timer);
        GameUI.Objective(ObjectiveText());
        GameUI.DrawToast();
        GameUI.RedPulse(RedFlashStrength());

        if (stage == Stage.Won || stage == Stage.Lost)
        {
            DrawEndScreen();
            return;
        }

        if (accusing)
            DrawAccusation();
        else if (conversation != null)
            conversation.Draw();
        else if (showCaseFile)
            GameUI.Notebook("CASE FILE", CaseFileEntries());
    }

    // ==================================================================
    // The game rules
    // ==================================================================

    void StartInterrogation()
    {
        conversation = null;
        stage = Stage.Playing;
        timer.StartTimer(timeLimit);
        PlayerLock.Release();
        SoundFx.Alarm();
        GameUI.ShowToast("The lawyer is on the way. Question all 4 suspects!", GameUI.Yellow);
    }

    void QuestionSuspect(Suspect suspect)
    {
        if (stage != Stage.Playing) return;

        showCaseFile = false;
        PlayerLock.Freeze();
        conversation = new Conversation(suspect.name + "  -  " + suspect.role, suspect.lines, () => FinishQuestioning(suspect));
    }

    void FinishQuestioning(Suspect suspect)
    {
        conversation = null;
        PlayerLock.Release();
        if (stage != Stage.Playing) return;

        if (!suspect.questioned)
        {
            suspect.questioned = true;
            UpdateNameTag(suspect);
            GameUI.ShowToast("Statement added to your case file [Tab]   (" + QuestionedCount() + "/" + suspects.Count + " questioned)", GameUI.Cyan);
        }
    }

    void AskManagerForHint()
    {
        if (stage != Stage.Playing) return;

        timer.RemoveTime(hintCost);
        if (stage != Stage.Playing) return; // the hint used up the last seconds

        showCaseFile = false;
        PlayerLock.Freeze();
        string hint = managerHints[nextHint];
        nextHint = Mathf.Min(nextHint + 1, managerHints.Length - 1);
        conversation = new Conversation("Manager", new string[] { hint }, () =>
        {
            conversation = null;
            if (stage == Stage.Playing) PlayerLock.Release();
        });
        GameUI.ShowToast("Hint: -" + hintCost + " seconds", GameUI.Yellow, 2f);
    }

    void OpenEvidenceBoard()
    {
        if (stage != Stage.Playing) return;

        int questioned = QuestionedCount();
        if (questioned < suspects.Count)
        {
            GameUI.ShowToast("Question all " + suspects.Count + " suspects before you accuse anyone  (" + questioned + "/" + suspects.Count + ")", GameUI.Yellow);
            SoundFx.Error();
            return;
        }

        accusing = true;
        chosenSuspect = null;
        showCaseFile = false;
        PlayerLock.Freeze();
    }

    void CloseEvidenceBoard()
    {
        accusing = false;
        chosenSuspect = null;
        if (stage == Stage.Playing) PlayerLock.Release();
    }

    // The verdict: right person AND the evidence that proves it?
    void Accuse(Suspect suspect, EvidenceItem shown)
    {
        CloseEvidenceBoard();

        if (suspect != traitor)
        {
            suspect.ruledOut = true;
            UpdateNameTag(suspect);
            WrongAccusation("WRONG PERSON!  " + suspect.whyInnocent);
        }
        else if (shown != proof)
        {
            WrongAccusation(shown.traitorReaction + "\nThat evidence doesn't break his story.");
        }
        else
        {
            StartConfession();
        }
    }

    void WrongAccusation(string message)
    {
        health--;
        redFlashUntil = Time.time + 0.6f;
        SoundFx.Error();

        if (health <= 0)
        {
            LoseLevel("CASE COLLAPSED",
                "Too many false accusations. The suspects stopped talking and waited for their lawyer.\n" +
                "The traitor walked out the front door.");
            return;
        }

        GameUI.ShowToast(message + "\n-1 heart, -" + wrongAccusationPenalty + "s", GameUI.Red, 6f);
        timer.RemoveTime(wrongAccusationPenalty); // can end the level if time runs out
    }

    void StartConfession()
    {
        stage = Stage.Confession;
        timer.Pause();
        PlayerLock.Freeze();
        GameUI.ClearToast();
        SoundFx.Success();

        conversation = new Conversation(traitor.name, new string[]
        {
            "...Fine. FINE. The cameras never lie, do they?",
            "There was no video call. I started a recording with my camera off, and walked out.",
            "NovaByte offered me three times my salary. All I had to do was bring them the code.",
            "I took Karim's password from under his keyboard and locked the manager in from the security server.",
            "Then I went upstairs and started the upload. It should have finished before anyone noticed.",
            "If you hadn't cut those channels... I'd be on a plane right now."
        }, () =>
        {
            conversation = new Conversation("Manager", new string[]
            {
                "Security, take him away.",
                "Detective... the code is safe and the traitor is caught. Case closed. Thank you."
            }, WinLevel);
        });
    }

    void WinLevel()
    {
        conversation = null;
        stage = Stage.Won;
        SoundFx.Victory();

        endTitle = "CASE CLOSED";
        endMessage = traitor.name + " sold our code to NovaByte for three times his salary.\n" +
                     "He used Karim's password, locked the manager in from the security server, and started the upload.\n\n" +
                     "Thanks to you, the upload failed and the traitor is in custody.\n" +
                     "Time left: " + timer.Display + "    Hearts left: " + health + "/" + maxHealth + "\n\n" +
                     "THANK YOU FOR PLAYING  STOLEN CODE";
    }

    void OnTimeUp()
    {
        LoseLevel("TIME'S UP",
            "The lawyer walked in, and nobody said another word.\n" +
            "The suspects went home... and so did the traitor.");
    }

    void LoseLevel(string title, string message)
    {
        if (stage != Stage.Playing) return;

        stage = Stage.Lost;
        timer.Pause();
        conversation = null;
        accusing = false;
        PlayerLock.Freeze();
        GameUI.ClearToast();
        SoundFx.Defeat();

        endTitle = title;
        endMessage = message;
    }

    void OnSecondPassed(int secondsLeft)
    {
        if (stage != Stage.Playing) return;

        if (secondsLeft <= 10)
            SoundFx.UrgentBeep();
        else if (secondsLeft <= 30)
            SoundFx.Tick();

        if (secondsLeft == 60)
            GameUI.ShowToast("ONE MINUTE until the lawyer arrives!", GameUI.Red, 2.5f);
    }

    int QuestionedCount()
    {
        int count = 0;
        foreach (Suspect suspect in suspects)
            if (suspect.questioned) count++;
        return count;
    }

    string ObjectiveText()
    {
        int questioned = QuestionedCount();
        if (questioned < suspects.Count)
            return "Question all the suspects  (" + questioned + "/" + suspects.Count + ")\n[Tab] Case file    Stuck? Ask the manager (-" + hintCost + "s)";
        return "Find the lie. Make your accusation at the EVIDENCE BOARD.\n[Tab] Case file    Stuck? Ask the manager (-" + hintCost + "s)";
    }

    List<string> CaseFileEntries()
    {
        List<string> entries = new List<string>();
        foreach (EvidenceItem item in evidence)
            entries.Add("<b>" + item.name + "</b>: " + item.detail);
        foreach (Suspect suspect in suspects)
            if (suspect.questioned)
                entries.Add("<color=#66e5ff>" + suspect.statement + "</color>");
        return entries;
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

    // Step 1: pick a suspect. Step 2: pick the evidence. Then Accuse() decides.
    void DrawAccusation()
    {
        Event input = Event.current;
        if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
        {
            CloseEvidenceBoard();
            return;
        }

        bool pickingSuspect = chosenSuspect == null;
        int rows = pickingSuspect ? suspects.Count : evidence.Count;
        float rowHeight = pickingSuspect ? 52 : 66;
        float width = Mathf.Min(860, Screen.width - 40);
        Rect area = GameUI.Centered(width, 175 + rows * (rowHeight + 8) + 70);
        float x = area.x + 25;
        float inner = area.width - 50;
        float y = area.y + 20;

        GameUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.5f));
        GameUI.Panel(area, GameUI.Yellow);

        if (pickingSuspect)
        {
            GameUI.Text(new Rect(x, y, inner, 40), "WHO IS THE TRAITOR?", 28, GameUI.Yellow, TextAnchor.UpperLeft, true);
            GameUI.Text(new Rect(x, y + 45, inner, 50),
                "Pick the suspect, then the evidence that proves they lied.\nA wrong accusation costs a heart and " + wrongAccusationPenalty + " seconds.", 16, GameUI.Grey);
            y += 110;

            foreach (Suspect suspect in suspects)
            {
                GUI.enabled = !suspect.ruledOut;
                string text = suspect.name.ToUpper() + "   -   " + suspect.role + (suspect.ruledOut ? "   (innocent)" : "");
                if (GameUI.Button(new Rect(x, y, inner, rowHeight), text, 18))
                    chosenSuspect = suspect;
                GUI.enabled = true;
                y += rowHeight + 8;
            }

            if (GameUI.Button(new Rect(area.xMax - 185, area.yMax - 55, 160, 38), "Cancel  [Esc]", 16))
                CloseEvidenceBoard();
        }
        else
        {
            GameUI.Text(new Rect(x, y, inner, 40), "WHICH EVIDENCE PROVES " + chosenSuspect.name.ToUpper() + " LIED?", 24, GameUI.Yellow, TextAnchor.UpperLeft, true);
            GameUI.Text(new Rect(x, y + 42, inner, 60), "Their statement:  " + chosenSuspect.statement, 16, GameUI.Cyan);
            y += 110;

            foreach (EvidenceItem item in evidence)
            {
                EvidenceItem shown = item;
                if (GameUI.Button(new Rect(x, y, inner, rowHeight), "<b>" + item.name + "</b>\n<size=13>" + item.detail + "</size>", 16))
                {
                    Accuse(chosenSuspect, shown);
                    return;
                }
                y += rowHeight + 8;
            }

            if (GameUI.Button(new Rect(x, area.yMax - 55, 160, 38), "<  Back", 16))
                chosenSuspect = null;
            if (GameUI.Button(new Rect(area.xMax - 185, area.yMax - 55, 160, 38), "Cancel  [Esc]", 16))
                CloseEvidenceBoard();
        }
    }

    void DrawEndScreen()
    {
        Color color = stage == Stage.Won ? GameUI.Green : GameUI.Red;
        EndChoice choice = GameUI.EndScreen(endTitle, endMessage, color, false);

        if (choice == EndChoice.PlayAgain) GameProgress.RestartCurrentLevel();
        if (choice == EndChoice.MainMenu) GameProgress.LoadMainMenu();
    }

    // ==================================================================
    // Building the room
    // ==================================================================

    void BuildRoom()
    {
        WorldKit.SetMood(new Color(0.36f, 0.34f, 0.32f), Color.black, 0f);

        Transform room = new GameObject("Meeting Room").transform;
        WorldKit.Room(room, 14, 10, 3f,
            WorldKit.Paint(new Color(0.42f, 0.3f, 0.2f)),    // wooden floor
            WorldKit.Paint(new Color(0.78f, 0.76f, 0.72f)),  // walls
            WorldKit.Paint(new Color(0.9f, 0.9f, 0.9f)));    // ceiling

        // Night-time windows behind the suspects, and the "lawyer clock" above them.
        Material night = WorldKit.Glow(new Color(0.06f, 0.1f, 0.25f), 1f);
        Material frame = WorldKit.Paint(new Color(0.2f, 0.2f, 0.22f));
        float[] windowX = { -4.5f, 0f, 4.5f };
        foreach (float x in windowX)
        {
            WorldKit.Decoration("Window Frame", new Vector3(x, 1.7f, 4.98f), new Vector3(2.2f, 1.3f, 0.03f), frame, room);
            WorldKit.Decoration("Window", new Vector3(x, 1.7f, 4.96f), new Vector3(2.05f, 1.15f, 0.02f), night, room);
        }
        wallClock = WorldKit.Label("LAWYER ETA  " + GameTimer.Format(timeLimit), new Vector3(0, 2.62f, 4.9f), Vector3.forward, 0.2f, GameUI.Red, room);

        // Conference table (a simple box table if the prefab slot is empty) and chairs.
        Vector3 tableSpot = new Vector3(0, 0, -0.3f);
        if (WorldKit.Prop(conferenceTable, tableSpot, Vector3.right, room) == null)
        {
            Material wood = WorldKit.Paint(new Color(0.3f, 0.2f, 0.13f));
            WorldKit.Box("Table Top", tableSpot + new Vector3(0, 0.76f, 0), new Vector3(3.6f, 0.08f, 1.3f), wood, room);
            float[] legX = { -1.6f, 1.6f };
            float[] legZ = { -0.5f, 0.5f };
            foreach (float lx in legX)
                foreach (float lz in legZ)
                    WorldKit.Box("Table Leg", tableSpot + new Vector3(lx, 0.36f, lz), new Vector3(0.08f, 0.72f, 0.08f), wood, room);
        }
        float[] chairX = { -1.2f, 0f, 1.2f };
        foreach (float cx in chairX)
        {
            WorldKit.Prop(officeChair, tableSpot + new Vector3(cx, 0, -1.25f), Vector3.forward, room);
            WorldKit.Prop(officeChair, tableSpot + new Vector3(cx, 0, 1.25f), Vector3.back, room);
        }

        BuildEvidenceBoard(room);

        // The four suspects stand in a row in front of the windows, facing the player.
        float[] suspectX = { -3.6f, -1.2f, 1.2f, 3.6f };
        for (int i = 0; i < suspects.Count; i++)
        {
            Suspect suspect = suspects[i];
            Vector3 spot = new Vector3(suspectX[i], 0, 2.6f);
            GameObject person = CreatePerson(suspect.name, spot, Vector3.back, suspect.tint, room);

            Interactable talk = person.AddComponent<Interactable>();
            talk.prompt = "Question " + suspect.name;
            talk.onUse = () => QuestionSuspect(suspect);

            suspect.nameTag = WorldKit.Label("", spot + Vector3.up * 2.15f, Vector3.forward, 0.12f, Color.white, room);
            UpdateNameTag(suspect);
        }

        // The manager waits by the door and gives hints (for a price).
        WorldKit.Box("Door", new Vector3(4.5f, 1.05f, -4.95f), new Vector3(1.1f, 2.1f, 0.1f), WorldKit.Paint(new Color(0.35f, 0.25f, 0.18f)), room);
        Vector3 managerSpot = new Vector3(5.4f, 0, -3.5f);
        GameObject manager = CreatePerson("Manager", managerSpot, new Vector3(-1, 0, 1), new Color(0.85f, 0.85f, 0.85f), room);
        Interactable ask = manager.AddComponent<Interactable>();
        ask.prompt = "Ask the manager for a hint  (-" + hintCost + "s)";
        ask.onUse = AskManagerForHint;
        managerTag = WorldKit.Label("MANAGER\n(ask for hints)", managerSpot + Vector3.up * 2.15f, Vector3.forward, 0.12f, GameUI.Yellow, room);

        // Warm office lights.
        Color warm = new Color(1f, 0.93f, 0.8f);
        WorldKit.PointLight(new Vector3(-3.5f, 2.7f, 0.5f), warm, 1.3f, 10f, room, true);
        WorldKit.PointLight(new Vector3(3.5f, 2.7f, 0.5f), warm, 1.3f, 10f, room, true);
        WorldKit.PointLight(new Vector3(0, 2.7f, -3f), warm, 1f, 8f, room, true);
        WorldKit.PointLight(new Vector3(0, 2.7f, 3.2f), warm, 1f, 8f, room, true);

        // Office props (only if their slots are filled in the Inspector).
        WorldKit.Prop(waterDispenser, new Vector3(-6.4f, 0, -4.2f), Vector3.right, room);
        WorldKit.Prop(vendingMachine, new Vector3(6.4f, 0, 1f), Vector3.left, room);
        WorldKit.Prop(plant, new Vector3(-6.3f, 0, 4.3f), Vector3.right, room);
        WorldKit.Prop(plant, new Vector3(6.3f, 0, 4.3f), Vector3.left, room);
        WorldKit.Prop(plant, new Vector3(6.4f, 0, -4.4f), Vector3.left, room);
    }

    // A whiteboard on the west wall with the evidence pinned to it. Accuse from here.
    void BuildEvidenceBoard(Transform room)
    {
        Vector3 center = new Vector3(-6.93f, 1.55f, 0f);
        WorldKit.Box("Evidence Board Frame", center + new Vector3(-0.01f, 0, 0), new Vector3(0.05f, 1.45f, 2.75f), WorldKit.Paint(new Color(0.25f, 0.25f, 0.27f)), room);
        GameObject board = WorldKit.Box("Evidence Board", center, new Vector3(0.06f, 1.3f, 2.6f), WorldKit.Paint(new Color(0.95f, 0.95f, 0.93f)), room);

        Interactable accuse = board.AddComponent<Interactable>();
        accuse.prompt = "Make your accusation";
        accuse.onUse = OpenEvidenceBoard;

        Vector3 west = Vector3.left; // the player reads the board looking west
        WorldKit.Label("EVIDENCE BOARD", center + new Vector3(0.1f, 0.95f, 0), west, 0.16f, GameUI.Red, room);

        // Six "papers" pinned to the board, one per piece of evidence.
        Material paper = WorldKit.Paint(new Color(1f, 0.97f, 0.8f));
        for (int i = 0; i < evidence.Count; i++)
        {
            float z = 0.8f - (i % 3) * 0.8f; // three columns...
            float y = i < 3 ? 0.3f : -0.28f;  // ...two rows
            Vector3 spot = center + new Vector3(0.04f, y, z);
            WorldKit.Decoration("Paper", spot, new Vector3(0.01f, 0.4f, 0.62f), paper, room);
            WorldKit.Label(evidence[i].name, spot + new Vector3(0.02f, 0, 0), west, 0.065f, new Color(0.15f, 0.15f, 0.2f), room);
        }
    }

    // A person standing on the floor: the office character model if we have it, otherwise a capsule.
    GameObject CreatePerson(string name, Vector3 floorSpot, Vector3 facing, Color tint, Transform parent)
    {
        GameObject person;

        if (characterModel != null)
        {
            person = Instantiate(characterModel, floorSpot, Quaternion.LookRotation(facing));

            Animator animator = person.GetComponent<Animator>();
            if (animator == null) animator = person.AddComponent<Animator>();
            if (idleAnimation != null) animator.runtimeAnimatorController = idleAnimation;
            animator.applyRootMotion = false;

            // Tint their clothes a little so the suspects are easy to tell apart.
            foreach (Renderer part in person.GetComponentsInChildren<Renderer>())
                foreach (Material material in part.materials)
                    material.color = Color.Lerp(Color.white, tint, 0.3f);

            CapsuleCollider body = person.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.8f;
            body.radius = 0.35f;
        }
        else
        {
            person = GameObject.CreatePrimitive(PrimitiveType.Capsule); // already has a collider
            person.transform.position = floorSpot + Vector3.up;
            person.transform.rotation = Quaternion.LookRotation(facing);
            person.GetComponent<Renderer>().sharedMaterial = WorldKit.Paint(tint);
        }

        person.name = name;
        person.transform.SetParent(parent, true);
        return person;
    }

    // ==================================================================
    // Little things that update every frame
    // ==================================================================

    void UpdateNameTag(Suspect suspect)
    {
        string status = suspect.ruledOut ? "INNOCENT" : (suspect.questioned ? "questioned" : "[E] question");
        suspect.nameTag.text = suspect.name.ToUpper() + "\n" + suspect.role + "\n(" + status + ")";
        suspect.nameTag.color = suspect.ruledOut ? GameUI.Green : (suspect.questioned ? GameUI.Grey : Color.white);
    }

    // Floating name tags always turn to face the player so they're readable from anywhere.
    void TurnNameTagsToPlayer()
    {
        if (playerEyes == null) return;

        foreach (Suspect suspect in suspects)
            FaceText(suspect.nameTag.transform);

        if (managerTag != null)
            FaceText(managerTag.transform);
    }

    void FaceText(Transform label)
    {
        Vector3 away = label.position - playerEyes.position;
        away.y = 0;
        if (away.magnitude > 0.01f)
            label.rotation = Quaternion.LookRotation(away);
    }

    void UpdateWallClock()
    {
        if (wallClock == null || stage == Stage.Briefing) return;
        wallClock.text = "LAWYER ETA  " + timer.Display;
    }
}
