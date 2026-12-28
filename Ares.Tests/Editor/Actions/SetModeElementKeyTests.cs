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
using Ares.Data;
using Ares.Editor.Actions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Editor.Actions
{
    /// <summary>
    /// Setting or removing a mode element's key (F3 / "Set key" in the project explorer).
    /// </summary>
    [TestClass]
    public class SetModeElementKeyTests
    {
        private const int OldKey = (int)Keys.F5;
        private const int NewKey = (int)Keys.F6;

        [TestInitialize]
        public void ResetActions()
        {
            Ares.Editor.Actions.Actions.Instance.Clear();
        }

        [TestMethod]
        public void SetKey_ElementWithKeyTrigger_KeepsStopAndFadeSettings()
        {
            IModeElement modeElement = CreateModeElement(WithNonDefaultSettings(CreateKeyTrigger(OldKey)));

            SetKey(modeElement, NewKey);

            Assert.AreEqual(TriggerType.Key, modeElement.Trigger.TriggerType);
            Assert.AreEqual(NewKey, ((IKeyTrigger)modeElement.Trigger).KeyCode);
            AssertHasNonDefaultSettings(modeElement.Trigger);
        }

        [TestMethod]
        public void SetKey_ElementWithoutKey_KeepsStopAndFadeSettings()
        {
            IModeElement modeElement = CreateModeElement(WithNonDefaultSettings(DataModule.ElementFactory.CreateNoTrigger()));

            SetKey(modeElement, NewKey);

            Assert.AreEqual(NewKey, ((IKeyTrigger)modeElement.Trigger).KeyCode);
            AssertHasNonDefaultSettings(modeElement.Trigger);
        }

        [TestMethod]
        public void RemoveKey_ElementWithKeyTrigger_KeepsStopAndFadeSettings()
        {
            IModeElement modeElement = CreateModeElement(WithNonDefaultSettings(CreateKeyTrigger(OldKey)));

            RemoveKey(modeElement);

            Assert.AreEqual(TriggerType.None, modeElement.Trigger.TriggerType);
            AssertHasNonDefaultSettings(modeElement.Trigger);
        }

        [TestMethod]
        public void Undo_SetKey_RestoresTheOldTriggerCompletely()
        {
            IKeyTrigger oldTrigger = CreateKeyTrigger(OldKey);
            IModeElement modeElement = CreateModeElement(WithNonDefaultSettings(oldTrigger));
            SetKey(modeElement, NewKey);

            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Assert.AreSame(oldTrigger, modeElement.Trigger);
            Assert.AreEqual(OldKey, oldTrigger.KeyCode);
            AssertHasNonDefaultSettings(oldTrigger);
        }

        [TestMethod]
        public void SetKey_ElementWithoutTrigger_CreatesKeyTriggerWithDefaultSettings()
        {
            IModeElement modeElement = CreateModeElement(null);

            SetKey(modeElement, NewKey);

            Assert.AreEqual(NewKey, ((IKeyTrigger)modeElement.Trigger).KeyCode);
            Assert.AreEqual(modeElement.StartElement.Id, modeElement.Trigger.TargetElementId);
            Assert.IsFalse(modeElement.Trigger.StopMusic, "StopMusic");
            Assert.IsFalse(modeElement.Trigger.StopSounds, "StopSounds");
            Assert.IsFalse(modeElement.Trigger.CrossFadeMusic, "CrossFadeMusic");
            Assert.IsFalse(modeElement.Trigger.FadeMusic, "FadeMusic");
            Assert.AreEqual(0, modeElement.Trigger.FadeMusicTime, "FadeMusicTime");
            Assert.IsFalse(modeElement.Trigger.FadeSounds, "FadeSounds");
            Assert.AreEqual(0, modeElement.Trigger.FadeSoundTime, "FadeSoundTime");
        }

        [TestMethod]
        public void Redo_SetKey_SetsTheNewKeyWithTheOldSettingsAgain()
        {
            IModeElement modeElement = CreateModeElement(WithNonDefaultSettings(CreateKeyTrigger(OldKey)));
            SetKey(modeElement, NewKey);
            Ares.Editor.Actions.Actions.Instance.Undo(null);

            Ares.Editor.Actions.Actions.Instance.Redo(null);

            Assert.AreEqual(NewKey, ((IKeyTrigger)modeElement.Trigger).KeyCode);
            AssertHasNonDefaultSettings(modeElement.Trigger);
        }

        /// <summary>
        /// What ProjectExplorer.SelectModeElementKey does after the key dialog.
        /// </summary>
        private static void SetKey(IModeElement modeElement, int keyCode)
        {
            ITrigger newTrigger = ModeElementTriggers.CreateForKey(modeElement, keyCode);
            Ares.Editor.Actions.Actions.Instance.AddNew(new SetModeElementTriggerAction(modeElement, newTrigger), null);
        }

        /// <summary>
        /// The key dialog returns Delete when the user removes the key.
        /// </summary>
        private static void RemoveKey(IModeElement modeElement)
        {
            SetKey(modeElement, (int)Keys.Delete);
        }

        private static IModeElement CreateModeElement(ITrigger trigger)
        {
            IElement file = DataModule.ElementFactory.CreateFileElement("A.mp3", SoundFileType.Music);
            IModeElement modeElement = DataModule.ElementFactory.CreateModeElement("E", file);
            modeElement.Trigger = trigger;
            return modeElement;
        }

        private static IKeyTrigger CreateKeyTrigger(int keyCode)
        {
            IKeyTrigger trigger = DataModule.ElementFactory.CreateKeyTrigger();
            trigger.KeyCode = keyCode;
            return trigger;
        }

        private static T WithNonDefaultSettings<T>(T trigger) where T : ITrigger
        {
            trigger.StopMusic = true;
            trigger.StopSounds = true;
            trigger.CrossFadeMusic = true;
            trigger.FadeMusic = true;
            trigger.FadeMusicTime = 2000;
            trigger.FadeSounds = true;
            trigger.FadeSoundTime = 1500;
            return trigger;
        }

        private static void AssertHasNonDefaultSettings(ITrigger trigger)
        {
            Assert.IsTrue(trigger.StopMusic, "StopMusic");
            Assert.IsTrue(trigger.StopSounds, "StopSounds");
            Assert.IsTrue(trigger.CrossFadeMusic, "CrossFadeMusic");
            Assert.IsTrue(trigger.FadeMusic, "FadeMusic");
            Assert.AreEqual(2000, trigger.FadeMusicTime, "FadeMusicTime");
            Assert.IsTrue(trigger.FadeSounds, "FadeSounds");
            Assert.AreEqual(1500, trigger.FadeSoundTime, "FadeSoundTime");
        }
    }
}
