using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;
using System.Threading.Tasks;

using Ares.ModelInfo;
using Ares.Data;

namespace Ares.TagsImport
{
    public class FileOperations
    {
        private IProgressMonitor m_Monitor;
        private CancellationToken m_Token;

        /// <summary>
        /// True if one of the paths is the music or sounds directory itself, or a folder that
        /// contains one of them (if one library lies deeper inside the other).
        /// The library roots must never be deleted, cut or moved.
        /// </summary>
        public static bool ContainsLibraryRoot(IEnumerable<String> paths, String musicDir, String soundsDir)
        {
            String[] roots = new String[] { musicDir, soundsDir }
                .Where(root => !String.IsNullOrEmpty(root))
                .Select(TrimTrailingSeparators)
                .ToArray();
            return paths.Select(TrimTrailingSeparators)
                .Any(path => roots.Any(root => IsInDirectory(root, path)));
        }

        /// <summary>
        /// True if one of the paths lies in the music directory and the target in the sounds
        /// directory, or vice versa. Such a move can't be adapted: element paths are relative
        /// to the library of their file type, and only music files have tags.
        /// </summary>
        public static bool IsMoveAcrossLibraries(IEnumerable<String> paths, String targetPath, String musicDir, String soundsDir)
        {
            String targetLibrary = GetLibraryRoot(targetPath, musicDir, soundsDir);
            if (targetLibrary == null)
                return false;
            return paths.Select(path => GetLibraryRoot(path, musicDir, soundsDir))
                .Any(library => library != null && library != targetLibrary);
        }

        /// <summary>
        /// The library directory (music or sounds) that contains the path, or null.
        /// If one library lies inside the other, the inner one wins.
        /// </summary>
        private static String GetLibraryRoot(String path, String musicDir, String soundsDir)
        {
            return new String[] { musicDir, soundsDir }
                .Where(root => !String.IsNullOrEmpty(root))
                .Select(TrimTrailingSeparators)
                .Where(root => IsInDirectory(TrimTrailingSeparators(path), root))
                .OrderByDescending(root => root.Length)
                .FirstOrDefault();
        }

