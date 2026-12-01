using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>What's kept between runs and launches (GameDesign §3 "The hub"). Add fields at the end; old saves
    /// load with the new fields at their defaults.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        /// <summary>The bird-snatch cold open has played (first launch only).</summary>
        public bool seenIntro;
        /// <summary>The meta currency (bosses drop them; spent at the workbench). Step 5.</summary>
        public int trashTokens;
        /// <summary>Unlocked hub NPCs / stations / workbench upgrades, by id (e.g. "BadgerSensei").</summary>
        public List<string> unlocks = new();
        public int runsStarted, deaths, wins;
        /// <summary>How the last run ended: 0 = no run / abandoned, 1 = died, 2 = won (NPCs react to it).</summary>
        public int lastRun;
        /// <summary>Bosses beaten in the last run, and in total.</summary>
        public int lastRunBosses, bossKills;
        /// <summary>Hub NPCs you've talked to (their first-meeting talk is done).</summary>
        public List<string> met = new();
        /// <summary>The Common smithed at the workbench, waiting for the next run (Upgrade asset name; "" = none).</summary>
        public string smithedItem = "";
    }

    /// <summary>
    /// The save file: JSON at <c>Application.persistentDataPath/save.json</c>, loaded on first use and written by
    /// <see cref="Write"/>. Delete it with *Raccooninja ▸ Dev ▸ Delete Save File* (or the pause menu's dev option).
    /// </summary>
    public static class SaveFile
    {
        private const string FileName = "save.json";
        private static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => data = null; // re-read from disk each Play (no domain reload)

        private static void Load()
        {
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read the save file ({FilePath}): {e.Message}. Starting fresh.");
                data = null;
            }
            data ??= new SaveData();
            data.unlocks ??= new List<string>();
            data.met ??= new List<string>();
            data.smithedItem ??= "";
        }

        /// <summary>Save to disk (written to a temp file first, so a crash mid-write can't corrupt the save).</summary>
        public static void Write()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't write the save file ({FilePath}): {e.Message}");
            }
        }

        public static bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && Data.unlocks.Contains(id);

        /// <summary>Unlock <paramref name="id"/> (and save, unless <paramref name="write"/> is false). False if it was already unlocked.</summary>
        public static bool Unlock(string id, bool write = true)
        {
            if (string.IsNullOrEmpty(id) || IsUnlocked(id)) return false;
            Data.unlocks.Add(id);
            if (write) Write();
            return true;
        }

        /// <summary>Start over: deletes the file (the next launch plays the cold open again).</summary>
        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning($"Couldn't delete the save file: {e.Message}"); }
            data = new SaveData();
        }
    }
}
