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
using System.Net.Sockets;
using System.Net;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ares.Data;
using Ares.Playing;
using Ares.Settings;

namespace Ares.Players
{
    public interface INetworkClient
    {
        void KeyReceived(int key);
        void VolumeReceived(Ares.Playing.VolumeTarget target, int value);
        void ClientDataChanged(bool listenAgainAfterDisconnect);
        String GetProjectsDirectory();
        void ProjectShallChange(String newProjectFile);
        void PlayOtherMusic(Int32 elementId);
        void SwitchElement(Int32 elementId);
        void SetMusicRepeat(bool repeat);
        void SwitchTag(Int32 categoryId, Int32 tagId, bool tagIsActive);
        void DeactivateAllTags();
        void SetTagCategoryCombination(Data.TagCategoryCombination categoryCombination);
        void SetMusicTagsFading(Int32 fadeTime, bool onlyOnChange);
        void SetPlayMusicOnAllSpeakers(bool onAllSpeakers);
        void SetFadingOnPreviousNext(int option, int fadeTime);
        void ChangeMode(String title);
        /// <summary>
        /// A network wants the complete state (InformClientOfEverything), e.g. when it starts.
        /// Unlike ClientDataChanged, it says nothing about connected clients.
        /// </summary>
        void StateRequested();
    }

    public interface IUDPBroadcast
    {
        void InitConnectionData();
        void StartUdpBroadcast();
        bool SendUdpPacket();
        void StopUdpBroadcast();
    }

    public interface INetwork
    {
        void ListenForClient();
        void StopListenForClient();

        bool ClientConnected { get; }
        String ClientName { get; }
        void DisconnectClient(bool listenAgain);
        void Shutdown();
        
        void ErrorOccurred(int elementId, string errorMessage);
        void InformClientOfPossibleTags(int languageId, Ares.Data.IProject project);
        void InformClientOfProject(Ares.Data.IProject newProject);
        void InformClientOfEverything(int overallVolume, int musicVolume, int soundVolume, Ares.Data.IMode mode, MusicInfo music,
            System.Collections.Generic.IList<Ares.Data.IModeElement> elements, Ares.Data.IProject project, Int32 musicListId, bool musicRepeat,
            int tagLanguageId, System.Collections.Generic.IList<int> activeTags, Data.TagCategoryCombination categoryCombination, int fadeTime, bool fadeOnlyOnChange,
            bool musicOnAllChannels, int fadeOnPreviousNextOption, int fadeOnPreviousNextTime);
        void InformClientOfVolume(Ares.Playing.VolumeTarget target, int value);
        void InformClientOfFading(int fadeTime, bool fadeOnlyOnChange);
        void InformClientOfImportProgress(int percent, String additionalInfo);
    }

    public interface INetworks : INetwork, IUDPBroadcast
    { }

    /// <summary>
    /// The player's network side: the web server (REST + Server-Sent Events, see Web/WebNetwork.cs)
    /// and the UDP broadcast that lets controllers find the player.
    /// </summary>
    public class Networks : INetworks
    {
        private INetwork mWeb;

        /// <summary>
        /// Version in the UDP broadcast. 5: no legacy TCP protocol any more (the field stays 0).
        /// </summary>
        public static readonly int PLAYER_VERSION = 5;

        public bool ClientConnected { get { return mWeb != null && mWeb.ClientConnected; } }

        public string ClientName { get { return mWeb != null && mWeb.ClientConnected ? mWeb.ClientName : String.Empty; } }

        public void ListenForClient() { mWeb?.ListenForClient(); }

        public void StopListenForClient() { mWeb?.StopListenForClient(); }

        public void DisconnectClient(bool listenAgain)
        {
            mWeb?.DisconnectClient(listenAgain);
            if (listenAgain)
                StartUdpBroadcast();
        }

        public void Shutdown() { mWeb?.Shutdown(); }

        public void ErrorOccurred(int elementId, string errorMessage) { mWeb?.ErrorOccurred(elementId, errorMessage); }

        public void InformClientOfPossibleTags(int languageId, IProject project) { mWeb?.InformClientOfPossibleTags(languageId, project); }

