#nullable enable

namespace WareefsWorld.Data
{
    /// <summary>
    /// Byte-level persistence, abstracted so save logic is testable without touching a disk.
    /// </summary>
    /// <remarks>
    /// The real implementation writes to the app's sandboxed documents directory; tests use an
    /// in-memory store. Splitting IO from crypto and serialization is what lets the corrupt-file
    /// path be exercised deterministically — a test hands back deliberately mangled bytes without
    /// any filesystem theatrics.
    /// </remarks>
    public interface ISaveStore
    {
        bool Exists(string key);
        byte[]? Read(string key);
        void Write(string key, byte[] data);
        void Delete(string key);
    }
}
