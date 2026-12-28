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
using System.Linq;
using Ares.Data;
using Ares.ModelInfo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.ModelChecks
{
    /// <summary>
    /// The model checks warn about links that start the element they are in again (T7).
    /// </summary>
    [TestClass]
    public class ReferenceCycleCheckTests
    {
        [TestMethod]
        public void LinkToTheOwnContainer_GetsAWarning()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("A");
            IReferenceElement link = DataModule.ElementFactory.CreateReferenceElement(list.Id);
            list.AddElement(link);
            project.AddMode("Mode").AddElement(DataModule.ElementFactory.CreateModeElement("A", list));

            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);

            ModelError error = Ares.ModelInfo.ModelChecks.Instance.GetErrorsForElement(link).SingleOrDefault();
            Assert.IsNotNull(error, "no warning for the link");
            Assert.AreEqual(ModelError.ErrorSeverity.Warning, error.Severity);
        }

        [TestMethod]
        public void LinkToAnotherContainer_GetsNoWarning()
        {
            IProject project = DataModule.ProjectManager.CreateProject("Test");
            ISequentialContainer a = DataModule.ElementFactory.CreateSequentialContainer("A");
            ISequentialContainer b = DataModule.ElementFactory.CreateSequentialContainer("B");
            IReferenceElement link = DataModule.ElementFactory.CreateReferenceElement(b.Id);
            a.AddElement(link);
            IMode mode = project.AddMode("Mode");
            mode.AddElement(DataModule.ElementFactory.CreateModeElement("A", a));
            mode.AddElement(DataModule.ElementFactory.CreateModeElement("B", b));

            Ares.ModelInfo.ModelChecks.Instance.CheckSynchronously(project);

            Assert.AreEqual(0, Ares.ModelInfo.ModelChecks.Instance.GetErrorsForElement(link).Count);
        }
    }
}
