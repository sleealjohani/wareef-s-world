#nullable enable
using UnityEngine;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// One place that answers "did the player tap this frame, and where?" across touch and mouse.
    /// </summary>
    /// <remarks>
    /// Reading raw input in one helper keeps the rest of the game from caring whether it runs on a
    /// device or in the editor. It reports a tap only on the release edge (finger lifted / mouse up)
    /// so a drag to rotate the camera later does not also fire a move. UI taps are excluded by the
    /// caller via the EventSystem, not here, so this stays a pure input reader.
    /// </remarks>
    public static class TouchInput
    {
        /// <summary>True on the frame a tap completes; outputs the screen position of that tap.</summary>
        public static bool TryGetTap(out Vector2 screenPosition)
        {
            screenPosition = default;

            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Ended && t.deltaPosition.sqrMagnitude < 400f)
                {
                    screenPosition = t.position;
                    return true;
                }
                return false;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButtonUp(0))
            {
                screenPosition = Input.mousePosition;
                return true;
            }
#endif
            return false;
        }
    }
}
