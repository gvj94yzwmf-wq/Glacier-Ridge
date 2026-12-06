using System;
using System.IO;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>One autosaved season in the platform's persistent data folder.</summary>
    public static class SaveSystem
    {
        private const string FileName = "glacier-ridge-season.save";

        public static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, FileName); }
        }

        public static bool HasSave
        {
            get
            {
                try
                {
                    return File.Exists(FilePath);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public static bool Save(ResortSim sim, out string error)
        {
            error = null;
            if (sim == null)
            {
                error = "There is no season to save.";
                return false;
            }
            return SaveFileStore.Save(FilePath, sim, out error);
        }

        public static ResortSim Load(out string error)
        {
            return SaveFileStore.Load(FilePath, out error);
        }

        public static void Delete()
        {
            SaveFileStore.Delete(FilePath);
        }
    }
}
