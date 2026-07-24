#nullable enable
using System;
using UnityEngine;

namespace WareefsWorld.Core
{
    /// <summary>
    /// Marks a serialized reference that must be assigned in the inspector.
    /// </summary>
    /// <remarks>
    /// Why this exists: the fastest way to ship a black screen in this codebase is a
    /// <c>[SerializeField]</c> that silently nulls out when a prefab is re-saved. A property drawer
    /// paints these fields red in the inspector, and the scene validator (make validate / CI) fails
    /// the build when one is empty — so the problem is caught at author time and again at merge time,
    /// long before a tester sees a missing camera. Applying it costs one attribute; the alternative
    /// is a NullReferenceException on device with no stack context.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public sealed class RequiredFieldAttribute : PropertyAttribute
    {
        /// <summary>Optional note shown in the inspector explaining what the field needs.</summary>
        public string? Hint { get; }

        public RequiredFieldAttribute(string? hint = null) => Hint = hint;
    }
}
