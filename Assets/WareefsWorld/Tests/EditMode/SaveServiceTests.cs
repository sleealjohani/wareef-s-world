#nullable enable
using System.Collections.Generic;
using System.Security.Cryptography;
using NUnit.Framework;
using WareefsWorld.Data;

namespace WareefsWorld.Tests
{
    /// <summary>
    /// Tests for the encrypted save: a clean round-trip, and every flavour of corrupt file resolving to
    /// <see cref="LoadStatus.Corrupt"/> without throwing and without destroying the bad file.
    /// </summary>
    public sealed class SaveServiceTests
    {
        private static byte[] Key()
        {
            var k = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(k);
            return k;
        }

        [Test]
        public void RoundTrip_PreservesProfileAndTasks()
        {
            var store = new InMemoryStore();
            var key = Key();
            var save = new SaveService(store, key);

            var data = new SaveData();
            data.Profile.Level = 4;
            data.Profile.Coins = 120;
            data.Tasks.Add(new TaskItem { Title = "Water the plant", Category = TaskCategory.Home });

            save.Save(data);
            var result = new SaveService(store, key).Load();

            Assert.AreEqual(LoadStatus.Loaded, result.Status);
            Assert.AreEqual(4, result.Data.Profile.Level);
            Assert.AreEqual(120, result.Data.Profile.Coins);
            Assert.AreEqual(1, result.Data.Tasks.Count);
            Assert.AreEqual("Water the plant", result.Data.Tasks[0].Title);
        }

        [Test]
        public void NoFile_ReportsNoSaveFound_WithFreshData()
        {
            var result = new SaveService(new InMemoryStore(), Key()).Load();
            Assert.AreEqual(LoadStatus.NoSaveFound, result.Status);
            Assert.AreEqual(1, result.Data.Profile.Level);
        }

        [Test]
        public void TamperedByte_ReportsCorrupt_DoesNotThrow()
        {
            var store = new InMemoryStore();
            var key = Key();
            new SaveService(store, key).Save(new SaveData());

            byte[] blob = store.Read(SaveService.SaveKey)!;
            blob[blob.Length / 2] ^= 0xFF; // flip a byte in the ciphertext body
            store.Write(SaveService.SaveKey, blob);

            var result = new SaveService(store, key).Load();
            Assert.AreEqual(LoadStatus.Corrupt, result.Status);
        }

        [Test]
        public void WrongKey_ReportsCorrupt()
        {
            var store = new InMemoryStore();
            new SaveService(store, Key()).Save(new SaveData());
            var result = new SaveService(store, Key()).Load(); // different key
            Assert.AreEqual(LoadStatus.Corrupt, result.Status);
        }

        [Test]
        public void TruncatedFile_ReportsCorrupt()
        {
            var store = new InMemoryStore();
            var key = Key();
            new SaveService(store, key).Save(new SaveData());
            store.Write(SaveService.SaveKey, new byte[] { 1, 2, 3 }); // far too short

            var result = new SaveService(store, key).Load();
            Assert.AreEqual(LoadStatus.Corrupt, result.Status);
        }

        [Test]
        public void CorruptLoad_DoesNotDeleteTheBadFile()
        {
            var store = new InMemoryStore();
            var key = Key();
            new SaveService(store, key).Save(new SaveData());
            byte[] original = store.Read(SaveService.SaveKey)!;
            original[10] ^= 0xAA;
            store.Write(SaveService.SaveKey, original);

            new SaveService(store, key).Load();
            Assert.IsTrue(store.Exists(SaveService.SaveKey), "A corrupt file is preserved for inspection, never wiped.");
        }

        private sealed class InMemoryStore : ISaveStore
        {
            private readonly Dictionary<string, byte[]> _map = new();
            public bool Exists(string key) => _map.ContainsKey(key);
            public byte[]? Read(string key) => _map.TryGetValue(key, out var v) ? (byte[])v.Clone() : null;
            public void Write(string key, byte[] data) => _map[key] = (byte[])data.Clone();
            public void Delete(string key) => _map.Remove(key);
        }
    }
}
