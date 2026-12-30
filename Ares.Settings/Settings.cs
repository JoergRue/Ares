/*
 Copyright (c) 2015 [Joerg Ruedenauer]
 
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
using System.Text;

using System.Xml;

namespace Ares.Settings
{
    [Serializable]
    class SettingsData
    {
        public String MusicDirectory { get; set; }
        public String SoundDirectory { get; set; }

        public String LastDownloadLocation { get; set; }

        public String WindowLayout { get; set; }

        public RecentFiles RecentFiles { get; set; }

        public int GlobalVolume { get; set; }
        public int MusicVolume { get; set; }
        public int SoundVolume { get; set; }

        public int UdpPort { get; set; }
        public int WebTcpPort { get; set; }
        public bool UseWebNetwork { get; set; }
        /// <summary>Web pages of other origins that may use the web API, separated by spaces or commas ("*" = any)</summary>
        public String WebAllowedOrigins { get; set; }
        /// <summary>Whether the player sends its output as an audio stream through the web API (/api/audio)</summary>
        public bool WebAudioStream { get; set; }

        public String IPAddress { get; set; }

        public int Version { get; set; }

        public bool CheckForUpdate { get; set; }

        public String SoundFileEditor { get; set; }

        public String ExternalMusicPlayer { get; set; }

        public int MessageFilterLevel { get; set; }

        public bool UseStreaming { get; set; }

        public String StreamingServerAddress { get; set; }

        public int StreamingServerPort { get; set; }

        public String StreamingPassword { get; set; }

        public int StreamingEncoder { get; set; }

        public String StreamingStreamName { get; set; }

        public int StreamingBitrate { get; set; }

        public String StreamingUserName { get; set; }

        public bool ShowKeysInButtons { get; set; }

        /// <summary>Colours of Editor and Player: 0 light, 1 dark, 2 as the system</summary>
        public int Appearance { get; set; }
        public bool GlobalKeyHook { get; set; }

        public String OnlineDBUserId { get; set; }
        public bool ShowDialogAfterUpload { get; set; }
        public bool ShowDialogAfterDownload { get; set; }
        /// <summary>Server of the online tags database: 0 production, 1 test, 2 OnlineDBCustomUrl</summary>
        public int OnlineDBTarget { get; set; }
        public String OnlineDBCustomUrl { get; set; }

        public int TagMusicFadeTime { get; set; }
        public bool TagMusicFadeOnlyOnChange { get; set; }
        public bool PlayMusicOnAllSpeakers { get; set; }

        public int ButtonMusicFadeMode { get; set; }
        public int ButtonMusicFadeTime { get; set; }

        public String LocalPlayerPath { get; set; } // for controllers

        public bool ShowTipOfTheDay { get; set; }
        public int LastTipOfTheDay { get; set; }

        public int OutputDeviceIndex { get; set; }

        public bool AllowFileMove { get; set; }

    }

    public class Settings
    {
        private SettingsData Data { get; set; }

        // folder of the settings file that was read
        private String m_SettingsDirectory;

        /// <summary>
        /// Relative folders (portable settings: ../Music) are relative to the settings file,
        /// not to the current directory. They stay relative in the file, so a portable
        /// installation can move.
        /// </summary>
        private String ResolveDirectory(String path)
        {
            if (String.IsNullOrEmpty(path) || String.IsNullOrEmpty(m_SettingsDirectory) || System.IO.Path.IsPathRooted(path))
                return path;
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(m_SettingsDirectory, path));
        }

        public String MusicDirectory { get { return ResolveDirectory(Data.MusicDirectory); } set { if (value != MusicDirectory) Data.MusicDirectory = value; } }
        public String SoundDirectory { get { return ResolveDirectory(Data.SoundDirectory); } set { if (value != SoundDirectory) Data.SoundDirectory = value; } }

        public String LastDownloadLocation { get { return Data.LastDownloadLocation; } set { Data.LastDownloadLocation = value; } }

        public String WindowLayout { get { return Data.WindowLayout; } set { Data.WindowLayout = value; } }

        public RecentFiles RecentFiles { get { return Data.RecentFiles; } set { Data.RecentFiles = value; } }

        public int GlobalVolume { get { return Data.GlobalVolume; } set { Data.GlobalVolume = value; } }
        public int MusicVolume { get { return Data.MusicVolume; } set { Data.MusicVolume = value; } }
        public int SoundVolume { get { return Data.SoundVolume; } set { Data.SoundVolume = value; } }

        public int UdpPort { get { return Data.UdpPort; } set { Data.UdpPort = value; } }
        public int WebTcpPort { get { return Data.WebTcpPort; } set { Data.WebTcpPort = value; } }
        public bool UseWebNetwork { get { return Data.UseWebNetwork; } set { Data.UseWebNetwork = value; } }
        public String WebAllowedOrigins { get { return Data.WebAllowedOrigins; } set { Data.WebAllowedOrigins = value; } }
        public bool WebAudioStream { get { return Data.WebAudioStream; } set { Data.WebAudioStream = value; } }

        public String IPAddress { get { return Data.IPAddress; } set { Data.IPAddress = value; } }

        public bool CheckForUpdate { get { return Data.CheckForUpdate; } set { Data.CheckForUpdate = value; } }

        public int Version { get { return Data.Version; } set { Data.Version = value; } }

        public String SoundFileEditor { get { return Data.SoundFileEditor; } set { Data.SoundFileEditor = value; } }

        public String ExternalMusicPlayer { get { return Data.ExternalMusicPlayer; } set { Data.ExternalMusicPlayer = value; } }

        public int MessageFilterLevel { get { return Data.MessageFilterLevel; } set { Data.MessageFilterLevel = value; } }

        public bool UseStreaming { get { return Data.UseStreaming; } set { Data.UseStreaming = value; } }

        public String StreamingServerAddress { get { return Data.StreamingServerAddress; } set { Data.StreamingServerAddress = value; } }

        public int StreamingServerPort { get { return Data.StreamingServerPort; } set { Data.StreamingServerPort = value; } }

        public String StreamingPassword { get { return Data.StreamingPassword; } set { Data.StreamingPassword = value; } }

        public int StreamingEncoder { get { return Data.StreamingEncoder; } set { Data.StreamingEncoder = value; } }

        public String StreamingStreamName { get { return Data.StreamingStreamName; } set { Data.StreamingStreamName = value; } }

        public int StreamingBitrate { get { return Data.StreamingBitrate; } set { Data.StreamingBitrate = value; } }

        public String StreamingUserName { get { return Data.StreamingUserName; } set { Data.StreamingUserName = value; } }

        public bool ShowKeysInButtons { get { return Data.ShowKeysInButtons; } set { Data.ShowKeysInButtons = value; } }

        /// <summary>Colours of Editor and Player: 0 light, 1 dark, 2 as the system</summary>
        public int Appearance { get { return Data.Appearance; } set { Data.Appearance = value; } }

        public bool GlobalKeyHook { get { return Data.GlobalKeyHook; } set { Data.GlobalKeyHook = value; } }

        public String OnlineDBUserId { get { return Data.OnlineDBUserId; } set { Data.OnlineDBUserId = value; } }
        public bool ShowDialogAfterUpload { get { return Data.ShowDialogAfterUpload; }  set { Data.ShowDialogAfterUpload = value; } }
        public bool ShowDialogAfterDownload { get { return Data.ShowDialogAfterDownload; } set { Data.ShowDialogAfterDownload = value; } }
        public int OnlineDBTarget { get { return Data.OnlineDBTarget; } set { Data.OnlineDBTarget = value; } }
        public String OnlineDBCustomUrl { get { return Data.OnlineDBCustomUrl; } set { Data.OnlineDBCustomUrl = value; } }

        public int TagMusicFadeTime { get { return Data.TagMusicFadeTime; } set { Data.TagMusicFadeTime = value; } }
        public bool TagMusicFadeOnlyOnChange { get { return Data.TagMusicFadeOnlyOnChange; } set { Data.TagMusicFadeOnlyOnChange = value; } }
        public bool PlayMusicOnAllSpeakers { get { return Data.PlayMusicOnAllSpeakers; } set { Data.PlayMusicOnAllSpeakers = value; } }

        public int ButtonMusicFadeMode { get { return Data.ButtonMusicFadeMode; } set { Data.ButtonMusicFadeMode = value; } }
        public int ButtonMusicFadeTime { get { return Data.ButtonMusicFadeTime; } set { Data.ButtonMusicFadeTime = value; } }

        public String LocalPlayerPath { get { return Data.LocalPlayerPath; } set { Data.LocalPlayerPath = value; } }

        public bool ShowTipOfTheDay { get { return Data.ShowTipOfTheDay; } set { Data.ShowTipOfTheDay = value; } }
        public int LastTipOfTheDay { get { return Data.LastTipOfTheDay; } set { Data.LastTipOfTheDay = value; } }

        public int OutputDeviceIndex { get { return Data.OutputDeviceIndex; } set { Data.OutputDeviceIndex = value; } }

        /// <summary>Whether dragging inside the music and sound file explorers moves files (else only Ctrl+drag copies them).</summary>
        public bool AllowFileMove { get { return Data.AllowFileMove; } set { Data.AllowFileMove = value; } }


        public static Settings Instance
        {
            get
            {
                lock (syncObject)
                {
                    if (s_Instance == null)
                        s_Instance = new Settings();
                    return s_Instance;
                }
            }
        }

        private static Settings s_Instance;

        public class SettingsEventArgs : EventArgs
        {
            public SettingsEventArgs(bool fundamentalChange)
            {
                FundamentalChange = fundamentalChange;
            }

            public bool FundamentalChange { get; set; }
        }
		
        public event EventHandler<SettingsEventArgs> SettingsChanged;

        private const String SettingsChannelPrefix = "Settings.";
        internal const String GetCommand = "GET";
        internal const String SetCommand = "SET";

        public static readonly string PlayerID = "Player";
        public static readonly string EditorID = "Editor";

        public bool InitializeWithoutSharedMemory(String directory)
        {
            if (!String.IsNullOrEmpty(directory))
                m_SettingsDirectory = System.IO.Path.GetFullPath(directory);
            bool success = String.IsNullOrEmpty(directory) ? false : ReadFromFile(directory);
            if (!success)
            {
                InitDefaults();
            }
            return success;
        }

        public bool Initialize(String id, String directory)
        {
            m_ID = id;
            if (!String.IsNullOrEmpty(directory))
                m_SettingsDirectory = System.IO.Path.GetFullPath(directory);
            bool success = ReadFromOtherApplication();
            if (!success && !String.IsNullOrEmpty(directory))
            {
                success = ReadFromFile(directory);
            }
			if (!success)
			{
			InitDefaults();
			}
            // The stored address must still belong to this computer (it may have changed,
            // or be the loopback address that resolving the host name yields on Linux).
            var addresses = LocalAddresses.Get();
            bool hasIP = !String.IsNullOrEmpty(IPAddress);
            if (hasIP)
            {
                System.Net.IPAddress addr;
                if (!System.Net.IPAddress.TryParse(IPAddress, out addr))
                    hasIP = false;
                else if (addresses.Count > 0 && !addresses.Contains(addr))
                    hasIP = false;
            }
            if (!hasIP)
            {
                if (addresses.Count > 0)
                {
                    IPAddress = addresses[0].ToString();
                    hasIP = true;
                }
            }
            if (!hasIP)
            {
                UseWebNetwork = false;
            }
            // Editor and Player exchange their settings through a channel (see Ares.Ipc).
            // If another process already owns it (e.g. a second player), there is no sync.
            m_Channel = Ares.Ipc.IpcChannel.TryCreate(SettingsChannelPrefix + m_ID, HandleSettingsRequest);
            return success;
        }

        public void Shutdown()
        {
            if (m_Channel != null)
            {
                m_Channel.Dispose();
                m_Channel = null;
            }
        }

        public void Commit()
        {
            if (m_Channel != null)
                SendToOtherApplication();
        }

        private Settings()
        {
            Data = new SettingsData();
            InitDefaults();
        }
		
		public readonly String settingsFileName = "Ares.Editor.Settings.xml";

        public void WriteToFile(String directory)
        {
            String tempFileName = System.IO.Path.GetTempFileName();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.CloseOutput = true;
            settings.ConformanceLevel = ConformanceLevel.Document;
            settings.Indent = true;
            using (XmlWriter writer = XmlWriter.Create(tempFileName, settings))
            {
                writer.WriteStartDocument();
                WriteSettings(writer);
                writer.WriteEndDocument();
                writer.Flush();
            }
            String fileName = System.IO.Path.Combine(directory, settingsFileName);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
            System.IO.File.Copy(tempFileName, fileName, true);
            System.IO.File.Delete(tempFileName);            
        }

        public bool ReadFromFile(String directory)
        {
            m_SettingsDirectory = System.IO.Path.GetFullPath(directory);
            String fileName = System.IO.Path.Combine(directory, settingsFileName);
            try
            {
                XmlReaderSettings settings = new XmlReaderSettings();
                settings.IgnoreComments = true;
                settings.DtdProcessing = DtdProcessing.Ignore;
                using (System.IO.FileStream stream = new System.IO.FileStream(fileName, System.IO.FileMode.Open))
                {
                    using (XmlReader reader = XmlReader.Create(stream, settings))
                    {
                        reader.Read();
                        reader.MoveToElement();
                        ReadSettings(reader);                       
                    }
                }
                return true;
            }
            catch (System.Xml.XmlException)
            {
                InitDefaults();
                return false;
            }
            catch (System.IO.IOException)
            {
                InitDefaults();
                return false;
            }
        }

        // The system's music folder. Without a desktop (no XDG user folders, e.g. a Raspberry Pi
        // without one) .NET knows none: then ~/Music.
        private static String DefaultMusicDirectory()
        {
            String music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (String.IsNullOrEmpty(music))
                music = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Music");
            return music;
        }

        private static String DefaultSoundDirectory()
        {
            return System.IO.Path.Combine(DefaultMusicDirectory(), "Sounds");
        }

        /// <summary>
        /// Creates the music folder if it is the default one and doesn't exist yet (e.g. ~/Music on a
        /// system without a desktop), so the tags database can be created in it. A folder the user
        /// chose is left alone: it may be on a drive that isn't mounted.
        /// </summary>
        public void CreateDefaultMusicDirectory()
        {
            String music = MusicDirectory;
            if (String.IsNullOrEmpty(music) || System.IO.Directory.Exists(music) || music != DefaultMusicDirectory())
                return;
            try
            {
                System.IO.Directory.CreateDirectory(music);
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
            }
        }

        private void InitDefaults()
        {
            Version = 1;
            WindowLayout = null;
            RecentFiles = new RecentFiles();
            MusicDirectory = DefaultMusicDirectory();
            SoundDirectory = DefaultSoundDirectory();
            LastDownloadLocation = SoundDirectory;
            GlobalVolume = MusicVolume = SoundVolume = 100;
            WebTcpPort = 11113;
            UseWebNetwork = true;
            WebAllowedOrigins = String.Empty;
            WebAudioStream = false;
            UdpPort = 8009;
            IPAddress = String.Empty;
            CheckForUpdate = true;
            SoundFileEditor = String.Empty;
            ExternalMusicPlayer = String.Empty;
            MessageFilterLevel = 2; // warning
            UseStreaming = false;
            StreamingServerAddress = "localhost";
            StreamingServerPort = 8000;
            StreamingPassword = "hackme";
            StreamingEncoder = 1;
            StreamingStreamName = "Ares";
            StreamingBitrate = 128;
            StreamingUserName = String.Empty;
            ShowKeysInButtons = false;
            Appearance = 0;
            GlobalKeyHook = false;
            OnlineDBUserId = String.Empty;
            ShowDialogAfterDownload = true;
            ShowDialogAfterUpload = true;
            OnlineDBTarget = 0;
            OnlineDBCustomUrl = String.Empty;
            TagMusicFadeTime = 0;
            TagMusicFadeOnlyOnChange = false;
            PlayMusicOnAllSpeakers = false;
            ButtonMusicFadeMode = 0;
            ButtonMusicFadeTime = 0;
            LocalPlayerPath = String.Empty;
            ShowTipOfTheDay = true;
            LastTipOfTheDay = -1;
            OutputDeviceIndex = -1;
            AllowFileMove = true;
        }

        private void WriteSettings(XmlWriter writer)
        {
            writer.WriteStartElement("Settings");
            writer.WriteAttributeString("Version", 1.ToString(System.Globalization.CultureInfo.InvariantCulture));
            // as read: relative folders stay relative (see ResolveDirectory)
            writer.WriteElementString("MusicDirectory", Data.MusicDirectory);
            writer.WriteElementString("SoundsDirectory", Data.SoundDirectory);
            writer.WriteElementString("LastDownloadLocation", LastDownloadLocation);
            writer.WriteStartElement("WindowLayout");
            writer.WriteRaw(WindowLayout);
            writer.WriteEndElement();
            writer.WriteStartElement("Volumes");
            writer.WriteAttributeString("Overall", GlobalVolume.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("Music", MusicVolume.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("Sound", SoundVolume.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteEndElement();
            writer.WriteStartElement("Network");
            writer.WriteAttributeString("UdpPort", UdpPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("IPAddress", IPAddress);
            writer.WriteAttributeString("CheckForUpdate", CheckForUpdate ? "true" : "false");
            writer.WriteAttributeString("WebTcpPort", WebTcpPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("UseWebNetwork", UseWebNetwork ? "true" : "false");
            writer.WriteAttributeString("WebOrigins", WebAllowedOrigins ?? String.Empty);
            writer.WriteAttributeString("WebAudio", WebAudioStream ? "true" : "false");
            writer.WriteEndElement();
            RecentFiles.WriteFiles(writer);
            writer.WriteStartElement("Tools");
            writer.WriteElementString("SoundFileEditor", SoundFileEditor);
            writer.WriteElementString("ExternalMusicPlayer", ExternalMusicPlayer);
            writer.WriteElementString("AllowFileMove", AllowFileMove ? "true" : "false");
            writer.WriteEndElement();
            writer.WriteStartElement("Options");
            writer.WriteAttributeString("MessageFilterLevel", MessageFilterLevel.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("ShowKeys", ShowKeysInButtons ? "true" : "false");
            writer.WriteAttributeString("GlobalKeyHook", GlobalKeyHook ? "true" : "false");
            writer.WriteAttributeString("OutputDevice", OutputDeviceIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("Appearance", Appearance.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteEndElement();
            writer.WriteStartElement("Streaming");
            writer.WriteAttributeString("Active", UseStreaming ? "true" : "false");
            writer.WriteAttributeString("Address", StreamingServerAddress);
            writer.WriteAttributeString("Port", StreamingServerPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("Password", StreamingPassword);
            writer.WriteAttributeString("Encoding", StreamingEncoder.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("StreamName", StreamingStreamName);
            writer.WriteAttributeString("Bitrate", StreamingBitrate.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("UserName", StreamingUserName);
            writer.WriteEndElement();
            writer.WriteStartElement("OnlineDB");
            writer.WriteAttributeString("UserId", OnlineDBUserId);
            writer.WriteAttributeString("DialogAfterDownload", ShowDialogAfterDownload ? "true" : "false");
            writer.WriteAttributeString("DialogAfterUpload", ShowDialogAfterUpload ? "true" : "false");
            writer.WriteAttributeString("Target", OnlineDBTarget.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("CustomUrl", OnlineDBCustomUrl);
            writer.WriteEndElement();
            writer.WriteStartElement("TagMusicFading");
            writer.WriteAttributeString("FadeTime", TagMusicFadeTime.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("FadeOnlyOnChange", TagMusicFadeOnlyOnChange ? "true" : "false");
            writer.WriteEndElement();
            writer.WriteStartElement("Music");
            writer.WriteAttributeString("PlayOnAllSpeakers", PlayMusicOnAllSpeakers ? "true" : "false");
            writer.WriteAttributeString("ButtonFadeMode", ButtonMusicFadeMode.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteAttributeString("ButtonFadeTime", ButtonMusicFadeTime.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteEndElement();
            writer.WriteStartElement("Controllers");
            writer.WriteAttributeString("LocalPlayerPath", LocalPlayerPath);
            writer.WriteEndElement();
            writer.WriteStartElement("TipOfTheDay");
            writer.WriteAttributeString("ShowTip", ShowTipOfTheDay ? "true" : "false");
            writer.WriteAttributeString("LastTip", LastTipOfTheDay.ToString(System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        private void ReadSettings(XmlReader reader)
        {
            RecentFiles = new RecentFiles();
            if (!reader.IsStartElement("Settings"))
            {
                throw new XmlException("Expected Settings element");
            }
            Version = reader.GetIntegerAttributeOrDefault("Version", 0);
            LastDownloadLocation = String.Empty;
            reader.Read();
            while (reader.IsStartElement())
            {
                if (reader.IsStartElement("MusicDirectory"))
                {
                    MusicDirectory = reader.ReadElementString();
                }
                else if (reader.IsStartElement("SoundsDirectory"))
                {
                    SoundDirectory = reader.ReadElementString();
                }
                else if (reader.IsStartElement("LastDownloadLocation"))
                {
                    LastDownloadLocation = reader.ReadElementString();
                }
                else if (reader.IsStartElement("WindowLayout"))
                {
                    if (!reader.IsEmptyElement)
                    {
                        WindowLayout = reader.ReadInnerXml();
                    }
                    else
                    {
                        reader.Read();
                    }
                }
                else if (reader.IsStartElement("RecentFiles"))
                {
                    RecentFiles.ReadFiles(reader);
                }
                else if (reader.IsStartElement("Volumes"))
                {
                    GlobalVolume = reader.GetIntegerAttribute("Overall");
                    MusicVolume = reader.GetIntegerAttribute("Music");
                    SoundVolume = reader.GetIntegerAttribute("Sound");
                    if (GlobalVolume > 100) GlobalVolume = 100;
                    if (GlobalVolume < 0) GlobalVolume = 0;
                    if (MusicVolume > 100) MusicVolume = 100;
                    if (MusicVolume < 0) MusicVolume = 0;
                    if (SoundVolume > 100) SoundVolume = 100;
                    if (SoundVolume < 0) SoundVolume = 0;
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("Network"))
                {
                    UdpPort = reader.GetIntegerAttribute("UdpPort");
                    WebTcpPort = reader.GetIntegerAttributeOrDefault("WebTcpPort", 11113);
                    IPAddress = reader.GetAttribute("IPAddress");
                    CheckForUpdate = reader.GetBooleanAttributeOrDefault("CheckForUpdate", true);
                    UseWebNetwork = reader.GetBooleanAttributeOrDefault("UseWebNetwork", true);
                    WebAllowedOrigins = reader.GetAttribute("WebOrigins") ?? String.Empty;
                    WebAudioStream = reader.GetBooleanAttributeOrDefault("WebAudio", false);

                    if (IPAddress == null) IPAddress = String.Empty;
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("Tools"))
                {
                    reader.Read();
                    while (reader.IsStartElement())
                    {
                        if (reader.IsStartElement("SoundFileEditor"))
                        {
                            SoundFileEditor = reader.ReadElementString();
                        }
                        else if (reader.IsStartElement("ExternalMusicPlayer"))
                        {
                            ExternalMusicPlayer = reader.ReadElementString();
                        }
                        else if (reader.IsStartElement("AllowFileMove"))
                        {
                            AllowFileMove = reader.ReadElementString() != "false";
                        }
                        else
                        {
                            reader.ReadOuterXml();
                        }
                    }
                    reader.ReadEndElement();
                }
                else if (reader.IsStartElement("Options"))
                {
                    MessageFilterLevel = reader.GetIntegerAttribute("MessageFilterLevel");
                    ShowKeysInButtons = reader.GetBooleanAttributeOrDefault("ShowKeys", false);
                    GlobalKeyHook = reader.GetBooleanAttributeOrDefault("GlobalKeyHook", false);
                    OutputDeviceIndex = reader.GetIntegerAttributeOrDefault("OutputDevice", -1);
                    Appearance = reader.GetIntegerAttributeOrDefault("Appearance", 0);
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("Streaming"))
                {
                    UseStreaming = reader.GetBooleanAttribute("Active");
                    StreamingServerAddress = reader.GetAttribute("Address");
                    StreamingServerPort = reader.GetIntegerAttribute("Port");
                    StreamingPassword = reader.GetAttribute("Password");
                    StreamingEncoder = reader.GetIntegerAttribute("Encoding");
                    StreamingStreamName = reader.GetAttribute("StreamName");
                    if (String.IsNullOrEmpty(StreamingStreamName))
                        StreamingStreamName = "Ares";
                    StreamingBitrate = reader.GetIntegerAttributeOrDefault("Bitrate", 128);
                    StreamingUserName = reader.GetAttribute("UserName");
                    if (StreamingUserName == null)
                        StreamingUserName = String.Empty;
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("OnlineDB"))
                {
                    OnlineDBUserId = reader.GetAttribute("UserId");
                    ShowDialogAfterUpload = reader.GetBooleanAttributeOrDefault("DialogAfterUpload", true);
                    ShowDialogAfterDownload = reader.GetBooleanAttributeOrDefault("DialogAfterDownload", true);
                    OnlineDBTarget = reader.GetIntegerAttributeOrDefault("Target", 0);
                    OnlineDBCustomUrl = reader.GetAttribute("CustomUrl") ?? String.Empty;
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("TagMusicFading"))
                {
                    TagMusicFadeTime = reader.GetIntegerAttributeOrDefault("FadeTime", 0);
                    TagMusicFadeOnlyOnChange = reader.GetBooleanAttributeOrDefault("FadeOnlyOnChange", false);
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("Music"))
                {
                    PlayMusicOnAllSpeakers = reader.GetBooleanAttributeOrDefault("PlayOnAllSpeakers", false);
                    ButtonMusicFadeMode = reader.GetIntegerAttributeOrDefault("ButtonFadeMode", 0);
                    ButtonMusicFadeTime = reader.GetIntegerAttributeOrDefault("ButtonFadeTime", 0);
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("Controllers"))
                {
                    LocalPlayerPath = reader.GetAttribute("LocalPlayerPath");
                    if (LocalPlayerPath == null) LocalPlayerPath = String.Empty;
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else if (reader.IsStartElement("TipOfTheDay"))
                {
                    ShowTipOfTheDay = reader.GetBooleanAttributeOrDefault("ShowTip", true);
                    LastTipOfTheDay = reader.GetIntegerAttributeOrDefault("LastTip", 0);
                    if (reader.IsEmptyElement)
                        reader.Read();
                    else
                    {
                        reader.Read();
                        reader.ReadInnerXml();
                        reader.ReadEndElement();
                    }
                }
                else
                {
                    reader.ReadOuterXml();
                }
            }
            reader.ReadEndElement();
            // settings saved without a music folder (by versions which found none, see DefaultMusicDirectory)
            if (String.IsNullOrEmpty(Data.MusicDirectory))
            {
                MusicDirectory = DefaultMusicDirectory();
            }
            if (String.IsNullOrEmpty(Data.SoundDirectory))
            {
                SoundDirectory = DefaultSoundDirectory();
            }
            if (LastDownloadLocation == String.Empty)
            {
                LastDownloadLocation = SoundDirectory;
            }
        }

        private bool CompareForFundamentalChange(SettingsData other)
        {
            // the other application sends its folders as stored (portable: relative to the
            // settings folder); compare the folders this application will use
            if (ResolveDirectory(other.SoundDirectory) != this.SoundDirectory)
                return true;
            if (ResolveDirectory(other.MusicDirectory) != this.MusicDirectory)
                return true;
            if (other.WebTcpPort != this.WebTcpPort)
                return true;
            if (other.UseWebNetwork != this.UseWebNetwork)
                return true;
            if (other.UdpPort != this.UdpPort)
                return true;
            if (other.OutputDeviceIndex != this.OutputDeviceIndex)
                return true;
            return false;
        }
		
        private String OtherChannel
        {
            get { return SettingsChannelPrefix + (m_ID == PlayerID ? EditorID : PlayerID); }
        }

        private bool ReadFromOtherApplication()
        {
            String json = Ares.Ipc.IpcChannel.Send(OtherChannel, GetCommand, String.Empty, 300);
            return !String.IsNullOrEmpty(json) && ApplySettingsFromOther(json);
        }

        private bool ApplySettingsFromOther(String json)
        {
            SettingsData s;
            try
            {
                s = System.Text.Json.JsonSerializer.Deserialize<SettingsData>(json);
            }
            catch (System.Text.Json.JsonException)
            {
                return false;
            }
            if (s == null)
                return false;
            bool fundamentalChange = CompareForFundamentalChange(s);
            lock (syncObject)
            {
                Data = s;
            }
            if (SettingsChanged != null)
            {
                SettingsChanged(this, new SettingsEventArgs(fundamentalChange));
            }
            return true;
        }

        // internal for the tests (the other application's requests through the channel)
        internal String HandleSettingsRequest(String command, String payload)
        {
            if (command == GetCommand)
            {
                lock (syncObject)
                {
                    return System.Text.Json.JsonSerializer.Serialize(Data);
                }
            }
            else if (command == SetCommand)
            {
                ApplySettingsFromOther(payload);
            }
            return String.Empty;
        }

        private void SendToOtherApplication()
        {
            String json;
            lock (syncObject)
            {
                json = System.Text.Json.JsonSerializer.Serialize(Data);
            }
            // don't block the GUI if the other application doesn't run or doesn't answer
            String channel = OtherChannel;
            System.Threading.Tasks.Task.Run(() => Ares.Ipc.IpcChannel.Send(channel, SetCommand, json, 500));
        }

        private Ares.Ipc.IpcChannel m_Channel;

        private String m_ID;


        private static Object syncObject = new Int16();
    }
}
