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
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Ares.Tests.Settings
{
    /// <summary>
    /// Settings that Editor and Player send each other: only a real change of the music or
    /// sounds folder (and the network or output device) counts as fundamental (the Player
    /// then stops everything, reloads the tags database and restarts the network).
    /// </summary>
    [TestClass]
    public class SettingsSyncTests
    {
        private String m_Root;
        private String m_SettingsDir;

        [TestInitialize]
        public void SetUp()
        {
            m_Root = Path.Combine(Path.GetTempPath(), "AresTests_" + Guid.NewGuid().ToString("N"));
            m_SettingsDir = Path.Combine(m_Root, "Ares");
            Directory.CreateDirectory(m_SettingsDir);
            // a portable installation: folders relative to the settings folder
            File.WriteAllText(Path.Combine(m_SettingsDir, "Ares.Editor.Settings.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<Settings Version=\"1\">\r\n" +
                "  <MusicDirectory>../Music</MusicDirectory>\r\n" +
                "  <SoundsDirectory>../Sounds</SoundsDirectory>\r\n" +
                "</Settings>\r\n");
            Assert.IsTrue(Ares.Settings.Settings.Instance.InitializeWithoutSharedMemory(m_SettingsDir));
        }

        [TestCleanup]
        public void TearDown()
        {
            TestSettings.Load();
            if (Directory.Exists(m_Root))
                Directory.Delete(m_Root, true);
        }

        [TestMethod]
        public void SameRelativeFolders_AreNoFundamentalChange()
        {
            String json = Ares.Settings.Settings.Instance.HandleSettingsRequest(Ares.Settings.Settings.GetCommand, String.Empty);

            Assert.IsFalse(ApplyFromOther(json));
        }

        [TestMethod]
        public void OtherMusicFolder_IsAFundamentalChange()
        {
            JsonNode data = JsonNode.Parse(Ares.Settings.Settings.Instance.HandleSettingsRequest(Ares.Settings.Settings.GetCommand, String.Empty));
            data["MusicDirectory"] = "../OtherMusic";

            Assert.IsTrue(ApplyFromOther(data.ToJsonString()));
        }

        [TestMethod]
        public void OtherSoundsFolder_IsAFundamentalChange()
        {
            JsonNode data = JsonNode.Parse(Ares.Settings.Settings.Instance.HandleSettingsRequest(Ares.Settings.Settings.GetCommand, String.Empty));
            data["SoundDirectory"] = Path.Combine(m_Root, "OtherSounds");

            Assert.IsTrue(ApplyFromOther(data.ToJsonString()));
        }

        private static bool ApplyFromOther(String json)
        {
            bool? fundamental = null;
            EventHandler<Ares.Settings.Settings.SettingsEventArgs> handler = (sender, e) => fundamental = e.FundamentalChange;
            Ares.Settings.Settings.Instance.SettingsChanged += handler;
            try
            {
                Ares.Settings.Settings.Instance.HandleSettingsRequest(Ares.Settings.Settings.SetCommand, json);
            }
            finally
            {
                Ares.Settings.Settings.Instance.SettingsChanged -= handler;
            }
            Assert.IsTrue(fundamental.HasValue, "settings not applied");
            return fundamental.Value;
        }
    }
}