        private static bool IsInDirectory(String path, String directory)
        {
            return path.Equals(directory, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(directory + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The path relative to the directory, or null if it doesn't lie inside it. 
        /// "D:\Audio Sounds\x.mp3" doesn't lie inside "D:\Audio"; the directory may end with a separator.
        /// </summary>
        public static String GetRelativePath(String path, String directory)
        {
            directory = TrimTrailingSeparators(directory);
            if (directory.Length == 0 || path.Length <= directory.Length + 1 || !IsInDirectory(path, directory))
                return null;
            return path.Substring(directory.Length + 1);
        }

        private static String TrimTrailingSeparators(String path)
        {
            return path.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
        }

        public static Task CopyOrMoveAsync(IProgressMonitor monitor, Ares.Data.IProject project, String musicDir, String soundsDir, System.Collections.Generic.Dictionary<String, object> uniqueElements, 
            bool move, String targetPath, CancellationToken token, ICollection<IFileElement> adaptedElements)
        {
            if (adaptedElements == null)
                throw new ArgumentNullException("adaptedElements");
            FileOperations privateInstance = new FileOperations(monitor, token);
            FileOpData data = new FileOpData();
            data.TargetPath = targetPath;
            data.UniqueElements = uniqueElements;
            data.Project = project;
            data.Move = move;
            data.MusicDirectory = musicDir;
            data.SoundsDirectory = soundsDir;
            data.AdaptedElements = adaptedElements;
            return Task.Factory.StartNew(() => { privateInstance.DoCopyOrMove(data); });
        }

        private class FileOpData
        {
            public System.Collections.Generic.Dictionary<String, object> UniqueElements { get; set; }
            public bool Move { get; set; }
            public String TargetPath { get; set; }
            public Ares.Data.IProject Project { get; set; }
            public String MusicDirectory { get; set; }
            public String SoundsDirectory { get; set; }
            public ICollection<IFileElement> AdaptedElements { get; set; }
        }

        private FileOperations(IProgressMonitor monitor, CancellationToken token)
        {
            m_Monitor = monitor;
            m_Token  = token;
        }

        private void DoCopyOrMove(FileOpData data)
        {
            m_Monitor.SetProgress(0, String.Empty);

            // determine amount to copy / move
            long allBytes = 0;
            foreach (String file in data.UniqueElements.Keys)
            {
                allBytes += GetBytes(file);
            }

            // Only files that were really moved / copied are recorded, so that
            // a failed or cancelled operation adapts exactly those (see finally).
            System.Collections.Generic.Dictionary<String, String> filesMoved = new Dictionary<String, String>();

            long currentBytes = 0;
            int lastPercent = 0;
            try
            {
                foreach (String file in data.UniqueElements.Keys)
                {
                    String nameOnly = System.IO.Path.GetFileName(file);
                    String fileTargetPath = System.IO.Path.Combine(data.TargetPath, nameOnly);
                    if (file.Equals(fileTargetPath, StringComparison.InvariantCultureIgnoreCase))
                    {
                        currentBytes += GetBytes(fileTargetPath);
                        ReportProgress(currentBytes, allBytes, ref lastPercent, fileTargetPath);
                        continue;
                    }
                    if (!data.Move)
                    {
                        fileTargetPath = GetFreeCopyTargetPath(data.TargetPath, nameOnly, System.IO.Directory.Exists(file));
                    }
                    if (System.IO.Directory.Exists(file))
                    {
                        Dictionary<String, String> filesInDirectory = new Dictionary<String, String>();
                        AddMovedFiles(file, fileTargetPath, filesInDirectory);
                        if (data.Move)
                        {
                            System.IO.Directory.Move(file, fileTargetPath);
                            AddRange(filesMoved, filesInDirectory);
                            currentBytes += GetBytes(fileTargetPath);
                            ReportProgress(currentBytes, allBytes, ref lastPercent, fileTargetPath);
                        }
                        else
                        {
                            CopyDirectory(file, fileTargetPath, ref currentBytes, allBytes, ref lastPercent);
                            AddRange(filesMoved, filesInDirectory);
                        }
                    }
                    else if (System.IO.File.Exists(file))
                    {
                        if (data.Move)
                        {
                            System.IO.File.Move(file, fileTargetPath);
                        }
                        else
                        {
                            System.IO.File.Copy(file, fileTargetPath, true);
                        }
                        filesMoved[file] = fileTargetPath;
                        currentBytes += GetBytes(fileTargetPath);
                        ReportProgress(currentBytes, allBytes, ref lastPercent, fileTargetPath);
                    }
                    m_Token.ThrowIfCancellationRequested();
                }
            }
            finally
            {
                if (data.Move)
                {
                    AdaptElementPaths(filesMoved, data.MusicDirectory, data.SoundsDirectory, data.Project, data.AdaptedElements);
                }
                AdaptTags(filesMoved, data.MusicDirectory, data.Move);
            }
        }

        private static void AddRange(Dictionary<String, String> target, Dictionary<String, String> source)
        {
            foreach (var entry in source)
            {
                target[entry.Key] = entry.Value;
            }
        }

        /// <summary>
        /// A path in targetDir for a copy of nameOnly that overwrites nothing:
        /// "name.ext" if it is free, else "name (2).ext", "name (3).ext", ...
        /// like Windows Explorer's "keep both files". Folder names are numbered as a whole.
        /// </summary>
        private static String GetFreeCopyTargetPath(String targetDir, String nameOnly, bool isDirectory)
        {
            String path = System.IO.Path.Combine(targetDir, nameOnly);
            String baseName = isDirectory ? nameOnly : System.IO.Path.GetFileNameWithoutExtension(nameOnly);
            String extension = isDirectory ? String.Empty : System.IO.Path.GetExtension(nameOnly);
            for (int number = 2; PathExists(path); ++number)
            {
                path = System.IO.Path.Combine(targetDir, String.Format("{0} ({1}){2}", baseName, number, extension));
            }
            return path;
        }

        private static bool PathExists(String path)
        {
            return System.IO.File.Exists(path) || System.IO.Directory.Exists(path);
        }

        private static void AdaptTags(Dictionary<String, String> files, String basePath, bool filesMoved)
        {
            Dictionary<String, String> adaptedFiles = new Dictionary<string, string>();
            List<String> removedFiles = new List<string>();
            foreach (var entry in files)
            {
                String oldRelativePath = GetRelativePath(entry.Key, basePath);
                if (oldRelativePath != null)
                {
                    String newRelativePath = GetRelativePath(entry.Value, basePath);
                    if (newRelativePath != null)
                    {
                        adaptedFiles[oldRelativePath] = newRelativePath;
                    }
                    else if (filesMoved)
                    {
                        removedFiles.Add(oldRelativePath);
                    }
                }
            }
            try
            {
                var dbWrite = Ares.Tags.TagsModule.GetTagsDB().WriteInterface;
                if (filesMoved)
                {
                    dbWrite.MoveFiles(adaptedFiles);
                    if (removedFiles.Count > 0)
                        dbWrite.RemoveFiles(removedFiles);
                }
                else
                {
                    dbWrite.CopyFiles(adaptedFiles);
                }
            }
            catch (Ares.Tags.TagsDbException /*ex*/)
            {
                throw;
            }
        }

        private static void AdaptElementPaths(Dictionary<String, String> filesMoved, String musicDir, String soundsDir, IProject project,
            ICollection<IFileElement> adaptedElements)
        {
            if (project == null)
                return;

            // every element must be adapted, also several elements using the same file
            FileLists lists = new FileLists(DuplicateRemoval.IdBased);
            IList<IFileElement> elements = lists.GetAllFiles(project);
            foreach (IFileElement element in elements)
            {
                String basePath = element.SoundFileType == SoundFileType.Music ? musicDir : soundsDir;
                String currentPath = System.IO.Path.Combine(basePath, element.FilePath);
                if (filesMoved.ContainsKey(currentPath))
                {
                    String newPath = GetRelativePath(filesMoved[currentPath], basePath);
                    if (newPath != null)
                    {
                        element.FilePath = newPath;
                        adaptedElements.Add(element);
                    }
                }
            }
        }

        private void ReportProgress(long currentBytes, long allBytes, ref int lastPercent, String file)
        {
            int currentPercent = (int)(((double)currentBytes / (double)allBytes) * 100.0);
            if (currentPercent > lastPercent)
            {
                lastPercent = currentPercent;
                m_Monitor.SetProgress(currentPercent, System.IO.Path.GetFileName(file));
                m_Token.ThrowIfCancellationRequested();
            }
        }

        private static long GetBytes(String file)
        {
            if (System.IO.Directory.Exists(file))
            {
                System.IO.DirectoryInfo info = new System.IO.DirectoryInfo(file);
                return GetBytes(info);
            }
            else if (System.IO.File.Exists(file))
            {
                return (new System.IO.FileInfo(file)).Length;
            }
            else
                return 0;
        }

        private static long GetBytes(System.IO.DirectoryInfo directoryInfo)
        {
            long sum = 0;
            foreach (System.IO.DirectoryInfo info in directoryInfo.GetDirectories())
                sum += GetBytes(info);
            foreach (System.IO.FileInfo info in directoryInfo.GetFiles())
                sum += info.Length;
            return sum;
        }

        private void CopyDirectory(String source, String destination, ref long currentBytes, long allBytes, ref int lastPercent)
        {
            if (!System.IO.Directory.Exists(destination))
            {
                System.IO.Directory.CreateDirectory(destination);
                System.IO.DirectoryInfo info = new System.IO.DirectoryInfo(source);
                foreach (System.IO.DirectoryInfo subDir in info.GetDirectories())
                {
                    CopyDirectory(subDir.FullName, System.IO.Path.Combine(destination, subDir.Name), ref currentBytes, allBytes, ref lastPercent);
                    m_Token.ThrowIfCancellationRequested();
                }
                foreach (System.IO.FileInfo file in info.GetFiles())
                {
                    System.IO.File.Copy(file.FullName, System.IO.Path.Combine(destination, file.Name), true);
                    currentBytes += GetBytes(file.FullName);
                    ReportProgress(currentBytes, allBytes, ref lastPercent, file.FullName);
                    m_Token.ThrowIfCancellationRequested();
                }
            }
        }

        private static void AddMovedFiles(String source, String destination, Dictionary<String, String> movedFiles)
        {
            System.IO.DirectoryInfo info = new System.IO.DirectoryInfo(source);
            foreach (System.IO.DirectoryInfo subDir in info.GetDirectories())
            {
                AddMovedFiles(subDir.FullName, System.IO.Path.Combine(destination, subDir.Name), movedFiles);
            }
            foreach (System.IO.FileInfo file in info.GetFiles())
            {
                movedFiles[file.FullName] = System.IO.Path.Combine(destination, file.Name);
            }
        }
    }
}
