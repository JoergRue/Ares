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
using System.Collections.Generic;
using Ares.Data;
using Ares.Editor.Actions;
using Ares.Editor.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Controls
{
    /// <summary>
    /// The preview in the effect dialogs (volume, pitch, balance, ...) applies the
    /// dialog's action while playing and reverts it when playback ends or the dialog closes.
    /// </summary>
    [TestClass]
    public class EffectPreviewTests
    {
        private const int PreviewVolume = 40;

        private IProject m_Project;
        private IFileElement m_File;
        private int m_OldVolume;
        private ElementVolumeEffectsChangeAction m_Action;
        private EffectPreview m_Preview;

        [TestInitialize]
        public void CreateVolumeAction()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
            m_Project = DataModule.ProjectManager.CreateProject("Test");
            m_File = DataModule.ElementFactory.CreateFileElement("A.mp3", SoundFileType.Music);
            m_OldVolume = m_File.Effects.Volume;
            m_Action = new ElementVolumeEffectsChangeAction(new List<IEffectsElement> { m_File },
                false, PreviewVolume, 0, 100, 0, 0, false);
            m_Preview = new EffectPreview();
        }

        [TestMethod]
        public void Revert_AfterApply_RestoresTheOldValue()
        {
            m_Preview.Apply(m_Action, m_Project);
            Assert.AreEqual(PreviewVolume, m_File.Effects.Volume, "the preview plays with the dialog's value");

            m_Preview.Revert();

            Assert.AreEqual(m_OldVolume, m_File.Effects.Volume);
        }

        [TestMethod]
        public void LateRevert_AfterTheDialogsChangeWasCommitted_KeepsTheChange()
        {
            m_Preview.Apply(m_Action, m_Project);
            m_Preview.Revert(); // dialog closes with OK during the preview
            Ares.Editor.Actions.Actions.Instance.AddNew(m_Action, m_Project); // caller commits the change

            m_Preview.Revert(); // "playback finished" callback arrives late

            Assert.AreEqual(PreviewVolume, m_File.Effects.Volume, "the committed change must not be reverted");
        }
    }
}
