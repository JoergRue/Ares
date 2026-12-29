/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer, tests added by Norbert Langermann

 This file is part of Ares.

 Ares is free software; you can redistribute it and/or modify
 it under the terms of the GNU General Public License as published by
 the Free Software Foundation; either version 2 of the License, or
 (at your option) any later version.

 Ares is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU General Public License
 along with Ares; if not, write to the Free Software
 Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ares.Data;
using Ares.ModelInfo;
using Ares.Tags;
using Ares.TagsImport;

namespace Ares.Tests.TagsImport
{
    [TestClass]
    public class FileOperationsTests
    {
        // absolute paths of the platform the tests run on
        private static readonly string Root = OperatingSystem.IsWindows() ? (P() + Path.DirectorySeparatorChar) : "/";
        private static readonly string MusicDir = P("Lib", "Music");
        private static readonly string SoundDir = P("Lib", "Sounds");

        private static string P(params string[] parts)
        {
            string path = Root;
            foreach (string part in parts)
                path = Path.Combine(path, part);
            return path;
        }

        [TestMethod]
        public void ContainsLibraryRoot_MusicRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { P("Lib", "Music", "Rock"), MusicDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SoundRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { SoundDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SettingWithTrailingSeparatorAndOtherCase_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { P("lib", "music").ToLowerInvariant() }, (P("Lib", "Music") + Path.DirectorySeparatorChar), SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_OnlyEntriesBelowTheRoots_IsFalse()
        {
            var paths = new[] { P("Lib", "Music", "Rock"), P("Lib", "Music", "Rock", "01.mp3"), P("Lib", "Sounds", "Door.wav"), P("Lib", "Music2") };
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(paths, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_UnsetSoundDirectory_DoesNotMatchEmptyPath()
        {
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(new[] { P("Lib", "Music", "Rock") }, MusicDir, string.Empty));
        }

        [TestMethod]
        public void ContainsLibraryRoot_FolderThatContainsTheNestedSoundsLibrary_IsTrue()
        {
            string nestedSoundDir = P("Lib", "Music", "Audio", "Sounds");
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { P("Lib", "Music", "Audio") }, MusicDir, nestedSoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_FolderBesideTheNestedSoundsLibrary_IsFalse()
        {
            string nestedSoundDir = P("Lib", "Music", "Audio", "Sounds");
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(new[] { P("Lib", "Music", "Audio", "Sounds2"), P("Lib", "Music", "Aud") }, MusicDir, nestedSoundDir));
        }

        [TestMethod]
        public void GetRelativePath_FileInTheDirectory_IsRelative()
        {
            Assert.AreEqual(Path.Combine("Rock", "a.mp3"), FileOperations.GetRelativePath(P("Lib", "Music", "Rock", "a.mp3"), MusicDir));
        }

        [TestMethod]
        public void GetRelativePath_DirectoryWithTrailingSeparator_KeepsTheFirstCharacter()
        {
            Assert.AreEqual(Path.Combine("Rock", "a.mp3"), FileOperations.GetRelativePath(P("Lib", "Music", "Rock", "a.mp3"), MusicDir + Path.DirectorySeparatorChar));
        }

        [TestMethod]
        public void GetRelativePath_SiblingWhoseNameStartsWithTheDirectoryName_IsNull()
        {
            Assert.IsNull(FileOperations.GetRelativePath(P("Lib", "Music Sounds", "x.mp3"), MusicDir));
            Assert.IsNull(FileOperations.GetRelativePath(P("Lib", "MusicBackup", "Rock", "a.mp3"), MusicDir));
        }

        [TestMethod]
        public void GetRelativePath_TheDirectoryItself_IsNull()
        {
            Assert.IsNull(FileOperations.GetRelativePath(MusicDir, MusicDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_MusicFileIntoSoundsRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.IsMoveAcrossLibraries(new[] { P("Lib", "Music", "AlbumA", "a.mp3") }, SoundDir, MusicDir, SoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_SoundFolderIntoMusicSubfolder_IsTrue()
        {
            Assert.IsTrue(FileOperations.IsMoveAcrossLibraries(new[] { P("Lib", "Sounds", "Doors") }, P("Lib", "Music", "AlbumA"), MusicDir, SoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_OneOfSeveralFilesFromTheOtherLibrary_IsTrue()
        {
            var paths = new[] { P("Lib", "Sounds", "Door.wav"), P("Lib", "Music", "AlbumA", "a.mp3") };
            Assert.IsTrue(FileOperations.IsMoveAcrossLibraries(paths, P("Lib", "Sounds", "Doors"), MusicDir, SoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_SettingWithTrailingSeparatorAndOtherCase_IsTrue()
        {
            Assert.IsTrue(FileOperations.IsMoveAcrossLibraries(new[] { P("lib", "music", "a.mp3").ToLowerInvariant() }, P("lib", "sounds").ToLowerInvariant(), (P("Lib", "Music") + Path.DirectorySeparatorChar), (P("Lib", "Sounds") + Path.DirectorySeparatorChar)));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_WithinMusic_IsFalse()
        {
            Assert.IsFalse(FileOperations.IsMoveAcrossLibraries(new[] { P("Lib", "Music", "AlbumA", "a.mp3") }, P("Lib", "Music", "AlbumB"), MusicDir, SoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_FromOutsideTheLibraries_IsFalse()
        {
            var paths = new[] { P("Downloads", "a.mp3"), P("Lib", "Music2", "b.mp3") };
            Assert.IsFalse(FileOperations.IsMoveAcrossLibraries(paths, SoundDir, MusicDir, SoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_SoundsInsideMusicDirectory_MusicFileIntoSoundsIsTrue()
        {
            string nestedSoundDir = P("Lib", "Music", "Sounds");
            Assert.IsTrue(FileOperations.IsMoveAcrossLibraries(new[] { P("Lib", "Music", "a.mp3") }, nestedSoundDir, MusicDir, nestedSoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_SoundsInsideMusicDirectory_WithinSoundsIsFalse()
        {
            string nestedSoundDir = P("Lib", "Music", "Sounds");
            Assert.IsFalse(FileOperations.IsMoveAcrossLibraries(new[] { P("Lib", "Music", "Sounds", "Door.wav") }, P("Lib", "Music", "Sounds", "Doors"), MusicDir, nestedSoundDir));
        }

        [TestMethod]
        public void IsMoveAcrossLibraries_UnsetSoundDirectory_IsFalse()
        {
            Assert.IsFalse(FileOperations.IsMoveAcrossLibraries(new[] { P("Other", "a.mp3") }, P("Lib", "Music", "AlbumA"), MusicDir, string.Empty));
        }
    }

    [TestClass]
    public class FileOperationsCopyTests
    {
        private string m_Root;
        private string m_MusicDir;
        private string m_AlbumA;
        private string m_AlbumB;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            m_MusicDir = Path.Combine(m_Root, "Music");
            m_AlbumA = Path.Combine(m_MusicDir, "AlbumA");
            m_AlbumB = Path.Combine(m_MusicDir, "AlbumB");
            Directory.CreateDirectory(m_AlbumA);
            Directory.CreateDirectory(m_AlbumB);
        }

        [TestCleanup]
        public void TearDown()
        {
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void Copy_FileOntoSameNamedFile_KeepsExistingFile()
        {
            string source = CreateFile(m_AlbumA, "01 Intro.mp3", "from A");
            string existing = CreateFile(m_AlbumB, "01 Intro.mp3", "from B");

            Copy(m_AlbumB, source);

            Assert.AreEqual("from B", File.ReadAllText(existing));
        }

        [TestMethod]
        public void Copy_FileOntoSameNamedFile_CopiesUnderNumberedName()
        {
            string source = CreateFile(m_AlbumA, "01 Intro.mp3", "from A");
            CreateFile(m_AlbumB, "01 Intro.mp3", "from B");

            Copy(m_AlbumB, source);

            string copy = Path.Combine(m_AlbumB, "01 Intro (2).mp3");
            Assert.IsTrue(File.Exists(copy), "copy with numbered name expected");
            Assert.AreEqual("from A", File.ReadAllText(copy));
        }

        [TestMethod]
        public void Copy_FileWhenNumberedNameIsTaken_UsesNextFreeNumber()
        {
            string source = CreateFile(m_AlbumA, "01 Intro.mp3", "from A");
            CreateFile(m_AlbumB, "01 Intro.mp3", "from B");
            string taken = CreateFile(m_AlbumB, "01 Intro (2).mp3", "older copy");

            Copy(m_AlbumB, source);

            Assert.AreEqual("older copy", File.ReadAllText(taken));
            string copy = Path.Combine(m_AlbumB, "01 Intro (3).mp3");
            Assert.IsTrue(File.Exists(copy), "copy with next free number expected");
            Assert.AreEqual("from A", File.ReadAllText(copy));
        }

        [TestMethod]
        public void Copy_FolderOntoSameNamedFolder_CopiesUnderNumberedNameAndKeepsExisting()
        {
            string sourceFolder = Path.Combine(m_AlbumA, "Battle");
            Directory.CreateDirectory(sourceFolder);
            CreateFile(sourceFolder, "Drums.mp3", "from A");
            string existingFolder = Path.Combine(m_AlbumB, "Battle");
            Directory.CreateDirectory(existingFolder);
            string existing = CreateFile(existingFolder, "Drums.mp3", "from B");

            Copy(m_AlbumB, sourceFolder);

            Assert.AreEqual("from B", File.ReadAllText(existing));
            string copy = Path.Combine(m_AlbumB, "Battle (2)", "Drums.mp3");
            Assert.IsTrue(File.Exists(copy), "folder copy with numbered name expected");
            Assert.AreEqual("from A", File.ReadAllText(copy));
        }

        [TestMethod]
        public void Copy_FolderWithDotInName_NumbersTheWholeName()
        {
            string sourceFolder = Path.Combine(m_AlbumA, "Vol. 2");
            Directory.CreateDirectory(sourceFolder);
            CreateFile(sourceFolder, "Drums.mp3", "from A");
            Directory.CreateDirectory(Path.Combine(m_AlbumB, "Vol. 2"));

            Copy(m_AlbumB, sourceFolder);

            Assert.IsTrue(Directory.Exists(Path.Combine(m_AlbumB, "Vol. 2 (2)")), "folder name numbered as a whole expected");
        }

        [TestMethod]
        public void CopyOrMoveAsync_WithoutAdaptedElementsCollection_Throws()
        {
            var elements = new Dictionary<string, object>();

            Assert.ThrowsExactly<ArgumentNullException>(() =>
                FileOperations.CopyOrMoveAsync(new NullProgressMonitor(), null, m_MusicDir, m_MusicDir, elements, true, m_AlbumB, CancellationToken.None, null));
        }

        [TestMethod]
        public void Copy_FileIntoItsOwnFolder_DoesNothing()
        {
            string source = CreateFile(m_AlbumA, "01 Intro.mp3", "from A");

            Copy(m_AlbumA, source);

            Assert.AreEqual("from A", File.ReadAllText(source));
            CollectionAssert.AreEqual(new[] { source }, Directory.GetFileSystemEntries(m_AlbumA));
        }

        private static string CreateFile(string folder, string name, string content)
        {
            string path = Path.Combine(folder, name);
            File.WriteAllText(path, content);
            return path;
        }

        private void Copy(string targetPath, string source)
        {
            var elements = new Dictionary<string, object> { { source, null } };
            Task task = FileOperations.CopyOrMoveAsync(new NullProgressMonitor(), null, m_MusicDir, m_MusicDir, elements, false, targetPath, CancellationToken.None, new List<IFileElement>());
            try
            {
                task.Wait();
            }
            catch (AggregateException ex) when (ex.InnerException is TagsDbException)
            {
                // No tags database is open in the tests. The files are copied before the tags are adapted.
            }
        }

        private class NullProgressMonitor : IProgressMonitor
        {
            public bool Canceled { get { return false; } }
            public void IncreaseProgress(double percent) { }
            public void IncreaseProgress(double percent, string text) { }
            public void SetProgress(int percent, string text) { }
            public void SetIndeterminate(string text) { }
        }
    }

    /// <summary>
    /// Moves that stop part-way. Works on temp folders and a fresh tags database
    /// in a temp directory, never on the user's library or tags database.
    /// </summary>
    [TestClass]
    public class FileOperationsMoveTests
    {
        private string m_Root;
        private string m_MusicDir;
        private string m_SoundsDir;
        private string m_AlbumA;
        private string m_AlbumB;
        private string m_FileA;
        private string m_FileB;
        private int m_TagId;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            m_MusicDir = Path.Combine(m_Root, "Music");
            m_SoundsDir = Path.Combine(m_Root, "Sounds");
            m_AlbumA = Path.Combine(m_MusicDir, "AlbumA");
            m_AlbumB = Path.Combine(m_MusicDir, "AlbumB");
            Directory.CreateDirectory(m_AlbumA);
            Directory.CreateDirectory(m_AlbumB);
            Directory.CreateDirectory(m_SoundsDir);
            m_FileA = CreateFile(m_AlbumA, "a.mp3", "a");
            m_FileB = CreateFile(m_AlbumA, "b.mp3", "b");

            ITagsDB db = TagsModule.GetTagsDB();
            db.FilesInterface.OpenOrCreateDatabase(Path.Combine(m_Root, "Test.sqlite"));
            ITagsDBWriteByLanguage write = db.GetWriteInterfaceByLanguage(db.TranslationsInterface.GetIdOfLanguage("en"));
            m_TagId = write.AddTag(write.AddCategory("Category"), "Tag");
            db.WriteInterface.AddFileTags(new List<string> { Relative(m_FileA), Relative(m_FileB) },
                new List<IList<int>> { new List<int> { m_TagId }, new List<int> { m_TagId } });
        }

        [TestCleanup]
        public void TearDown()
        {
            TagsModule.GetTagsDB().FilesInterface.CloseDatabase();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void Move_SecondTargetExists_OnlyMovedFileHasTagsAtNewPath()
        {
            CreateFile(m_AlbumB, "b.mp3", "existing");

            Move(new NullProgressMonitor(), CancellationToken.None, m_FileA, m_FileB);

            Assert.IsTrue(File.Exists(Path.Combine(m_AlbumB, "a.mp3")), "a.mp3 should have been moved");
            AssertFilesWithTag(Path.Combine("AlbumB", "a.mp3"), Path.Combine("AlbumA", "b.mp3"));
        }

        [TestMethod]
        public void Move_SecondFileLocked_OnlyMovedFileHasProjectPathAdapted()
        {
            IFileElement elementA = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IFileElement elementB = DataModule.ElementFactory.CreateFileElement(Relative(m_FileB), SoundFileType.Music);
            IProject project = CreateProject(elementA, elementB);

            // b.mp3 can't be moved: the target folder has a file of that name
            CreateFile(m_AlbumB, "b.mp3", "existing");
            Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA, m_FileB);

            Assert.IsTrue(File.Exists(Path.Combine(m_AlbumB, "a.mp3")), "a.mp3 should have been moved");
            Assert.IsTrue(File.Exists(m_FileB), "b.mp3 should not have been moved");
            Assert.AreEqual(Path.Combine("AlbumB", "a.mp3"), elementA.FilePath);
            Assert.AreEqual(Path.Combine("AlbumA", "b.mp3"), elementB.FilePath);
        }

        [TestMethod]
        public void Move_AllFilesSucceed_AllTagsAndProjectPathsAdapted()
        {
            IFileElement elementA = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IFileElement elementB = DataModule.ElementFactory.CreateFileElement(Relative(m_FileB), SoundFileType.Music);
            IProject project = CreateProject(elementA, elementB);

            Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA, m_FileB);

            Assert.IsTrue(File.Exists(Path.Combine(m_AlbumB, "a.mp3")), "a.mp3 should have been moved");
            Assert.IsTrue(File.Exists(Path.Combine(m_AlbumB, "b.mp3")), "b.mp3 should have been moved");
            AssertFilesWithTag(Path.Combine("AlbumB", "a.mp3"), Path.Combine("AlbumB", "b.mp3"));
            Assert.AreEqual(Path.Combine("AlbumB", "a.mp3"), elementA.FilePath);
            Assert.AreEqual(Path.Combine("AlbumB", "b.mp3"), elementB.FilePath);
        }

        [TestMethod]
        public void Move_AllFilesSucceed_ReportsAllAdaptedElements()
        {
            IFileElement elementA = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IFileElement elementB = DataModule.ElementFactory.CreateFileElement(Relative(m_FileB), SoundFileType.Music);
            IProject project = CreateProject(elementA, elementB);

            List<IFileElement> adaptedElements = Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA, m_FileB);

            CollectionAssert.AreEquivalent(new[] { elementA, elementB }, adaptedElements);
        }

        [TestMethod]
        public void Move_SecondFileLocked_ReportsOnlyTheAdaptedElement()
        {
            IFileElement elementA = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IFileElement elementB = DataModule.ElementFactory.CreateFileElement(Relative(m_FileB), SoundFileType.Music);
            IProject project = CreateProject(elementA, elementB);

            List<IFileElement> adaptedElements;
            // b.mp3 can't be moved: the target folder has a file of that name
            CreateFile(m_AlbumB, "b.mp3", "existing");
            adaptedElements = Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA, m_FileB);

            CollectionAssert.AreEquivalent(new[] { elementA }, adaptedElements);
        }

        [TestMethod]
        public void Move_TwoElementsUseTheSameFile_AdaptsAndReportsBoth()
        {
            IFileElement first = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IFileElement second = DataModule.ElementFactory.CreateFileElement(Relative(m_FileA), SoundFileType.Music);
            IProject project = CreateProject(first, second);

            List<IFileElement> adaptedElements = Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA);

            Assert.AreEqual(Path.Combine("AlbumB", "a.mp3"), first.FilePath);
            Assert.AreEqual(Path.Combine("AlbumB", "a.mp3"), second.FilePath);
            CollectionAssert.AreEquivalent(new[] { first, second }, adaptedElements);
        }

        [TestMethod]
        public void Move_FileNotUsedInProject_ReportsNoAdaptedElement()
        {
            IFileElement elementB = DataModule.ElementFactory.CreateFileElement(Relative(m_FileB), SoundFileType.Music);
            IProject project = CreateProject(elementB);

            List<IFileElement> adaptedElements = Move(new NullProgressMonitor(), CancellationToken.None, project, m_FileA);

            Assert.AreEqual(0, adaptedElements.Count);
        }

        [TestMethod]
        public void Move_CancelledAfterFirstFile_OnlyMovedFileHasTagsAtNewPath()
        {
            using (CancellationTokenSource tokenSource = new CancellationTokenSource())
            {
                Move(new CancelOnFirstFileProgressMonitor(tokenSource), tokenSource.Token, m_FileA, m_FileB);
            }

            Assert.IsTrue(File.Exists(Path.Combine(m_AlbumB, "a.mp3")), "a.mp3 should have been moved");
            Assert.IsTrue(File.Exists(m_FileB), "b.mp3 should not have been moved");
            AssertFilesWithTag(Path.Combine("AlbumB", "a.mp3"), Path.Combine("AlbumA", "b.mp3"));
        }

        private string Relative(string path)
        {
            return path.Substring(m_MusicDir.Length + 1);
        }

        private static string CreateFile(string folder, string name, string content)
        {
            string path = Path.Combine(folder, name);
            File.WriteAllText(path, content);
            return path;
        }

        private static IProject CreateProject(params IFileElement[] files)
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            foreach (IFileElement file in files)
                mode.AddElement(DataModule.ElementFactory.CreateModeElement(file.Title, file));
            return project;
        }

        private void Move(IProgressMonitor monitor, CancellationToken token, params string[] sources)
        {
            Move(monitor, token, null, sources);
        }

        /// <returns>the project elements whose paths were reported as adapted</returns>
        private List<IFileElement> Move(IProgressMonitor monitor, CancellationToken token, IProject project, params string[] sources)
        {
            var elements = new Dictionary<string, object>();
            foreach (string source in sources)
                elements.Add(source, null);
            var adaptedElements = new List<IFileElement>();
            Task task = FileOperations.CopyOrMoveAsync(monitor, project, m_MusicDir, m_SoundsDir, elements, true, m_AlbumB, token, adaptedElements);
            try
            {
                task.Wait();
            }
            catch (AggregateException)
            {
                // expected: the move stops part-way
            }
            return adaptedElements;
        }

        private void AssertFilesWithTag(params string[] expectedFiles)
        {
            IList<string> actualFiles = TagsModule.GetTagsDB().ReadInterface.GetAllFilesWithAllTags(new HashSet<int> { m_TagId });
            CollectionAssert.AreEquivalent(expectedFiles, new List<string>(actualFiles),
                "Files with tag: [" + string.Join(", ", actualFiles) + "]");
        }

        private class NullProgressMonitor : IProgressMonitor
        {
            public bool Canceled { get { return false; } }
            public void IncreaseProgress(double percent) { }
            public void IncreaseProgress(double percent, string text) { }
            public void SetProgress(int percent, string text) { }
            public void SetIndeterminate(string text) { }
        }

        /// <summary>
        /// Cancels like the progress dialog's Cancel button, as soon as the first file is reported done.
        /// </summary>
        private class CancelOnFirstFileProgressMonitor : IProgressMonitor
        {
            private readonly CancellationTokenSource m_TokenSource;

            public CancelOnFirstFileProgressMonitor(CancellationTokenSource tokenSource)
            {
                m_TokenSource = tokenSource;
            }

            public bool Canceled { get { return m_TokenSource.IsCancellationRequested; } }
            public void IncreaseProgress(double percent) { }
            public void IncreaseProgress(double percent, string text) { }
            public void SetIndeterminate(string text) { }

            public void SetProgress(int percent, string text)
            {
                if (!string.IsNullOrEmpty(text))
                    m_TokenSource.Cancel();
            }
        }
    }
}
