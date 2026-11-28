using System;
using System.Collections.Generic;
using System.IO;
using ALWTTT.Data;
using ALWTTT.Enums;
using UnityEngine;

namespace ALWTTT.Encounters
{
    /// <summary>
    /// [S11 / D2=A, D14=B] Test gigs read from JSON in the build, so a tester builds gigs
    /// without Unity. Same file format as the editor's cast file («alwttt.audience/1»), but
    /// only its <c>encounters</c> are read: the audience must already exist as assets and is
    /// named by <c>characterId</c> (assets govern; <c>characters</c> in the file are ignored).
    ///
    /// Folder: <c>Application.persistentDataPath/Gigs</c>. On first use it is created with an
    /// example file. Encounters live in memory only (<see cref="GigEncounterSO.CreateRuntime"/>).
    /// </summary>
    public static class S11GigJson
    {
        public const string Format = "alwttt.audience/1";
        private const string AudienceResources = "Data/Characters/Audience";

        [Serializable]
        public class EncounterJson
        {
            public string displayName = "";
            public string venueType = "Venue1";
            public int numberOfSongs = 1;
            public int fansOnWin;
            public int cohesionPenaltyOnLoss;
            public List<string> audience = new();   // characterIds, in stage order; repeats allowed
        }

        [Serializable]
        public class FileJson
        {
            public string format = Format;
            public string note = "";
            public List<EncounterJson> encounters = new();
        }

        /// <summary>File each loaded gig came from (to select a just-exported one).</summary>
        public static readonly Dictionary<GigEncounterSO, string> SourceFile = new();

        public static string FolderPath => Path.Combine(Application.persistentDataPath, "Gigs");

        /// <summary>Audience assets by characterId (and by asset name, as a fallback).</summary>
        public static Dictionary<string, AudienceCharacterData> AudienceById()
        {
            var map = new Dictionary<string, AudienceCharacterData>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in Resources.LoadAll<AudienceCharacterData>(AudienceResources))
            {
                if (a == null) continue;
                if (!string.IsNullOrWhiteSpace(a.CharacterId) && !map.ContainsKey(a.CharacterId))
                    map[a.CharacterId] = a;
                if (!map.ContainsKey(a.name)) map[a.name] = a;
            }
            return map;
        }

