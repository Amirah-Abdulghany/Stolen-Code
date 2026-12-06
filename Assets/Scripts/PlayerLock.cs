using UnityEngine;

public static class PlayerLock
{
    public static bool IsFrozen
    {
        get { return PlayerInteraction.inDialogue; }
    }

    public static int ReleasedOnFrame { get; private set; }

    public static void Freeze()
    {
        PlayerInteraction.inDialogue = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Release()
    {
        PlayerInteraction.inDialogue = false;
        ReleasedOnFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
