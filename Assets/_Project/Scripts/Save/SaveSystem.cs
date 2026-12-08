using System;
using System.IO;
using UnityEngine;

namespace GasSafari.Save
{
    // JSON en persistentDataPath/save.json con escritura atómica y copia .bak (docs/10 §13).
    public sealed class SaveSystem
    {
        private const string FILE_NAME = "save.json";

        private readonly string path;

        public SaveSystem(string filePath)
        {
            path = filePath;
        }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FILE_NAME);

        public string FilePath => path;
        public string BackupPath => path + ".bak";

        // Si el JSON falla, el .bak; si tampoco, datos nuevos.
        public SaveData Load()
        {
            if (TryRead(path, out var data) || TryRead(BackupPath, out data))
                return SaveMigrator.Migrate(data);

            if (File.Exists(path) || File.Exists(BackupPath))
                Debug.LogWarning("Guardado ilegible: se empieza con datos nuevos (" + path + ")");
            return new SaveData();
        }

        // Archivo temporal → reemplazo atómico → copia .bak del guardado anterior.
        public bool Save(SaveData data)
        {
            string json = JsonUtility.ToJson(data, true);
            string target = Path.GetFullPath(path);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.WriteAllText(temp, json);
                    if (File.Exists(target))
                        File.Replace(temp, target, target + ".bak");
                    else
                        File.Move(temp, target);
                    return true;
                }
                catch (Exception error) when (IsFileAccessError(error))
                {
                    if (attempt == 1)
                        Debug.LogWarning($"No se pudo guardar la partida en «{target}». Comprueba que la carpeta permita escritura y que el archivo no esté en uso. {error.Message}");
                }
                finally
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch (Exception error) when (IsFileAccessError(error))
                    {
                        // La misma restricción que impidió guardar puede impedir borrar el temporal.
                    }
                }
            }
            return false;
        }

        private static bool IsFileAccessError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException;

        private static bool TryRead(string file, out SaveData data)
        {
            data = null;
            if (!File.Exists(file))
                return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
                return data != null;
            }
            catch (Exception error) when (error is ArgumentException || IsFileAccessError(error))
            {
                return false;
            }
        }
    }
}
