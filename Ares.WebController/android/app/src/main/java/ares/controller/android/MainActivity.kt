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

import android.os.Bundle
import android.view.KeyEvent
import com.getcapacitor.BridgeActivity

/** The app's only activity: the web controller in Capacitor's web view. */
class MainActivity : BridgeActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        registerPlugin(AresNativePlugin::class.java)
        super.onCreate(savedInstanceState)
    }

    override fun dispatchKeyEvent(event: KeyEvent): Boolean {
        val up = event.keyCode == KeyEvent.KEYCODE_VOLUME_UP
        if (up || event.keyCode == KeyEvent.KEYCODE_VOLUME_DOWN) {
            val plugin = bridge?.getPlugin("AresNative")?.instance as? AresNativePlugin
            if (plugin != null && plugin.volumeKeysEnabled) {
                // the player's volume instead of the phone's; key-up is swallowed as well
                if (event.action == KeyEvent.ACTION_DOWN) plugin.onVolumeKey(up)
                return true
            }
        }
        return super.dispatchKeyEvent(event)
    }
}
