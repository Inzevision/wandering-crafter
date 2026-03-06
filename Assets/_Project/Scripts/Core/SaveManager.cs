using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace WanderingCrafter.Core
{
    /// <summary>
    /// Handles save/load with AES encryption and migration versioning.
    /// 
    /// Save format: { "version": 3, "data": { ... } }
    /// Bump CURRENT_SAVE_VERSION and add a case in MigrateData() on breaking changes.
    /// </summary>
    public class SaveManager
    {
        private const int CURRENT_SAVE_VERSION = 1;
        private const string SAVE_FILE_NAME = "save.dat";
        private static readonly string SavePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);

        // Replace with a unique key per project — store via Remote Config or native keychain in production
        private static readonly byte[] AesKey = Encoding.UTF8.GetBytes("WC_AES_KEY_32BYT"); // 16/24/32 bytes
        private static readonly byte[] AesIV  = Encoding.UTF8.GetBytes("WC_AES_IV_16BYTE"); // 16 bytes

        public void Save(SaveData data)
        {
            data.version = CURRENT_SAVE_VERSION;
            data.savedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var json = JsonUtility.ToJson(data, prettyPrint: false);
            var encrypted = Encrypt(json);
            File.WriteAllBytes(SavePath, encrypted);

            Debug.Log($"[SaveManager] Saved v{data.version} → {SavePath}");
        }

        public SaveData Load()
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("[SaveManager] No save found — returning default.");
                return new SaveData();
            }

            try
            {
                var encrypted = File.ReadAllBytes(SavePath);
                var json = Decrypt(encrypted);
                var data = JsonUtility.FromJson<SaveData>(json);

                if (data.version < CURRENT_SAVE_VERSION)
                    data = Migrate(data);

                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Load failed: {e.Message} — wiping save.");
                DeleteSave();
                return new SaveData();
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }

        // ── Migration ────────────────────────────────────────────────────────────

        private SaveData Migrate(SaveData data)
        {
            Debug.Log($"[SaveManager] Migrating save from v{data.version} to v{CURRENT_SAVE_VERSION}");

            // Example: for (int v = data.version; v < CURRENT_SAVE_VERSION; v++)
            //   switch(v) { case 1: MigrateV1toV2(data); break; }

            data.version = CURRENT_SAVE_VERSION;
            return data;
        }

        // ── Encryption ───────────────────────────────────────────────────────────

        private static byte[] Encrypt(string plainText)
        {
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV  = AesIV;
            using var encryptor = aes.CreateEncryptor();
            var bytes = Encoding.UTF8.GetBytes(plainText);
            return encryptor.TransformFinalBlock(bytes, 0, bytes.Length);
        }

        private static string Decrypt(byte[] cipherBytes)
        {
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV  = AesIV;
            using var decryptor = aes.CreateDecryptor();
            var plain = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            return Encoding.UTF8.GetString(plain);
        }
    }

    [Serializable]
    public class SaveData
    {
        public int    version;
        public long   savedAt;

        // ── Inventory ─────────────────────────
        public InventorySaveData inventory = new();

        // ── Progression ───────────────────────
        public ProgressionSaveData progression = new();

        // ── World ─────────────────────────────
        public WorldSaveData world = new();
    }

    [Serializable]
    public class InventoryEntry
    {
        public string itemId;
        public int amount;
    }

    [Serializable]
    public class InventorySaveData
    {
        public List<InventoryEntry> entries = new();
    }

    [Serializable] public class ProgressionSaveData { }
    [Serializable] public partial class WorldSaveData { }
}