        /// <summary>Reads every *.json in the folder. Bad files or gigs are skipped with a log line.</summary>
        public static List<GigEncounterSO> LoadAll()
        {
            var result = new List<GigEncounterSO>();
            SourceFile.Clear();
            try { EnsureFolder(); }
            catch (Exception e)
            {
                Debug.LogWarning($"[S11] Gigs JSON: no puedo crear la carpeta {FolderPath}: {e.Message}");
                return result;
            }

            var byId = AudienceById();
            string[] files = Directory.GetFiles(FolderPath, "*.json");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                string fname = Path.GetFileName(file);
                FileJson data;
                try { data = JsonUtility.FromJson<FileJson>(File.ReadAllText(file)); }
                catch (Exception e)
                {
                    Debug.LogWarning($"[S11] Gigs JSON: «{fname}» no se puede leer ({e.Message}); lo salto.");
                    continue;
                }
                if (data == null || data.encounters == null || data.encounters.Count == 0)
                {
                    Debug.LogWarning($"[S11] Gigs JSON: «{fname}» no tiene «encounters»; lo salto.");
                    continue;
                }

                foreach (var e in data.encounters)
                {
                    if (e == null) continue;
                    string label = string.IsNullOrWhiteSpace(e.displayName)
                        ? Path.GetFileNameWithoutExtension(file) : e.displayName.Trim();

                    var audience = new List<AudienceCharacterData>();
                    var missing = new List<string>();
                    foreach (var id in e.audience ?? new List<string>())
                    {
                        if (string.IsNullOrWhiteSpace(id)) continue;
                        if (byId.TryGetValue(id.Trim(), out var a)) audience.Add(a);
                        else missing.Add(id.Trim());
                    }
                    if (missing.Count > 0)
                        Debug.LogWarning($"[S11] Gigs JSON: «{label}» ({fname}): no existe el público " +
                            $"[{string.Join(", ", missing)}]. Ids válidos: {ValidIds(byId)}.");
                    if (audience.Count == 0)
                    {
                        Debug.LogWarning($"[S11] Gigs JSON: «{label}» ({fname}) se queda sin público; lo salto.");
                        continue;
                    }

                    if (!Enum.TryParse(e.venueType, true, out VenueType venue))
                    {
                        Debug.LogWarning($"[S11] Gigs JSON: «{label}»: venueType «{e.venueType}» no existe; uso Venue1.");
                        venue = VenueType.Venue1;
                    }

                    var so = GigEncounterSO.CreateRuntime(venue, label, audience,
                        e.numberOfSongs, e.fansOnWin, e.cohesionPenaltyOnLoss);
                    result.Add(so);
                    SourceFile[so] = Path.GetFullPath(file);
                    Debug.Log($"[S11] Gigs JSON: «{label}» cargado de {fname} " +
                        $"({audience.Count} en escena, {Mathf.Max(1, e.numberOfSongs)} canción/es).");
                }
            }
            Debug.Log($"[S11] Gigs JSON: {result.Count} gig(s) desde {FolderPath}");
            return result;
        }

        /// <summary>Writes the given selection as a new file and returns its path.</summary>
        public static string Export(string displayName, IList<AudienceCharacterData> audience,
            VenueType venue, int numberOfSongs, int fansOnWin, int cohesionPenaltyOnLoss)
        {
            EnsureFolder();
            var e = new EncounterJson
            {
                displayName = displayName,
                venueType = venue.ToString(),
                numberOfSongs = Mathf.Max(1, numberOfSongs),
                fansOnWin = fansOnWin,
                cohesionPenaltyOnLoss = cohesionPenaltyOnLoss,
            };
            foreach (var a in audience)
                if (a != null) e.audience.Add(string.IsNullOrWhiteSpace(a.CharacterId) ? a.name : a.CharacterId);

            var file = new FileJson { note = "Exportado desde Pruebas (GigSetup). Edita displayName y audience." };
            file.encounters.Add(e);

            string path = Path.Combine(FolderPath, $"gig_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.WriteAllText(path, JsonUtility.ToJson(file, true));
            Debug.Log($"[S11] Gigs JSON: exportado «{displayName}» a {path}");
            return path;
        }

        public static void OpenFolder()
        {
            try { EnsureFolder(); } catch { }
            Application.OpenURL("file:///" + FolderPath.Replace('\\', '/'));
            Debug.Log($"[S11] Gigs JSON: abro la carpeta {FolderPath}");
        }

        private static void EnsureFolder()
        {
            if (Directory.Exists(FolderPath)) return;
            Directory.CreateDirectory(FolderPath);

            // A template the tester can copy: existing ids only.
            var file = new FileJson
            {
                note = "Gigs de prueba. Cada gig nombra al público por su characterId (los ids válidos " +
                       "salen en la consola si uno falla). Se pueden repetir ids. Máximo 4 en escena.",
            };
            file.encounters.Add(new EncounterJson
            {
                displayName = "Ejemplo: ranas y tentáculos",
                numberOfSongs = 1,
                cohesionPenaltyOnLoss = 2,
                audience = new List<string> { "rana_rosa", "tentaculos", "rana_azul" },
            });
            File.WriteAllText(Path.Combine(FolderPath, "ejemplo.json"), JsonUtility.ToJson(file, true));
            Debug.Log($"[S11] Gigs JSON: carpeta creada con «ejemplo.json» en {FolderPath}");
        }

        private static string ValidIds(Dictionary<string, AudienceCharacterData> byId)
        {
            var ids = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in byId.Values)
                if (a != null && !string.IsNullOrWhiteSpace(a.CharacterId)) ids.Add(a.CharacterId);
            return string.Join(", ", ids);
        }
    }
}
