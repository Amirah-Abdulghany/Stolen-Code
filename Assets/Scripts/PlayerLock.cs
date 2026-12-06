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

    // The frame the player was last released. The E press that closes a window must not
    // also re-open it in the same frame, so the Interactor ignores E on this frame.
    public static int ReleasedOnFrame { get; private set; }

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
        ReleasedOnFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
