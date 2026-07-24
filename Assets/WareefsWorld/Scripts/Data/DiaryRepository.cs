#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Data
{
    /// <summary>A single day's average mood, for the trend chart.</summary>
    public readonly struct MoodPoint
    {
        public readonly DateTime Day; // UTC calendar day (time stripped)
        public readonly float Average; // 1..5, the Mood scale
        public readonly int Count;
        public MoodPoint(DateTime day, float average, int count)
        {
            Day = day;
            Average = average;
            Count = count;
        }
    }

    /// <summary>
    /// The diary's storage authority — the most sensitive component in the app.
    /// </summary>
    /// <remarks>
    /// Four rules are enforced here and must never be relaxed for convenience:
    /// <list type="bullet">
    /// <item>Entries are decrypted only after <see cref="Unlock"/> succeeds with a Face-ID-gated
    /// key. Before that the in-memory list is empty and no plaintext exists in the process.</item>
    /// <item><see cref="Lock"/> drops every entry from memory and clears the key. It is called when
    /// the app backgrounds, so a diary left open never survives the app switcher.</item>
    /// <item>Persistence is always through <see cref="CryptoBox"/> — the file on disk is ciphertext,
    /// never plaintext, and the key is never written beside it.</item>
    /// <item>No entry field is ever handed to analytics. There is no code path from here to
    /// telemetry, and none may be added.</item>
    /// </list>
    /// </remarks>
    public sealed class DiaryRepository
    {
        public const string DiaryKey = "diary";

        private readonly ISaveStore _store;
        private List<DiaryEntry> _entries = new();
        private byte[]? _key;

        public bool IsUnlocked => _key != null;

        public DiaryRepository(ISaveStore store)
            => _store = store ?? throw new ArgumentNullException(nameof(store));

        /// <summary>
        /// Decrypt and load entries using a biometric-gated key. Returns false if the on-disk blob
        /// fails integrity (treated as corrupt) — the repository stays locked rather than exposing a
        /// partial or wrong state.
        /// </summary>
        public bool Unlock(byte[] key)
        {
            if (key == null || key.Length != 32) throw new ArgumentException("Bad diary key.");

            if (!_store.Exists(DiaryKey))
            {
                _key = key;
                _entries = new List<DiaryEntry>();
                return true;
            }

            byte[]? blob = _store.Read(DiaryKey);
            if (blob == null)
            {
                _key = key;
                _entries = new List<DiaryEntry>();
                return true;
            }

            try
            {
                string json = CryptoBox.Decrypt(blob, key);
                var wrapper = JsonUtility.FromJson<DiaryFile>(json) ?? new DiaryFile();
                _entries = wrapper.Entries ?? new List<DiaryEntry>();
                _key = key;
                return true;
            }
            catch (CryptoIntegrityException e)
            {
                Log.Error($"Diary failed integrity check: {e.Message}");
                _entries = new List<DiaryEntry>();
                _key = null;
                return false;
            }
        }

        /// <summary>
        /// Drop all decrypted content from memory. Idempotent, and safe to call from the background
        /// handler. After this the trend chart and search return nothing until the next unlock.
        /// </summary>
        public void Lock()
        {
            _entries.Clear();
            if (_key != null)
            {
                Array.Clear(_key, 0, _key.Length); // best-effort scrub before drop
                _key = null;
            }
        }

        public IReadOnlyList<DiaryEntry> Entries => _entries;

        public DiaryEntry Add(DiaryEntry entry)
        {
            RequireUnlocked();
            _entries.Add(entry);
            Persist();
            return entry;
        }

        public void Update(DiaryEntry entry)
        {
            RequireUnlocked();
            int i = _entries.FindIndex(e => e.Id == entry.Id);
            if (i >= 0) _entries[i] = entry;
            else _entries.Add(entry);
            Persist();
        }

        public void Remove(string id)
        {
            RequireUnlocked();
            _entries.RemoveAll(e => e.Id == id);
            Persist();
        }

        /// <summary>Case-insensitive substring search over entry bodies, newest first.</summary>
        public IEnumerable<DiaryEntry> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return Enumerable.Empty<DiaryEntry>();
            return _entries
                .Where(e => e.Body.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(e => e.TimestampUtcTicks);
        }

        /// <summary>
        /// Average mood per day over the last <paramref name="days"/> days, oldest to newest.
        /// Days with no entry are omitted so the chart draws a gap rather than an implied zero.
        /// </summary>
        public IReadOnlyList<MoodPoint> MoodTrend(int days, DateTime nowUtc)
        {
            DateTime cutoff = nowUtc.ToUniversalTime().Date.AddDays(-(days - 1));
            return _entries
                .Where(e => e.DateUtc >= cutoff)
                .GroupBy(e => e.DateUtc)
                .OrderBy(g => g.Key)
                .Select(g => new MoodPoint(g.Key, (float)g.Average(e => (int)e.Mood), g.Count()))
                .ToList();
        }

        private void Persist()
        {
            RequireUnlocked();
            var wrapper = new DiaryFile { Entries = _entries };
            string json = JsonUtility.ToJson(wrapper);
            _store.Write(DiaryKey, CryptoBox.Encrypt(json, _key!));
        }

        private void RequireUnlocked()
        {
            if (_key == null)
                throw new InvalidOperationException("Diary is locked; unlock with Face ID first.");
        }

        [Serializable]
        private sealed class DiaryFile
        {
            public List<DiaryEntry> Entries = new();
        }
    }
}
