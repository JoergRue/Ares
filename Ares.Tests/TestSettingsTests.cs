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
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests
{
    [TestClass]
    public class TestSettingsTests
    {
        [TestMethod]
        public void Folders_AreTheTemporaryFoldersOfTheTestRun()
        {
            Ares.Settings.Settings settings = Ares.Settings.Settings.Instance;

            Assert.AreEqual(TestSettings.MusicDirectory, settings.MusicDirectory);
            Assert.AreEqual(TestSettings.SoundDirectory, settings.SoundDirectory);
        }

        [TestMethod]
        public void TestsWithSettingsOfTheirOwn_LoadTheSettingsOfTheTestRunAgain()
        {
            Ares.Tests.Settings.SettingsSyncTests syncTests = new Ares.Tests.Settings.SettingsSyncTests();
            syncTests.SetUp();
            syncTests.TearDown();
            Folders_AreTheTemporaryFoldersOfTheTestRun();

            Ares.Tests.Settings.SettingsDirectoryTests directoryTests = new Ares.Tests.Settings.SettingsDirectoryTests();
            directoryTests.SetUp();
            directoryTests.RelativeFolders_AreResolvedAgainstSettingsFolder_AndStayRelativeWhenSaved();
            directoryTests.TearDown();
            Folders_AreTheTemporaryFoldersOfTheTestRun();
        }
    }
}
