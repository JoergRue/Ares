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
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Ares.Settings
{
    /// <summary>
    /// The IP addresses of this computer that controllers can reach.
    /// </summary>
    public static class LocalAddresses
    {
        /// <summary>
        /// The unicast addresses of the network interfaces that are up, without loopback
        /// and IPv6 link-local addresses; IPv4 first. Falls back to resolving the host name
        /// (which on many Linux systems only yields 127.0.1.1).
        /// </summary>
        public static IList<IPAddress> Get()
        {
            var result = new List<IPAddress>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;
                    foreach (UnicastIPAddressInformation info in ni.GetIPProperties().UnicastAddresses)
                    {
                        IPAddress address = info.Address;
                        if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal)
                            continue;
                        if (address.AddressFamily == AddressFamily.InterNetwork || address.AddressFamily == AddressFamily.InterNetworkV6)
                            result.Add(address);
                    }
                }
            }
            catch (NetworkInformationException)
            {
            }
            catch (PlatformNotSupportedException)
            {
            }
            if (result.Count == 0)
            {
                try
                {
                    result.AddRange(Dns.GetHostAddresses(String.Empty));
                }
                catch (SocketException)
                {
                }
            }
            return result.OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).ToList();
        }
    }
}
