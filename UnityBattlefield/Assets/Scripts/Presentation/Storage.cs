using System;
using System.Collections.Generic;
using System.IO;
using Middlearth.Domain;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Keeps the records and the saved battles in two JSON files on the device.</summary>
    public sealed class Storage
    {
        [Serializable]
        private sealed class SavedBattles
        {
            public List<SavedBattle> Items = new List<SavedBattle>();
        }

        private const string RecordsFile = "records.json";
        private const string BattlesFile = "battles.json";

        private readonly string _folder;
        private readonly SavedBattles _battles;

        public Storage()
        {
            _folder = Folder ?? Application.persistentDataPath;
            Records = Read<Records>(RecordsFile);
            _battles = Read<SavedBattles>(BattlesFile);
        }

        /// <summary>Null for the usual place. The tests use another one, so they never touch the games of the player.</summary>
        public static string Folder { get; set; }

        public Records Records { get; }

        /// <summary>The newest first.</summary>
        public IReadOnlyList<SavedBattle> Battles => _battles.Items;

        public bool Register(Battle battle)
        {
            Records.Register(battle, DateTime.UtcNow);
            return Write(RecordsFile, Records);
        }

        public bool Save(Battle battle, string name)
        {
            _battles.Items.Insert(0, battle.Save(name, DateTime.UtcNow));
            if (Write(BattlesFile, _battles))
            {
                return true;
            }

            _battles.Items.RemoveAt(0);
            return false;
        }

        private T Read<T>(string file) where T : new()
        {
            var path = Path.Combine(_folder, file);
            if (!File.Exists(path))
            {
                return new T();
            }

            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path)) ?? new T();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning($"{path} could not be read: {e.Message}");
                SetAside(path);
                return new T();
            }
        }

        /// <summary>A damaged file is kept with another name instead of being overwritten by the next save.</summary>
        private static void SetAside(string path)
        {
            try
            {
                File.Copy(path, path + ".damaged", true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning(e.Message);
            }
        }

        /// <summary>Writes a draft and then swaps it, so closing the game halfway never leaves half a file.</summary>
        private bool Write<T>(string file, T data)
        {
            var path = Path.Combine(_folder, file);
            var draft = path + ".tmp";
            try
            {
                Directory.CreateDirectory(_folder);
                File.WriteAllText(draft, JsonUtility.ToJson(data));
                if (File.Exists(path))
                {
                    File.Replace(draft, path, null);
                }
                else
                {
                    File.Move(draft, path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"{path} could not be written: {e.Message}");
                return false;
            }
        }
    }
}
