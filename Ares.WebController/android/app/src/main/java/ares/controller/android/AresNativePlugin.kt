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
package ares.controller.android

import android.content.ActivityNotFoundException
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.net.nsd.NsdManager
import android.net.nsd.NsdServiceInfo
import android.net.wifi.WifiManager
import android.os.Build
import com.getcapacitor.JSObject
import com.getcapacitor.PermissionState
import com.getcapacitor.Plugin
import com.getcapacitor.PluginCall
import com.getcapacitor.PluginMethod
import com.getcapacitor.annotation.CapacitorPlugin
import com.getcapacitor.annotation.Permission
import com.getcapacitor.annotation.PermissionCallback
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.Inet4Address
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.SocketTimeoutException
import java.util.ArrayDeque

/**
 * Native side of the app: finding players (mDNS and the players' UDP broadcast),
 * the local network permission (Android 17) and the hardware volume keys.
 */
@CapacitorPlugin(
    name = "AresNative",
    permissions = [Permission(alias = AresNativePlugin.LOCAL_NETWORK, strings = [AresNativePlugin.LOCAL_NETWORK_PERMISSION])]
)
class AresNativePlugin : Plugin() {

    companion object {
        const val LOCAL_NETWORK = "localNetwork"
        const val LOCAL_NETWORK_PERMISSION = "android.permission.ACCESS_LOCAL_NETWORK"
        private const val SERVICE_TYPE = "_ares-web._tcp."
        /** Android 17: the local network needs a runtime permission. */
        private const val LOCAL_NETWORK_SDK = 37
    }

    /** While true, MainActivity hands the volume keys to [onVolumeKey]. */
    @Volatile
    var volumeKeysEnabled = false
        private set

    private var nsdManager: NsdManager? = null
    private var discoveryListener: NsdManager.DiscoveryListener? = null
    private val resolveQueue = ArrayDeque<NsdServiceInfo>()
    private var resolving = false
    private var multicastLock: WifiManager.MulticastLock? = null
    @Volatile
    private var udpSocket: DatagramSocket? = null
    private var udpThread: Thread? = null

    // --- permission ---

    @PluginMethod
    fun requestLocalNetwork(call: PluginCall) {
        if (Build.VERSION.SDK_INT < LOCAL_NETWORK_SDK || getPermissionState(LOCAL_NETWORK) == PermissionState.GRANTED) {
            call.resolve(JSObject().put("granted", true))
        } else {
            requestPermissionForAlias(LOCAL_NETWORK, call, "localNetworkResult")
        }
    }

    @PermissionCallback
    private fun localNetworkResult(call: PluginCall) {
        call.resolve(JSObject().put("granted", getPermissionState(LOCAL_NETWORK) == PermissionState.GRANTED))
    }

    // --- discovery ---

    @PluginMethod
    fun startDiscovery(call: PluginCall) {
        val udpPort = call.getInt("udpPort", 8009) ?: 8009
        stopAll()
        val wifi = context.applicationContext.getSystemService(Context.WIFI_SERVICE) as WifiManager
        multicastLock = wifi.createMulticastLock("Ares").apply {
            setReferenceCounted(false)
            acquire()
        }
        startNsd()
        startUdp(udpPort)
        call.resolve()
    }

    @PluginMethod
    fun stopDiscovery(call: PluginCall) {
        stopAll()
        call.resolve()
    }

    override fun handleOnDestroy() {
        stopAll()
        super.handleOnDestroy()
    }

    private fun stopAll() {
        discoveryListener?.let { listener ->
            try {
                nsdManager?.stopServiceDiscovery(listener)
            } catch (e: IllegalArgumentException) {
                // not running (any more)
            }
        }
        discoveryListener = null
        synchronized(resolveQueue) {
            resolveQueue.clear()
        }
        udpSocket?.close()
        udpSocket = null
        udpThread = null
        multicastLock?.release()
        multicastLock = null
    }

    private fun report(name: String, host: String, port: Int) {
        notifyListeners("playerFound", JSObject().put("name", name).put("host", host).put("port", port))
    }

