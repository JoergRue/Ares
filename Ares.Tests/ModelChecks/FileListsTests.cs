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
using System.Collections.Generic;
using Ares.Data;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// The files of exported elements (the export of an .apkg packs them).
    /// </summary>
    [TestClass]
    public class FileListsTests
    {
        [TestMethod]
        public void GetAllFiles_ExportedMode_ContainsTheFilesOfItsElements()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            IMode mode = project.AddMode("Mode");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect);
            mode.AddElement(DataModule.ElementFactory.CreateModeElement("Door", file));

            IList<IFileElement> files = new FileLists(DuplicateRemoval.IdBased).GetAllFiles(new List<IXmlWritable> { mode });

            CollectionAssert.AreEqual(new List<IFileElement> { file }, new List<IFileElement>(files));
        }

        [TestMethod]
        public void GetAllFiles_ExportedElement_ContainsItsFiles()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("door.wav", SoundFileType.SoundEffect);
            container.AddElement(file);

            IList<IFileElement> files = new FileLists(DuplicateRemoval.IdBased).GetAllFiles(new List<IXmlWritable> { container });

            Assert.AreEqual(1, files.Count);
            Assert.AreEqual("door.wav", files[0].FilePath);
        }

        [TestMethod]
        public void GetAllFiles_CaseSensitivePaths_KeepsFilesThatDifferOnlyInCase()
        {
            // on Linux, Rock/a.mp3 and Rock/A.mp3 are two files
            IList<IFileElement> files = new FileLists(DuplicateRemoval.PathBased, true).GetAllFiles(new List<IXmlWritable> { ContainerWithFilesDifferingInCase() });

            Assert.AreEqual(2, files.Count);
        }

        [TestMethod]
        public void GetAllFiles_CaseInsensitivePaths_RemovesFilesThatDifferOnlyInCase()
        {
            IList<IFileElement> files = new FileLists(DuplicateRemoval.PathBased, false).GetAllFiles(new List<IXmlWritable> { ContainerWithFilesDifferingInCase() });

            Assert.AreEqual(1, files.Count);
        }

        private static ISequentialContainer ContainerWithFilesDifferingInCase()
        {
            ISequentialContainer container = DataModule.ElementFactory.CreateSequentialContainer("Scene");
            container.AddElement(DataModule.ElementFactory.CreateFileElement(System.IO.Path.Combine("Rock", "a.mp3"), SoundFileType.Music));
            container.AddElement(DataModule.ElementFactory.CreateFileElement(System.IO.Path.Combine("Rock", "A.mp3"), SoundFileType.Music));
            return container;
        }
    }
}
