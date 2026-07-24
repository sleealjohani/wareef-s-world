#nullable enable
using System;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Data
{
    /// <summary>Outcome of a load attempt, so callers can distinguish "new player" from "corrupt".</summary>
    public enum LoadStatus
    {
        Loaded,
        NoSaveFound,
        Corrupt,
    }

    /// <summary>The result of <see cref="SaveService.Load"/>: status plus the data when successful.</summary>
    public readonly struct LoadResult
    {
        public readonly LoadStatus Status;
        public readonly SaveData Data;
        public LoadResult(LoadStatus status, SaveData data)
        {
            Status = status;
            Data = data;
        }
    }

    /// <summary>
    /// Encrypted, authenticated persistence for the main save (profile + tasks).
    /// </summary>
    /// <remarks>
    /// Two invariants make this trustworthy. First, the 32-byte key is supplied by the caller from
    /// the Keychain and is never stored beside the data — no key on disk, ever. Second, a corrupt or
    /// tampered file is reported as <see cref="LoadStatus.Corrupt"/> rather than throwing into the
    /// boot sequence or, worse, being silently replaced with an empty save that wipes a real player's
    /// tasks. The caller decides recovery policy (offer a reset, keep the bad file for inspection);
    /// this class never destroys data on a failed read.
    /// </remarks>
    public sealed class SaveService
    {
        public const string SaveKey = "profile";

        private readonly ISaveStore _store;
        private readonly byte[] _key;

        public SaveService(ISaveStore store, byte[] key)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _key = key ?? throw new ArgumentNullException(nameof(key));
        }

        public void Save(SaveData data)
        {
            string json = JsonUtility.ToJson(data);
            byte[] blob = CryptoBox.Encrypt(json, _key);
            _store.Write(SaveKey, blob);
            Log.Verbose($"Saved {data.Tasks.Count} tasks, level {data.Profile.Level}.");
        }

        public LoadResult Load()
        {
            if (!_store.Exists(SaveKey))
                return new LoadResult(LoadStatus.NoSaveFound, new SaveData());

            byte[]? blob = _store.Read(SaveKey);
            if (blob == null)
                return new LoadResult(LoadStatus.NoSaveFound, new SaveData());

            try
            {
                string json = CryptoBox.Decrypt(blob, _key);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.Profile == null)
                    return new LoadResult(LoadStatus.Corrupt, new SaveData());
                data.Tasks ??= new System.Collections.Generic.List<TaskItem>();
                return new LoadResult(LoadStatus.Loaded, data);
            }
            catch (CryptoIntegrityException e)
            {
                Log.Error($"Save file failed integrity check: {e.Message}");
                return new LoadResult(LoadStatus.Corrupt, new SaveData());
            }
            catch (Exception e)
            {
                // JSON that decrypted but does not parse is still "corrupt" from the caller's view.
                Log.Error($"Save file parse failed: {e.Message}");
                return new LoadResult(LoadStatus.Corrupt, new SaveData());
            }
        }

        public void DeleteSave() => _store.Delete(SaveKey);
    }
}