        public void InformClientOfProject(IProject newProject) { mWeb?.InformClientOfProject(newProject); }

        public void InformClientOfEverything(int overallVolume, int musicVolume, int soundVolume, IMode mode, MusicInfo music, IList<IModeElement> elements, IProject project, int musicListId, bool musicRepeat, int tagLanguageId, IList<int> activeTags, TagCategoryCombination categoryCombination, int fadeTime, bool fadeOnlyOnChange, bool musicOnAllChannels, int fadeOnPreviousNextOption, int fadeOnPreviousNextTime)
        {
            mWeb?.InformClientOfEverything(overallVolume, musicVolume, soundVolume, mode, music, elements, project, musicListId, musicRepeat, tagLanguageId, activeTags, categoryCombination, fadeTime, fadeOnlyOnChange, musicOnAllChannels, fadeOnPreviousNextOption, fadeOnPreviousNextTime);
        }

        public void InformClientOfVolume(VolumeTarget target, int value) { mWeb?.InformClientOfVolume(target, value); }

        public void InformClientOfFading(int fadeTime, bool fadeOnlyOnChange) { mWeb?.InformClientOfFading(fadeTime, fadeOnlyOnChange); }

        public void InformClientOfImportProgress(int percent, String additionalInfo) { mWeb?.InformClientOfImportProgress(percent, additionalInfo); }

        public Networks(INetworkClient client, bool useWeb)
        {
            if (useWeb)
                mWeb = new Web.WebNetwork(client);
        }

        private Byte[] udpPacket;

        private String udpString;

        /// <summary>
        /// Builds the broadcast: machineName|0|ipAddress|PLAYER_VERSION|false|useWeb|webPort.
        /// The 0 and false were the legacy protocol's port and switch; they keep the field positions.
        /// </summary>
        public void InitConnectionData()
        {
            String ipAddress = Settings.Settings.Instance.IPAddress ?? String.Empty;
            int index = ipAddress.IndexOf('%');
            if (index != -1)
                ipAddress = ipAddress.Substring(0, index); // IPv6 scope id
            StringBuilder str = new StringBuilder();
            str.Append(Dns.GetHostName());
            str.Append("|0|");
            str.Append(ipAddress);
            str.Append("|");
            str.Append(PLAYER_VERSION);
            str.Append("|false|");
            str.Append(mWeb != null ? "true" : "false");
            str.Append("|");
            str.Append(Settings.Settings.Instance.WebTcpPort);
            udpString = str.ToString();
            udpPacket = System.Text.Encoding.UTF8.GetBytes(udpString);
        }

        private static int udpPacketCount = 0;

        public bool SendUdpPacket()
        {
            int port = Settings.Settings.Instance.UdpPort;
            if (udpClient == null)
            {
                return true;
            }
            try
            {
                ++udpPacketCount;
                if (udpPacketCount == 1)
                {
                    Messages.AddMessage(MessageType.Debug, String.Format(StringResources.UDPSending, udpString));
                }
                lock (syncObject)
                {
                    if (udpClient == null)
                        return true;
                    udpClient.Send(udpPacket, udpPacket.Length, new IPEndPoint(IPAddress.Parse("255.255.255.255"), port));
                }
                return true;
            }
            catch (SocketException e)
            {
                Messages.AddMessage(MessageType.Warning, StringResources.UDPError + e.Message);
                return false;
            }
        }

        public void StartUdpBroadcast()
        {
            Messages.AddMessage(MessageType.Info, StringResources.StartBroadcast);
            if (udpClient != null)
                StopUdpBroadcast();
            lock (syncObject)
            {
                udpClient = new UdpClient();
                udpClient.EnableBroadcast = true;
                udpPacketCount = 0;
            }
        }

        public void StopUdpBroadcast()
        {
            Messages.AddMessage(MessageType.Info, StringResources.StopBroadcast);
            lock (syncObject)
            {
                if (udpClient == null)
                    return;
                udpClient.Close();
                udpClient = null;
            }
        }

        private UdpClient udpClient = null;

        private Object syncObject = new Int32();
    }
}
