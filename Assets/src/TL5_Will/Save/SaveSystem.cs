// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using System;
using System.IO;
using System.Threading;
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    /// <summary>
    /// «static» «Caretaker» (Memento pattern) for TL5 Meta Progression.
    /// Owns all file I/O for the persistent save file.
    /// Contains Save() and Load() (plus the members they need).
    /// </summary>
    public static class SaveSystem
    {
        // Name of the save file inside Application.persistentDataPath.
        private const string FileName = "metaprogression.json";

        // Class diagram: - filePath : string
        // Built lazily because Application.persistentDataPath is only safe to read at runtime.
        private static string filePath;
        private static string FilePath =>
            filePath ??= Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>
        /// Interface contract event: OnPersistenceError(string message).
        /// Raised whenever Save cannot complete so callers/UI never claim a failed save succeeded.
        /// </summary>
        public static event Action<string> OnPersistenceError;

        /// <summary>
        /// Serializes currency and upgrade levels to the local save file.
        /// Writes to a temporary file first, then swaps it in, so a crash or
        /// disk error mid-write can never corrupt an existing valid save.
        /// On any failure the existing save is left untouched, the in-memory
        /// state is not modified, and OnPersistenceError is raised.
        /// </summary>
        /// <param name="data">The SaveData memento to persist (must not be null).</param>
        public static void Save(SaveData data)
        {
            // Null is reported as an error instead of throwing.
            if (data == null)
            {
                ReportError("Save failed: SaveData was null.");
                return;
            }

            string path = FilePath;
            string tempPath = path + ".tmp";

            try
            {
                // Pretty-printed JSON (true) keeps the file readable for debugging.
                string json = JsonUtility.ToJson(data, true);

                // Make sure the target folder exists before writing.
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 1. Write the complete new save to a temp file.
                File.WriteAllText(tempPath, json);

                // 2. Swap it in atomically (replace if a save already exists).
                Swap(tempPath, path);
            }
            // Only expected file/path errors are caught; anything else still surfaces as a bug.
            catch (Exception e) when (e is IOException ||
                                      e is UnauthorizedAccessException ||
                                      e is System.Security.SecurityException ||
                                      e is ArgumentException ||
                                      e is NotSupportedException)
            {
                TryDeleteTemp(tempPath);
                ReportError($"Save failed: {e.Message}");
            }
        }

        /// <summary>
        /// Reads and validates the local save file. The file is untrusted input:
        /// currency must be non-negative and there must be one non-negative level
        /// per UpgradeType. If the file is missing, unreadable, or invalid, safe
        /// default progress is returned and OnPersistenceError is raised (a missing
        /// file on first launch is not an error and is not reported).
        /// </summary>
        /// <returns>Validated SaveData, or default progress (0 currency, all levels 0).</returns>
        public static SaveData Load()
        {
            int typeCount = Enum.GetValues(typeof(UpgradeType)).Length;
            string path = FilePath;

            // First launch: no file yet, so return defaults without reporting an error.
            if (!File.Exists(path))
            {
                return Defaults(typeCount);
            }

            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));

                // Validation: the level array must have exactly one entry per UpgradeType.
                // Note: a save from before a new type was added fails here and resets to defaults.
                if (data != null && data.currency >= 0 && data.upgradeLevels != null
                    && data.upgradeLevels.Length == typeCount
                    && Array.TrueForAll(data.upgradeLevels, l => l >= 0))
                {
                    return data;
                }

                ReportError("Load failed: save data failed validation; using defaults.");
            }
            catch (Exception e)
            {
                ReportError($"Load failed: {e.Message}; using defaults.");
            }

            return Defaults(typeCount);
        }

        // ---- Helpers ----

        // Fresh progress: 0 currency and every level at 0.
        private static SaveData Defaults(int typeCount) =>
            new SaveData { currency = 0, upgradeLevels = new int[typeCount] };

        // Logs the error and notifies any listeners.
        private static void ReportError(string message)
        {
            Debug.LogError($"[SaveSystem] {message}");
            OnPersistenceError?.Invoke(message);
        }

        // Removes a leftover temp file after a failed save.
        private static void TryDeleteTemp(string tempPath)
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch (Exception)
            {
                // Best-effort cleanup only; the original error is what gets reported.
            }
        }

        // Replaces the save with the temp file (or moves it if no save exists yet).
        // Retries up to 5 attempts (4 retries, 25 ms apart) for transient file locks; the 5th failure is thrown to Save.
        private static void Swap(string tempPath, string path)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(tempPath, path, null);
                    else File.Move(tempPath, path);
                    return;
                }
                catch (IOException) when (attempt < 4)
                {
                    Thread.Sleep(25); // transient lock; wait and retry
                }
            }
        }
    }
}