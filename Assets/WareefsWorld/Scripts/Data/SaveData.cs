#nullable enable
using System;
using System.Collections.Generic;

namespace WareefsWorld.Data
{
    /// <summary>
    /// The serializable envelope for the non-secret save: profile and tasks.
    /// </summary>
    /// <remarks>
    /// The diary is deliberately absent — it lives in its own encrypted, Face-ID-gated blob so it is
    /// never decrypted just because the game booted. A <see cref="SchemaVersion"/> rides along so a
    /// future migration can detect and upgrade an old file instead of silently misreading it.
    /// </remarks>
    [Serializable]
    public sealed class SaveData
    {
        public int SchemaVersion = 1;
        public PlayerProfile Profile = new();
        public List<TaskItem> Tasks = new();
    }
}
