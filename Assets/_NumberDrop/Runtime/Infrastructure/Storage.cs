using System;
using System.IO;
using System.Text;

namespace NumberDrop.Infrastructure
{
    public interface ISaveStorage
    {
        string RootPath { get; }
        bool Exists(string fileName);
        string ReadAllText(string fileName);
        void WriteAllTextAtomic(string fileName, string content, string backupFileName);
        string Quarantine(string fileName, DateTime utcNow);
        string GetFullPath(string fileName);
    }

    public sealed class AtomicFileWriter
    {
        public void Write(string destinationPath, string content, string backupPath)
        {
            if (string.IsNullOrWhiteSpace(destinationPath)) throw new ArgumentException("Destination is required.", nameof(destinationPath));
            if (content == null) throw new ArgumentNullException(nameof(content));

            string directory = Path.GetDirectoryName(destinationPath);
            if (string.IsNullOrWhiteSpace(directory)) throw new InvalidOperationException("Destination directory is invalid.");
            Directory.CreateDirectory(directory);
            string temporaryPath = destinationPath + ".tmp";
            byte[] bytes = new UTF8Encoding(false).GetBytes(content);

            try
            {
                using (FileStream stream = new FileStream(
                    temporaryPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    4096,
                    FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (!File.Exists(destinationPath))
                {
                    File.Move(temporaryPath, destinationPath);
                    return;
                }

                try
                {
                    File.Replace(temporaryPath, destinationPath, backupPath, true);
                }
                catch (PlatformNotSupportedException)
                {
                    PortableReplace(temporaryPath, destinationPath, backupPath);
                }
                catch (IOException)
                {
                    PortableReplace(temporaryPath, destinationPath, backupPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        private static void PortableReplace(string temporaryPath, string destinationPath, string backupPath)
        {
            if (!string.IsNullOrWhiteSpace(backupPath)) File.Copy(destinationPath, backupPath, true);
            File.Delete(destinationPath);
            File.Move(temporaryPath, destinationPath);
        }
    }

    public sealed class JsonSaveStorage : ISaveStorage
    {
        private readonly AtomicFileWriter _writer;

        public JsonSaveStorage(string rootPath, AtomicFileWriter writer)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Storage root is required.", nameof(rootPath));
            RootPath = Path.GetFullPath(rootPath);
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            Directory.CreateDirectory(RootPath);
        }

        public string RootPath { get; }

        public bool Exists(string fileName) { return File.Exists(GetFullPath(fileName)); }

        public string ReadAllText(string fileName)
        {
            return File.ReadAllText(GetFullPath(fileName), Encoding.UTF8);
        }

        public void WriteAllTextAtomic(string fileName, string content, string backupFileName)
        {
            string backupPath = string.IsNullOrWhiteSpace(backupFileName) ? null : GetFullPath(backupFileName);
            _writer.Write(GetFullPath(fileName), content, backupPath);
        }

        public string Quarantine(string fileName, DateTime utcNow)
        {
            string source = GetFullPath(fileName);
            if (!File.Exists(source)) return null;
            string extension = Path.GetExtension(fileName);
            string stem = Path.GetFileNameWithoutExtension(fileName);
            string timestamp = utcNow.ToUniversalTime().ToString("yyyyMMddTHHmmssfffZ", System.Globalization.CultureInfo.InvariantCulture);
            string candidate = stem + ".corrupt." + timestamp + extension;
            int suffix = 1;
            while (Exists(candidate))
            {
                candidate = stem + ".corrupt." + timestamp + "." + suffix + extension;
                suffix++;
            }

            File.Move(source, GetFullPath(candidate));
            return candidate;
        }

        public string GetFullPath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
                throw new ArgumentException("Storage accepts simple file names only.", nameof(fileName));
            string fullPath = Path.GetFullPath(Path.Combine(RootPath, fileName));
            if (!fullPath.StartsWith(RootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Resolved path escaped the storage root.");
            return fullPath;
        }
    }

    public sealed class CorruptSaveHandler
    {
        private readonly ISaveStorage _storage;
        private readonly Action<string> _logError;

        public CorruptSaveHandler(ISaveStorage storage, Action<string> logError)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _logError = logError ?? delegate { };
        }

        public string Preserve(string fileName, string reason, DateTime utcNow)
        {
            string quarantined = _storage.Quarantine(fileName, utcNow);
            _logError("Number Drop preserved corrupt file '" + fileName + "' as '" +
                      (quarantined ?? "<missing>") + "'. Reason: " + reason);
            return quarantined;
        }
    }
}
