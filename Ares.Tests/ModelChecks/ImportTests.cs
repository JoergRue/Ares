/*
 Copyright (c) 2026  [Norbert Langermann]
 Ares is (c) Joerg Ruedenauer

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
using System.IO;
using System.IO.Compression;
using System.Threading;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Importing a packed project (.apkg) into temporary music and sounds folders.
    /// The folders are set in the settings in memory only (never saved).
    /// </summary>
    [TestClass]
    public class ImportTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private String m_Root;
        private String m_OldMusicDirectory;
        private String m_OldSoundDirectory;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Root);
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            m_OldMusicDirectory = settings.MusicDirectory;
            m_OldSoundDirectory = settings.SoundDirectory;
            settings.MusicDirectory = Path.Combine(m_Root, "Music");
            settings.SoundDirectory = Path.Combine(m_Root, "Sounds");
        }

        [TestCleanup]
        public void TearDown()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            settings.MusicDirectory = m_OldMusicDirectory;
            settings.SoundDirectory = m_OldSoundDirectory;
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void PackageWithDirectoryEntries_IsImported()
        {
            // zip tools that repack a package write entries for the folders too
            String package = Path.Combine(m_Root, "Tavern.apkg");
            using (ZipArchive zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "Tavern.ares", "<Project />");
                zip.CreateEntry("Music/");
                zip.CreateEntry("Music/Rock/");
                WriteEntry(zip, "Music/Rock/a.mp3", "music");
                zip.CreateEntry("Sounds/");
                WriteEntry(zip, "Sounds/door.wav", "sound");
            }
            String target = Path.Combine(m_Root, "Imported", "Tavern.ares");
            Directory.CreateDirectory(Path.GetDirectoryName(target));

            Exception error = Import(package, target);

            Assert.IsNull(error, error?.ToString());
            Assert.AreEqual("<Project />", File.ReadAllText(target));
            Assert.AreEqual("music", File.ReadAllText(Path.Combine(m_Root, "Music", "Rock", "a.mp3")));
            Assert.AreEqual("sound", File.ReadAllText(Path.Combine(m_Root, "Sounds", "door.wav")));
        }

        private static void WriteEntry(ZipArchive zip, String name, String content)
        {
            using (StreamWriter writer = new StreamWriter(zip.CreateEntry(name).Open()))
            {
                writer.Write(content);
            }
        }

        private static Exception Import(String package, String target)
        {
            Exception error = null;
            bool cancelled = false;
            using (ManualResetEventSlim done = new ManualResetEventSlim())
            {
                Importer.Import(new NoMonitor(), package, target, true, null, (ex, wasCancelled) =>
                {
                    error = ex;
                    cancelled = wasCancelled;
                    done.Set();
                });
                Assert.IsTrue(done.Wait(Timeout), "import did not finish");
            }
            Assert.IsFalse(cancelled, "import cancelled");
            return error;
        }

        private class NoMonitor : IProgressMonitor
        {
            public bool Canceled => false;
            public void IncreaseProgress(double percent) { }
            public void IncreaseProgress(double percent, String text) { }
            public void SetProgress(int percent, String text) { }
            public void SetIndeterminate(String text) { }
        }
    }
}
