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
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ManagedBass;

namespace Ares.Playing
{
    public class BassInitException : Exception
    {
        public BassInitException(String message)
            : base(message)
        {
        }

        public BassInitException(String message, Exception inner)
            : base(message, inner)
        {
        }
    }

    public class BassInit : IDisposable
    {
        private int bassPlugin1 = 0;
        private int bassPlugin2 = 0;
        private int bassPlugin3 = 0;

        private static String GetBassInitErrorMessage()
        {
            switch (Bass.LastError)
            {
                case Errors.Device:
                    return StringResources.BassDeviceInvalid;
                case Errors.Already:
                    return StringResources.BassDeviceAlready;
                case Errors.Driver:
                    return StringResources.BassDeviceDriver;
                case Errors.SampleFormat:
                    return StringResources.BassDeviceFormat;
                case Errors.Memory:
                    return StringResources.BassNoMem;
                case Errors.No3D:
                    return StringResources.BassNo3D;
                default:
                    return StringResources.BassUnknown;
            }
        }

        private static String MakeBassInitErrorMessage()
        {
            String errorMessage = GetBassInitErrorMessage();
            int device = Bass.CurrentDevice;
            DeviceInfo deviceInfo;
            if (device != -1 && Bass.GetDeviceInfo(device, out deviceInfo))
            {
                String deviceStr = String.Format(StringResources.BassDeviceInfo, deviceInfo.Name,
                    deviceInfo.Driver != null ? deviceInfo.Driver : StringResources.NoDeviceDriver,
                    deviceInfo.IsEnabled ? StringResources.DeviceEnabled : StringResources.DeviceDisabled);
                return String.Format(StringResources.BassInitFail, errorMessage, deviceStr);
            }
            return String.Format(StringResources.BassInitFail, errorMessage, StringResources.NoDevice);
        }

		private static bool LoadBassPlugin(String pluginName, out int pluginHandle)
		{
			#if ANDROID
			Java.Lang.JavaSystem.LoadLibrary(pluginName);
			String libName = "lib" + pluginName + ".so";
			#else
			// Native libraries are copied next to the application (see Directory.Build.targets).
			String fileName = OperatingSystem.IsWindows() ? pluginName + ".dll"
				: OperatingSystem.IsMacOS() ? "lib" + pluginName + ".dylib"
				: "lib" + pluginName + ".so";
			String libName = System.IO.Path.Combine(AppContext.BaseDirectory, fileName);
			if (!System.IO.File.Exists(libName))
			{
				pluginHandle = 0;
				return false;
			}
			#endif
			pluginHandle = Bass.PluginLoad(libName);
			return true;
		}

        public BassInit(int deviceIndex, Action<String> warningHandler)
        {
            try 
            {
                if (!Bass.Init(deviceIndex, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero))
                {
                    throw new BassInitException(MakeBassInitErrorMessage());
                }

                Bass.Configure(Configuration.NetPlaylist, 1);

				#if ANDROID
				Java.Lang.JavaSystem.LoadLibrary("bass_fx");
				#endif
                // Querying the version loads bass_fx, which registers its effects with BASS.
                try
                {
                    GC.KeepAlive(ManagedBass.Fx.BassFx.Version);
                }
                catch (DllNotFoundException)
                {
                    throw new BassInitException(StringResources.BassFxLoadFail);
                }

				bool pluginExists = LoadBassPlugin("bassflac", out bassPlugin1);
                if (bassPlugin1 == 0 && (!pluginExists || Bass.LastError != Errors.Already))
                {
                    warningHandler(StringResources.BassFlacLoadFail);
                }

				// Optional plugin (on Windows, BASS can also decode AAC through the OS codecs).
				pluginExists = LoadBassPlugin("bass_aac", out bassPlugin2);
                if (pluginExists && bassPlugin2 == 0 && Bass.LastError != Errors.Already)
                {
                    warningHandler(StringResources.BassAacLoadFail);
                }

				pluginExists = LoadBassPlugin("bassopus", out bassPlugin3);
                if (bassPlugin3 == 0 && (!pluginExists || Bass.LastError != Errors.Already))
                {
                    warningHandler(StringResources.BassOpusLoadFail);
                }
            }
            catch (BassInitException)
            {
                throw;
            }
            catch (DllNotFoundException ex)
            {
                throw new BassInitException(StringResources.BassLoadFail, ex);
            }
            catch (Exception ex)
            {
                // e.g. DllNotFoundException if the native BASS library is missing
                throw new BassInitException(String.Format(StringResources.BassInitFail,
                                              ex.Message + "(" + ex.GetType().FullName + ")",
                                              ex.StackTrace), ex);
            }
        }

        public class OutputDevice
        {
            public int Index { get; set; }
            public String Name { get; set; }
        }

        public static List<OutputDevice> GetDevices()
        {
            var result = new List<OutputDevice>();
            result.Add(new OutputDevice() { Index = -1, Name = StringResources.Default });
            // device 0 is the "no sound" device
            DeviceInfo info;
            for (int i = 1; Bass.GetDeviceInfo(i, out info); ++i)
            {
                result.Add(new OutputDevice() { Index = i, Name = info.Name });
            }
            return result;
        }

        public void SwitchDevice(int newDevice)
        {
            try
            { 
                Bass.Free();
                if (!Bass.Init(newDevice, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero))
                {
                    throw new BassInitException(MakeBassInitErrorMessage());
                }
            }
            catch (Exception ex)
            {
                Bass.Init(-1, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero);
                throw new BassInitException(String.Format(StringResources.BassInitFail,
                                              ex.Message + "(" + ex.GetType().FullName + ")",
                                              ex.StackTrace));
            }
        }

        public void Dispose()
        {
            if (bassPlugin1 != 0)
                Bass.PluginFree(bassPlugin1);
            if (bassPlugin2 != 0)
                Bass.PluginFree(bassPlugin2);
            if (bassPlugin3 != 0)
                Bass.PluginFree(bassPlugin3);
            Bass.Free();
        }
    }
}
