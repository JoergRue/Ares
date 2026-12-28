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
            Task task = FileOperations.CopyOrMoveAsync(new NullProgressMonitor(), null, m_MusicDir, m_MusicDir, elements, false, targetPath, CancellationToken.None);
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
}
