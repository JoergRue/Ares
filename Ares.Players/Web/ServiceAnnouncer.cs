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
using System;
using Makaretu.Dns;

namespace Ares.Players.Web
{
    /// <summary>
    /// Announces the web controller over mDNS/DNS-SD as service type _ares-web._tcp,
    /// so that apps can find players in the local network.
    /// </summary>
    sealed class ServiceAnnouncer : IDisposable
    {
        public const String ServiceType = "_ares-web._tcp";

        private MulticastService m_Multicast;
        private ServiceDiscovery m_Discovery;
        private ServiceProfile m_Profile;

        public void Start(String instanceName, int port, String version)
        {
            try
            {
                m_Multicast = new MulticastService();
                m_Discovery = new ServiceDiscovery(m_Multicast);
                m_Profile = new ServiceProfile(instanceName, ServiceType, (ushort)port);
                m_Profile.AddProperty("version", version);
                m_Profile.AddProperty("path", "/");
                m_Discovery.Advertise(m_Profile);
                m_Multicast.Start();
                m_Discovery.Announce(m_Profile);
            }
            catch (Exception e)
            {
                Messages.AddMessage(MessageType.Warning, StringResources.MdnsError + e.Message);
                Dispose();
            }
        }

        public void Dispose()
        {
            try
            {
                if (m_Discovery != null && m_Profile != null)
                    m_Discovery.Unadvertise(m_Profile);
                m_Discovery?.Dispose();
                m_Multicast?.Stop();
                m_Multicast?.Dispose();
            }
            catch (Exception)
            {
                // shutting down anyway
            }
            m_Discovery = null;
            m_Multicast = null;
            m_Profile = null;
        }
    }
}
