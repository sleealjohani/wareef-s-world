#nullable enable
using System.IO;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Data
{
    /// <summary>
    /// <see cref="ISaveStore"/> backed by the app's sandboxed persistent data directory.
    /// </summary>
    /// <remarks>
    /// Writes go through a temp-file-then-atomic-rename so a crash mid-write cannot leave a
    /// half-written save that authenticates as corrupt on next launch — the previous good file
    /// survives until the new one is completely on disk. Offline is the default state, so this is
    /// the only durable store the game relies on; there is no cloud fallback by design.
    /// </remarks>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _root;

        public FileSaveStore(string? root = null)
        {
            _root = root ?? Application.persistentDataPath;
            Directory.CreateDirectory(_root);
        }

        private string PathFor(string key) => Path.Combine(_root, key + ".dat");

        public bool Exists(string key) => File.Exists(PathFor(key));

        public byte[]? Read(string key)
        {
            var path = PathFor(key);
            if (!File.Exists(path)) return null;
            try
            {
                return File.ReadAllBytes(path);
            }
            catch (IOException e)
            {
                Log.Error($"Save read failed for '{key}': {e.Message}");
                return null;
            }
        }

        public void Write(string key, byte[] data)
        {
            var path = PathFor(key);
            var tmp = path + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path); // atomic on the same volume
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
