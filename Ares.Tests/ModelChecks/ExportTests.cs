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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Ares.Data;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Exporting elements as a packed project (.apkg) from temporary music and sounds folders.
    /// The folders are set in the settings in memory only (never saved).
    /// </summary>
    [TestClass]
    public class ExportTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private String m_Root;
        private String m_OldMusicDirectory;
        private String m_OldSoundDirectory;
        private CultureInfo m_OldUICulture;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(m_Root, "Music"));
            Directory.CreateDirectory(Path.Combine(m_Root, "Sounds"));
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            m_OldMusicDirectory = settings.MusicDirectory;
            m_OldSoundDirectory = settings.SoundDirectory;
            settings.MusicDirectory = Path.Combine(m_Root, "Music");
            settings.SoundDirectory = Path.Combine(m_Root, "Sounds");
            // the export runs on a worker thread: its messages follow the default culture
            m_OldUICulture = CultureInfo.DefaultThreadCurrentUICulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        }

        [TestCleanup]
        public void TearDown()
        {
            CultureInfo.DefaultThreadCurrentUICulture = m_OldUICulture;
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            settings.MusicDirectory = m_OldMusicDirectory;
            settings.SoundDirectory = m_OldSoundDirectory;
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void MissingFile_IsNamedAndNoPackageIsWritten()
        {
            File.WriteAllText(Path.Combine(m_Root, "Sounds", "door.wav"), "sound");
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            container.AddElement(DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect));
            container.AddElement(DataModule.ElementFactory.CreateFileElement(Path.Combine("Rock", "gone.mp3"), SoundFileType.Music));
            String innerFile = Path.Combine(m_Root, "Scene.xml");
            File.WriteAllText(innerFile, "<Elements />");
            String package = Path.Combine(m_Root, "Scene.apkg");

            Exception error = Export(new List<IXmlWritable> { container }, innerFile, package);

            String missingFile = Path.Combine(m_Root, "Music", "Rock", "gone.mp3");
            Assert.IsNotNull(error, "export succeeded");
            Assert.AreEqual("The file " + missingFile + " doesn't exist. No package was written.", error.Message);
            Assert.IsFalse(File.Exists(package), "package written");
            Assert.IsFalse(File.Exists(package + ".part"), "temporary package left");
        }

        private static Exception Export(Object data, String innerFile, String package)
        {
            Exception error = null;
            using (ManualResetEventSlim done = new ManualResetEventSlim())
            {
                Exporter.Export(new NoMonitor(), data, innerFile, package, ex =>
                {
                    error = ex;
                    done.Set();
                });
                Assert.IsTrue(done.Wait(Timeout), "export did not finish");
            }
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
