using UnityEngine;

namespace NitroRhythm.Core
{
    /// <summary>
    /// Delta time for animations that must keep running while the game is paused (UI, story, camera).
    /// Normally it is Time.unscaledDeltaTime; while recording footage with Time.captureDeltaTime it is
    /// that fixed step, so UI animations are captured at their real speed (captureDeltaTime does not
    /// affect the unscaled clock).
    /// </summary>
    public static class UiTime
    {
        public static float Delta => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
    }
}
