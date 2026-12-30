/*
 Copyright (c) 2026  [Joerg Ruedenauer]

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
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Settings
{
    /// <summary>
    /// Portable settings keep relative music and sound folders (resolved against the settings folder).
    /// </summary>
    [TestClass]
    public class SettingsDirectoryTests
    {
        private String m_Root;
        private String m_SettingsDir;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            m_SettingsDir = Path.Combine(m_Root, "Ares");
            Directory.CreateDirectory(m_SettingsDir);
            File.WriteAllText(Path.Combine(m_SettingsDir, "Ares.Editor.Settings.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<Settings Version=\"1\">\r\n" +
                "  <MusicDirectory>../Music</MusicDirectory>\r\n" +
                "  <SoundsDirectory>../Sounds</SoundsDirectory>\r\n" +
                "</Settings>\r\n");
        }

        [TestCleanup]
        public void TearDown()
        {
            TestSettings.Load();
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void RelativeFolders_AreResolvedAgainstSettingsFolder_AndStayRelativeWhenSaved()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;
            Assert.IsTrue(settings.InitializeWithoutSharedMemory(m_SettingsDir));

            Assert.AreEqual(Path.Combine(m_Root, "Music"), settings.MusicDirectory);
            Assert.AreEqual(Path.Combine(m_Root, "Sounds"), settings.SoundDirectory);

            settings.WriteToFile(m_SettingsDir);

            XElement saved = XElement.Load(Path.Combine(m_SettingsDir, "Ares.Editor.Settings.xml"));
            Assert.AreEqual("../Music", saved.Element("MusicDirectory").Value);
            Assert.AreEqual("../Sounds", saved.Element("SoundsDirectory").Value);
        }
    }
}