    private fun startNsd() {
        val manager = context.getSystemService(Context.NSD_SERVICE) as NsdManager
        nsdManager = manager
        val listener = object : NsdManager.DiscoveryListener {
            override fun onDiscoveryStarted(serviceType: String) {}
            override fun onDiscoveryStopped(serviceType: String) {}
            override fun onStartDiscoveryFailed(serviceType: String, errorCode: Int) {}
            override fun onStopDiscoveryFailed(serviceType: String, errorCode: Int) {}
            override fun onServiceLost(serviceInfo: NsdServiceInfo) {}
            override fun onServiceFound(serviceInfo: NsdServiceInfo) {
                synchronized(resolveQueue) {
                    resolveQueue.add(serviceInfo)
                }
                resolveNext()
            }
        }
        discoveryListener = listener
        manager.discoverServices(SERVICE_TYPE, NsdManager.PROTOCOL_DNS_SD, listener)
    }

    /** NsdManager resolves one service at a time. */
    @Suppress("DEPRECATION")
    private fun resolveNext() {
        val next: NsdServiceInfo
        synchronized(resolveQueue) {
            if (resolving || resolveQueue.isEmpty()) return
            resolving = true
            next = resolveQueue.poll()!!
        }
        nsdManager?.resolveService(next, object : NsdManager.ResolveListener {
            override fun onResolveFailed(serviceInfo: NsdServiceInfo, errorCode: Int) {
                done()
            }

            override fun onServiceResolved(serviceInfo: NsdServiceInfo) {
                val addresses: List<InetAddress> =
                    if (Build.VERSION.SDK_INT >= 34) serviceInfo.hostAddresses else listOfNotNull(serviceInfo.host)
                val address = addresses.firstOrNull { it is Inet4Address } ?: addresses.firstOrNull()
                if (address != null) {
                    report(serviceInfo.serviceName, address.hostAddress ?: "", serviceInfo.port)
                }
                done()
            }

            private fun done() {
                synchronized(resolveQueue) {
                    resolving = false
                }
                resolveNext()
            }
        })
    }

    /**
     * The players broadcast "machineName|0|ipAddress|version|false|useWeb|webPort" (older players:
     * "machineName|tcpPort[|ipAddress]|version|useLegacy|useWeb|webPort").
     */
    private fun startUdp(port: Int) {
        val socket = DatagramSocket(null).apply {
            reuseAddress = true
            broadcast = true
            soTimeout = 1000
            bind(InetSocketAddress(port))
        }
        udpSocket = socket
        val thread = Thread({
            val buffer = ByteArray(512)
            while (udpSocket === socket) {
                try {
                    val packet = DatagramPacket(buffer, buffer.size)
                    socket.receive(packet)
                    val parts = String(packet.data, 0, packet.length, Charsets.UTF_8).split('|')
                    if (parts.size != 6 && parts.size != 7) continue
                    val useWeb = parts[parts.size - 2] == "true"
                    val webPort = parts[parts.size - 1].toIntOrNull() ?: continue
                    if (!useWeb) continue
                    val announced = if (parts.size == 7) parts[2] else ""
                    val host = if (announced.isEmpty() || announced.startsWith("127.") || announced == "::1")
                        packet.address.hostAddress ?: continue else announced
                    report(parts[0], host, webPort)
                } catch (e: SocketTimeoutException) {
                    // look whether the search was stopped
                } catch (e: Exception) {
                    break
                }
            }
        }, "Ares UDP discovery")
        thread.isDaemon = true
        udpThread = thread
        thread.start()
    }

    // --- volume keys ---

    @PluginMethod
    fun setVolumeKeys(call: PluginCall) {
        volumeKeysEnabled = call.getBoolean("enabled", false) ?: false
        call.resolve()
    }

    /** Called by MainActivity for each press (and repeat) of a volume key while enabled. */
    fun onVolumeKey(up: Boolean) {
        notifyListeners("volumeKey", JSObject().put("direction", if (up) "up" else "down"))
    }

    // --- info ---

    @PluginMethod
    fun getAppInfo(call: PluginCall) {
        val info = context.packageManager.getPackageInfo(context.packageName, 0)
        call.resolve(JSObject().put("version", info.versionName ?: ""))
    }

    /** Opens a web page in the phone's browser (the WebView only shows the bundled UI). */
    @PluginMethod
    fun openUrl(call: PluginCall) {
        val url = call.getString("url")
        if (url == null || !(url.startsWith("https://") || url.startsWith("http://"))) {
            call.reject("invalid url")
            return
        }
        try {
            activity.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(url)))
            call.resolve()
        } catch (e: ActivityNotFoundException) {
            call.reject("no browser", e)
        }
    }
}
