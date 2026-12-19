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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ares.TagsImport;

namespace Ares.Tests.TagsImport
{
    [TestClass]
    public class FileOperationsTests
    {
        private const string MusicDir = @"C:\Lib\Music";
        private const string SoundDir = @"C:\Lib\Sounds";

        [TestMethod]
        public void ContainsLibraryRoot_MusicRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { @"C:\Lib\Music\Rock", MusicDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SoundRoot_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { SoundDir }, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_SettingWithTrailingSeparatorAndOtherCase_IsTrue()
        {
            Assert.IsTrue(FileOperations.ContainsLibraryRoot(new[] { @"c:\lib\music" }, @"C:\Lib\Music\", SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_OnlyEntriesBelowTheRoots_IsFalse()
        {
            var paths = new[] { @"C:\Lib\Music\Rock", @"C:\Lib\Music\Rock\01.mp3", @"C:\Lib\Sounds\Door.wav", @"C:\Lib\Music2" };
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(paths, MusicDir, SoundDir));
        }

        [TestMethod]
        public void ContainsLibraryRoot_UnsetSoundDirectory_DoesNotMatchEmptyPath()
        {
            Assert.IsFalse(FileOperations.ContainsLibraryRoot(new[] { @"C:\Lib\Music\Rock" }, MusicDir, string.Empty));
        }
    }
}
