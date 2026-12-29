/*
 Copyright (c) 2026 [Joerg Ruedenauer]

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
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// Where the entries of a packed project (.apkg) are extracted to.
    /// </summary>
    [TestClass]
    public class ImportTargetTests
    {
        private static readonly String Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly String MusicDir = Path.Combine(Root, "Library", "Music");
        private static readonly String SoundDir = Path.Combine(Root, "Library", "Sounds");

        private static String Target(String entryName)
        {
            bool isTagsFile;
            return Importer.GetTargetFileName(entryName, MusicDir, SoundDir, out isTagsFile);
        }

        [TestMethod]
        public void MusicEntry_GoesIntoTheMusicDirectory()
        {
            Assert.AreEqual(Path.Combine(MusicDir, "Rock", "a.mp3"), Target("Music/Rock/a.mp3"));
        }

        [TestMethod]
        public void SoundEntry_GoesIntoTheSoundDirectory()
        {
            Assert.AreEqual(Path.Combine(SoundDir, "Door", "creak.wav"), Target("Sounds/Door/creak.wav"));
        }

        [TestMethod]
        public void ProjectFile_IsTheProjectEntry()
        {
            Assert.AreEqual(String.Empty, Target("Tavern.ares"));
        }

        [TestMethod]
        public void ProjectFileNamedMusic_IsTheProjectEntry()
        {
            Assert.AreEqual(String.Empty, Target("Music night.ares"));
            Assert.AreEqual(String.Empty, Target("Sounds of Aventuria.ares"));
        }

        [TestMethod]
        public void EntryLeavingTheLibrary_IsRefused()
        {
            Assert.ThrowsExactly<ArgumentException>(() => Target("Music/../../Startup/a.exe"));
            Assert.ThrowsExactly<ArgumentException>(() => Target("Sounds/Door/../../../a.exe"));
            Assert.ThrowsExactly<ArgumentException>(() => Target(@"Music\..\..\a.exe"));
        }

        [TestMethod]
        public void EntryIntoTheOtherLibrary_IsRefused()
        {
            Assert.ThrowsExactly<ArgumentException>(() => Target("Music/../Sounds/a.wav"));
        }

        [TestMethod]
        public void AbsoluteEntry_IsRefused()
        {
            Assert.ThrowsExactly<ArgumentException>(() => Target("Music//etc/a.mp3"));
            if (OperatingSystem.IsWindows())
                Assert.ThrowsExactly<ArgumentException>(() => Target("Music/C:/a.mp3")); // on Linux "C:" is a folder name
        }

        [TestMethod]
        public void EntryWithCharactersInvalidInFileNames_IsRefused()
        {
            if (!OperatingSystem.IsWindows())
                return; // ':' and '*' are allowed in file names on Linux
            // "a.mp3:x" would write the alternate data stream x of a.mp3
            Assert.ThrowsExactly<ArgumentException>(() => Target("Music/Rock/a.mp3:x"));
            Assert.ThrowsExactly<ArgumentException>(() => Target("Sounds/Rock:x/a.wav"));
            Assert.ThrowsExactly<ArgumentException>(() => Target("Sounds/a*.wav"));
        }

        [TestMethod]
        public void DotsInsideTheLibrary_AreAllowed()
        {
            Assert.AreEqual(Path.Combine(MusicDir, "Rock", "a.mp3"), Target("Music/Rock/Folk/../a.mp3"));
            Assert.AreEqual(Path.Combine(MusicDir, "..a.mp3"), Target("Music/..a.mp3"));
        }

        [TestMethod]
        public void TagsFile_IsRecognized()
        {
            bool isTagsFile;
            Assert.IsNull(Importer.GetTargetFileName("Music/aresmusictags.jsv", MusicDir, SoundDir, out isTagsFile));
            Assert.IsTrue(isTagsFile);
        }
    }
}
