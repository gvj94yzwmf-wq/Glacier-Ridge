using System;
using System.IO;

namespace AlpineResort.Sim
{
    /// <summary>File-backed season persistence independent of Unity's platform path.</summary>
    public static class SaveFileStore
    {
        public static bool Save(string path, ResortSim sim, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(path))
            {
                error = "The season save path is empty.";
                return false;
            }
            if (sim == null)
            {
                error = "There is no season to save.";
                return false;
            }

            string temporary = path + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                // Serialize before touching the current save, then commit via a same-directory rename.
                string encoded = SaveCodec.Save(sim);
                File.WriteAllText(temporary, encoded);
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(temporary, path, null);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(path);
                        File.Move(temporary, path);
                    }
                }
                else
                    File.Move(temporary, path);
                return true;
            }
            catch (Exception exception)
            {
                try
                {
                    if (File.Exists(temporary))
                        File.Delete(temporary);
                }
                catch (Exception)
                {
                    // Preserve the original storage error; a leftover temp file is ignored on load.
                }
                error = "Could not save: " + exception.Message;
                return false;
            }
        }

        public static ResortSim Load(string path, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(path))
            {
                error = "The season save path is empty.";
                return null;
            }

            string temporary = path + ".tmp";
            if (!File.Exists(path) && File.Exists(temporary))
            {
                try
                {
                    File.Move(temporary, path);
                }
                catch (Exception)
                {
                    // If recovery cannot commit, report the regular missing-save condition below.
                }
            }

            try
            {
                if (!File.Exists(path))
                {
                    error = "No saved season yet.";
                    return null;
                }
                string text = File.ReadAllText(path);
                ResortSim sim;
                if (!SaveCodec.TryLoad(text, out sim, out error))
                    return null;
                return sim;
            }
            catch (Exception exception)
            {
                error = "Could not read the save: " + exception.Message;
                return null;
            }
        }

        public static void Delete(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
                if (File.Exists(path + ".tmp"))
                    File.Delete(path + ".tmp");
            }
            catch (Exception)
            {
                // Starting a new season can proceed; the next successful save replaces this one.
            }
        }
    }
}
