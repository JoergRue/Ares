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
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ares.TagsImport;

namespace Ares.Tests.TagsImport
{
    [TestClass]
    public class FileOperationsTests
    {
        // absolute paths of the platform the tests run on
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        private static readonly string MusicDir = Lib("Music");
        private static readonly string SoundDir = Lib("Sounds");

        private static string Lib(params string[] parts)
        {
            string path = Path.Combine(Root, "Lib");
            foreach (string part in parts)
                path = Path.Combine(path, part);
            return path;
        }

        [TestMethod]
        public void ContainsLibraryRoot_MusicRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { Lib("Music", "Rock"), MusicDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SoundRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { SoundDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SettingWithTrailingSeparatorAndOtherCase_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { MusicDir.ToLowerInvariant() }, MusicDir + Path.DirectorySeparatorChar, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_OnlyEntriesBelowTheRoots_IsFalse()
        {
            var paths = new[] { Lib("Music", "Rock"), Lib("Music", "Rock", "01.mp3"), Lib("Sounds", "Door.wav"), Lib("Music2") };
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(paths, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_UnsetSoundDirectory_DoesNotMatchEmptyPath()
        {
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(new[] { Lib("Music", "Rock") }, MusicDir, string.Empty));
        }
    }
}
