#nullable enable
using UnityEngine;

namespace WareefsWorld.Gameplay
{
    /// <summary>Marks a collider as walkable floor, so a tap on it issues movement.</summary>
    /// <remarks>
    /// A marker component rather than a named layer keeps the procedural room free of a hand-authored
    /// TagManager: the director classifies a raycast hit by the components it carries, not by a layer
    /// index that has to be set up out-of-band and silently breaks when it isn't.
    /// </remarks>
    public sealed class FloorMarker : MonoBehaviour { }
}
