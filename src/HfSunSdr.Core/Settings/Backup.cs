// CWKey FT-991A Edition (DA6NEL) — Sichern und Wiederherstellen: Einstellungen, Makros, Logbuch und Contest-Logs in einer Datei
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HfSunSdr.Settings
{
    /// <summary>Was in eine Sicherung kommt bzw. aus ihr übernommen wird.</summary>
    public sealed class BackupParts
    {
        public bool Settings { get; set; } = true;
        public bool Log { get; set; } = true;
        public bool Contest { get; set; } = true;
        public bool Credentials { get; set; }
    }

    /// <summary>Inhalt einer Sicherungsdatei, für die Vorschau beim Wiederherstellen.</summary>
    public sealed record BackupInfo(DateTime CreatedUtc, string Version, bool HasSettings, int Macros, int LogQsos, int ContestFiles, bool HasCredentials);

    /// <summary>
    /// Eine Sicherung ist eine ZIP-Datei (*.cwkbak) mit settings.json (Einstellungen und Makros), log/… (die ADIF-Datei und
    /// ihr Upload-Status), contest/… (Contest-Logbücher) und info.json. Zugangsdaten (QRZ, Club Log, HRDLog) werden nur
    /// mitgenommen, wenn das gewünscht ist; sonst sind die Felder in der Sicherung leer.
    /// </summary>
    public static class Backup
    {
        public const string Extension = "cwkbak";
        private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
        private static readonly string[] Secrets = { "QrzApiKey", "QrzPassword", "ClubLogPassword", "ClubLogApiKey", "HrdLogCode" };

        public static string ContestFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Brand.DocsFolder, "Contest");
        public static string AutoFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Brand.DocsFolder, "Sicherungen");

        public static string SuggestedName(DateTime local) => $"CWKey-Sicherung-{local:yyyy-MM-dd_HHmm}.{Extension}";

        /// <summary>Sicherung schreiben.</summary>
        public static void Create(string zipPath, AppSettings s, string logFile, BackupParts parts, string version)
        {
            string? dir = Path.GetDirectoryName(zipPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = zipPath + ".tmp";
            if (File.Exists(tmp)) File.Delete(tmp);
            int qsos = 0, contest = 0;
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                if (parts.Settings)
                {
                    var node = JsonNode.Parse(JsonSerializer.Serialize(s, Opts)) as JsonObject ?? new JsonObject();
                    if (!parts.Credentials) foreach (var k in Secrets) if (node.ContainsKey(k)) node[k] = "";
                    Text(zip, "settings.json", node.ToJsonString(Opts));
                }
                if (parts.Log && File.Exists(logFile))
                {
                    zip.CreateEntryFromFile(logFile, "log/" + Path.GetFileName(logFile));
                    if (File.Exists(logFile + ".upload.json")) zip.CreateEntryFromFile(logFile + ".upload.json", "log/" + Path.GetFileName(logFile) + ".upload.json");
                    qsos = HfSunSdr.Logging.LogBook.Load(logFile).Entries.Count;
                }
                if (parts.Contest && Directory.Exists(ContestFolder))
                    foreach (var f in Directory.GetFiles(ContestFolder, "*.adi"))
                    {
                        zip.CreateEntryFromFile(f, "contest/" + Path.GetFileName(f));
                        contest++;
                    }
                var info = new BackupInfo(DateTime.UtcNow, version, parts.Settings, parts.Settings ? s.Macros.Count : 0, qsos, contest, parts.Settings && parts.Credentials);
                Text(zip, "info.json", JsonSerializer.Serialize(info));
            }
            File.Move(tmp, zipPath, true);
        }

        private static void Text(ZipArchive zip, string name, string text)
        {
            var e = zip.CreateEntry(name);
            using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
            w.Write(text);
        }

        private static string ReadText(ZipArchiveEntry e)
        {
            using var r = new StreamReader(e.Open(), Encoding.UTF8);
            return r.ReadToEnd();
        }

        public static BackupInfo ReadInfo(string zipPath)
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var e = zip.GetEntry("info.json");
            if (e != null)
                try { var i = JsonSerializer.Deserialize<BackupInfo>(ReadText(e)); if (i != null) return i; } catch { }
            return new BackupInfo(File.GetLastWriteTimeUtc(zipPath), "?", zip.GetEntry("settings.json") != null, 0,
                0, zip.Entries.Count(x => x.FullName.StartsWith("contest/", StringComparison.Ordinal)), false);
        }

        /// <summary>
        /// Wiederherstellen: vorher wird der jetzige Stand automatisch gesichert. Einstellungen ersetzen die jetzigen
        /// (Zugangsdaten bleiben, wenn die Sicherung keine enthält). Das Logbuch wird zusammengeführt (Doppelte fallen weg)
        /// oder ersetzt. Contest-Dateien kommen in den Contest-Ordner. Zurück: die neuen Einstellungen (oder null).
        /// </summary>
        public static AppSettings? Restore(string zipPath, AppSettings current, string logFile, BackupParts parts, bool mergeLog, string version)
        {
            try { Create(Path.Combine(AutoFolder, $"vor-Wiederherstellen-{DateTime.Now:yyyy-MM-dd_HHmmss}.{Extension}"), current, logFile, new BackupParts { Credentials = true }, version); } catch { }
            AppSettings? result = null;
            using var zip = ZipFile.OpenRead(zipPath);
            if (parts.Settings && zip.GetEntry("settings.json") is { } se)
            {
                var restored = JsonSerializer.Deserialize<AppSettings>(ReadText(se), Opts);
                if (restored != null)
                {
                    if (string.IsNullOrEmpty(restored.QrzApiKey)) restored.QrzApiKey = current.QrzApiKey;
                    if (string.IsNullOrEmpty(restored.QrzPassword)) restored.QrzPassword = current.QrzPassword;
                    if (string.IsNullOrEmpty(restored.ClubLogPassword)) restored.ClubLogPassword = current.ClubLogPassword;
                    if (string.IsNullOrEmpty(restored.ClubLogApiKey)) restored.ClubLogApiKey = current.ClubLogApiKey;
                    if (string.IsNullOrEmpty(restored.HrdLogCode)) restored.HrdLogCode = current.HrdLogCode;
                    // die Logdatei bleibt dort, wo sie auf diesem PC liegt
                    restored.LogFile = current.LogFile;
                    result = restored;
                }
            }
            if (parts.Log)
            {
                var le = zip.Entries.FirstOrDefault(x => x.FullName.StartsWith("log/", StringComparison.Ordinal) && x.FullName.EndsWith(".adi", StringComparison.OrdinalIgnoreCase));
                if (le != null)
                {
                    using var ms = new MemoryStream();
                    using (var st = le.Open()) st.CopyTo(ms);
                    var incoming = new List<HfSunSdr.Logging.LogEntry>();
                    foreach (var f in HfSunSdr.Logging.AdifLog.Records(ms.ToArray()))
                    {
                        if (!f.TryGetValue("CALL", out var c) || c.Length == 0) continue;
                        var e = new HfSunSdr.Logging.LogEntry();
                        foreach (var kv in f) e.Fields[kv.Key.ToUpperInvariant()] = kv.Value;
                        incoming.Add(e);
                    }
                    var book = mergeLog ? HfSunSdr.Logging.LogBook.Load(logFile) : new HfSunSdr.Logging.LogBook(logFile);
                    var keys = new HashSet<string>(book.Entries.Select(e => e.Key));
                    foreach (var e in incoming) if (keys.Add(e.Key)) book.Entries.Add(e);
                    book.Entries.Sort((a, b) => a.Utc.CompareTo(b.Utc));
                    book.Save();
                    var ue = zip.Entries.FirstOrDefault(x => x.FullName.StartsWith("log/", StringComparison.Ordinal) && x.FullName.EndsWith(".upload.json", StringComparison.OrdinalIgnoreCase));
                    if (ue != null)
                    {
                        var state = HfSunSdr.Logging.UploadState.Load(logFile);
                        try
                        {
                            var items = JsonSerializer.Deserialize<Dictionary<string, HfSunSdr.Logging.UploadInfo>>(ReadText(ue));
                            if (items != null) foreach (var kv in items) if (!state.Has(kv.Key)) { var i = state.Get(kv.Key); i.Qrz = kv.Value.Qrz; i.QrzMsg = kv.Value.QrzMsg; i.QrzId = kv.Value.QrzId; i.Cl = kv.Value.Cl; i.ClMsg = kv.Value.ClMsg; i.Hrd = kv.Value.Hrd; i.HrdMsg = kv.Value.HrdMsg; }
                        }
                        catch { }
                        state.Save();
                    }
                }
            }
            if (parts.Contest)
            {
                Directory.CreateDirectory(ContestFolder);
                foreach (var ce in zip.Entries.Where(x => x.FullName.StartsWith("contest/", StringComparison.Ordinal) && x.Name.Length > 0))
                {
                    string target = Path.Combine(ContestFolder, ce.Name);
                    if (File.Exists(target)) File.Copy(target, target + ".bak", true);
                    ce.ExtractToFile(target, true);
                }
            }
            return result;
        }

        /// <summary>Automatische Sicherung beim Beenden: die letzten <paramref name="keep"/> bleiben.</summary>
        public static void Auto(AppSettings s, string logFile, string version, int keep = 10)
        {
            Directory.CreateDirectory(AutoFolder);
            Create(Path.Combine(AutoFolder, SuggestedName(DateTime.Now)), s, logFile, new BackupParts { Credentials = false }, version);
            var old = new DirectoryInfo(AutoFolder).GetFiles("CWKey-Sicherung-*." + Extension).OrderByDescending(f => f.LastWriteTimeUtc).Skip(keep);
            foreach (var f in old) try { f.Delete(); } catch { }
        }
    }
}
