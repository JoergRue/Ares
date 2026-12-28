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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// "Apply to all" for an integer effect (pitch, tempo, balance, volume dB)
    /// must restore every file's old random range on Undo.
    /// </summary>
    [TestClass]
    public class AllFileElementsIntEffectChangeActionTests
    {
        private const int OldMinRandom = 10;
        private const int OldMaxRandom = 50;
        private const int NewMinRandom = -20;
        private const int NewMaxRandom = 20;

        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void Undo_ApplyPitchToAll_RestoresRandomRange()
        {
            AssertUndoRestoresRandomRange(
                container => new AllFileElementsPitchChangeAction(container, true, true, 0, NewMinRandom, NewMaxRandom),
                file => file.Effects.Pitch);
        }

        [TestMethod]
        public void Undo_ApplyTempoToAll_RestoresRandomRange()
        {
            AssertUndoRestoresRandomRange(
                container => new AllFileElementsTempoChangeAction(container, true, true, 0, NewMinRandom, NewMaxRandom),
                file => file.Effects.Tempo);
        }

        [TestMethod]
        public void Undo_ApplyVolumeDBToAll_RestoresRandomRange()
        {
            AssertUndoRestoresRandomRange(
                container => new AllFileElementsVolumeDBChangeAction(container, true, true, 0, NewMinRandom, NewMaxRandom),
                file => file.Effects.VolumeDB);
        }

        [TestMethod]
        public void Undo_ApplyBalanceToAll_RestoresRandomRange()
        {
            IBalanceEffect newValues = DataModule.ElementFactory.CreateFileElement("Values.mp3", SoundFileType.Music).Effects.Balance;
            newValues.Active = true;
            newValues.Random = true;
            newValues.MinRandomValue = NewMinRandom;
            newValues.MaxRandomValue = NewMaxRandom;

            AssertUndoRestoresRandomRange(
                container => new AllFileElementsBalanceChangeAction(container, newValues),
                file => file.Effects.Balance);
        }

        private static void AssertUndoRestoresRandomRange(
            Func<IGeneralElementContainer, Ares.Editor.Actions.Action> createAction,
            Func<IFileElement, IIntEffect> getEffect)
        {
            ISequentialContainer list = DataModule.ElementFactory.CreateSequentialContainer("L");
            IFileElement file = DataModule.ElementFactory.CreateFileElement("F.mp3", SoundFileType.Music);
            list.AddElement(file);
            IIntEffect effect = getEffect(file);
            effect.MinRandomValue = OldMinRandom;
            effect.MaxRandomValue = OldMaxRandom;

            Ares.Editor.Actions.Actions.Instance.AddNew(createAction(list), null);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreEqual(OldMinRandom, effect.MinRandomValue, "min random value after Undo");
            Assert.AreEqual(OldMaxRandom, effect.MaxRandomValue, "max random value after Undo");
        }
    }
}
