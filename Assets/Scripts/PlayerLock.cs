using UnityEngine;

// Freezes the player while a window (puzzle, dialogue, menu) is open, and frees them again.
//
// Level 1's PlayerController stops moving whenever PlayerInteraction.inDialogue is true,
// so the new levels flip that same switch instead of inventing a new one.
public static class PlayerLock
{
    public static bool IsFrozen
    {
        get { return PlayerInteraction.inDialogue; }
    }

    // Stop walking/looking around and show the mouse so the player can click buttons.
    public static void Freeze()
    {
        PlayerInteraction.inDialogue = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Back to walking around: hide the mouse and lock it to the middle of the screen.
    public static void Release()
    {
        PlayerInteraction.inDialogue = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
