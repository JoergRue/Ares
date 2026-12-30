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
using System.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests
{
    /// <summary>
    /// The settings of the test run: loaded from a temporary folder, with temporary
    /// music and sounds folders, so that no test reaches the user's settings or library
    /// (the defaults are the user's music folder).
    /// </summary>
    [TestClass]
    public static class TestSettings
    {
        public static String Root { get; private set; }

        public static String SettingsDirectory => Path.Combine(Root, "Ares");
        public static String MusicDirectory => Path.Combine(Root, "Music");
        public static String SoundDirectory => Path.Combine(Root, "Sounds");

        [AssemblyInitialize]
        public static void InitializeRun(TestContext context)
        {
            Root = Path.Combine(Path.GetTempPath(), "AresTestRun_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(SettingsDirectory);
            Directory.CreateDirectory(MusicDirectory);
            Directory.CreateDirectory(SoundDirectory);
            Load();
        }

        /// <summary>
        /// Loads the settings of the test run (again): for tests that load settings of their own.
        /// </summary>
        public static void Load()
        {
            File.WriteAllText(Path.Combine(SettingsDirectory, "Ares.Editor.Settings.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<Settings Version=\"1\">\r\n" +
                "  <MusicDirectory>" + SecurityElement.Escape(MusicDirectory) + "</MusicDirectory>\r\n" +
                "  <SoundsDirectory>" + SecurityElement.Escape(SoundDirectory) + "</SoundsDirectory>\r\n" +
                "</Settings>\r\n");
            Assert.IsTrue(Ares.Settings.Settings.Instance.InitializeWithoutSharedMemory(SettingsDirectory), "test settings not loaded");
        }

        [AssemblyCleanup]
        public static void CleanUpRun()
        {
            if (Root != null && Directory.Exists(Root))
                Directory.Delete(Root, true);
        }
    }
}
