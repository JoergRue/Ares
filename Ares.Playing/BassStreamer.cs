/*
 Copyright (c) 2015  [Joerg Ruedenauer]
 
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
using System.Globalization;
using System.Runtime.InteropServices;
using ManagedBass;
using ManagedBass.Enc;
using ManagedBass.Mix;

namespace Ares.Playing
{
    /// <summary>
    /// Streams the player's output to an Icecast or Shoutcast server.
    /// All played channels are added to a mixer; BASSenc encodes the mixer output
    /// (Ogg Vorbis, MP3 or Opus, through bassenc_ogg / bassenc_mp3 / bassenc_opus)
    /// and sends it to the server. A second encoder (Opus) feeds the web listeners
    /// (the web API's audio stream, e.g. for the Foundry VTT module) while there are any.
    /// </summary>
    class BassStreamer : IStreamer
    {
        private const int ReconnectIntervalMs = 10000;

        public void BeginStreaming(StreamingParameters parameters)
        {
            ErrorSent = false;
            if (IsStreaming)
                EndStreaming();

            lock (m_SyncObject)
            {
                // Opus (also the web listeners' stream) works natively at 48 kHz
                bool opus = parameters.WebAudio || !parameters.CastToServer || parameters.Encoding == StreamEncoding.Opus;
                int sampleRate = opus ? 48000 : 44100;
                m_MixerChannel = BassMix.CreateMixerStream(sampleRate, 2, BassFlags.MixerResume | BassFlags.MixerNonStop);
                if (m_MixerChannel == 0)
                {
                    HandleBassError();
                    return;
                }
                m_Parameters = parameters;
                // without a server for now, the web listeners get the output anyway; the timer tries again
                if (parameters.CastToServer && !StartEncoder(true) && !parameters.WebAudio)
                {
                    Bass.StreamFree(m_MixerChannel);
                    m_MixerChannel = 0;
                    m_Parameters = null;
                    return;
                }
                if (!Bass.ChannelPlay(m_MixerChannel, false))
                {
                    HandleBassError();
                    StopEncoder();
                    Bass.StreamFree(m_MixerChannel);
                    m_MixerChannel = 0;
                    m_Parameters = null;
                    return;
                }
                IsStreaming = true;
                if (parameters.CastToServer)
                    m_ReconnectTimer = new System.Threading.Timer(CheckConnection, null, ReconnectIntervalMs, ReconnectIntervalMs);
            }
        }

        private static String EncoderOptions(StreamingParameters parameters)
        {
            int bitrate = (int)parameters.Bitrate;
            switch (parameters.Encoding)
            {
                case StreamEncoding.Ogg:
                    // constant bitrate
                    return String.Format(CultureInfo.InvariantCulture, "-b {0} -m {0} -M {0}", bitrate);
                case StreamEncoding.Lame:
                    // constant bitrate, stereo, high quality
                    return String.Format(CultureInfo.InvariantCulture, "-b {0} -m s -h", bitrate);
                case StreamEncoding.Opus:
                    return String.Format(CultureInfo.InvariantCulture, "--bitrate {0}", bitrate);
                default:
                    return null;
            }
        }

        private static String MountPoint(StreamingParameters parameters)
        {
            switch (parameters.Encoding)
            {
                case StreamEncoding.Ogg:
                    return "/" + parameters.StreamName + ".ogg";
                case StreamEncoding.Opus:
                    return "/" + parameters.StreamName + ".opus";
                default:
                    return "/" + parameters.StreamName;
            }
        }

        /// <summary>
        /// Starts the encoder on the mixer and connects it to the server.
        /// Must be called with m_SyncObject held.
        /// </summary>
        private bool StartEncoder(bool reportErrors)
        {
            StreamingParameters parameters = m_Parameters;
            String options = EncoderOptions(parameters);
            if (options == null)
            {
                // WAV and WMA streaming are no longer supported
                ErrorHandling.AddMessage(MessageType.Error, String.Format(StringResources.EncoderNotFound, parameters.Encoding));
                return false;
            }
            String encoderLibrary = parameters.Encoding == StreamEncoding.Ogg ? "bassenc_ogg" :
                (parameters.Encoding == StreamEncoding.Opus ? "bassenc_opus" : "bassenc_mp3");
            int encoder;
            try
            {
                // Queue: encoding is done asynchronously, so a slow connection doesn't block the mixer.
                EncodeFlags flags = EncodeFlags.Queue;
                switch (parameters.Encoding)
                {
                    case StreamEncoding.Ogg:
                        encoder = BassEnc_Ogg.Start(m_MixerChannel, options, flags, null, IntPtr.Zero);
                        break;
                    case StreamEncoding.Opus:
                        encoder = BassEnc_Opus.Start(m_MixerChannel, options, flags, null, IntPtr.Zero);
                        break;
                    default:
                        encoder = BassEnc_Mp3.Start(m_MixerChannel, options, flags, null, IntPtr.Zero);
                        break;
                }
            }
            catch (DllNotFoundException)
            {
                ErrorHandling.AddMessage(MessageType.Error, String.Format(StringResources.EncoderNotFound, encoderLibrary));
                return false;
            }
            if (encoder == 0)
            {
                if (reportErrors)
                    HandleBassError();
                return false;
            }

            String content = parameters.Encoding == StreamEncoding.Lame ? "audio/mpeg" : "application/ogg";
            String server;
            String password;
            if (parameters.Streamer == StreamerType.Icecast)
            {
                server = parameters.ServerAddress + ":" + parameters.ServerPort.ToString(CultureInfo.InvariantCulture) + MountPoint(parameters);
                password = String.IsNullOrEmpty(parameters.Username) ? parameters.Password : parameters.Username + ":" + parameters.Password;
            }
            else
            {
                server = parameters.ServerAddress + ":" + parameters.ServerPort.ToString(CultureInfo.InvariantCulture);
                // SHOUTcast 2 (DNAS 2) logs in with "user:password"; SHOUTcast 1 with the password only
                password = String.IsNullOrEmpty(parameters.Username) ? parameters.Password : parameters.Username + ":" + parameters.Password;
            }
            if (!BassEnc.CastInit(encoder, server, password, content, parameters.StreamName, null, null, null, null, (int)parameters.Bitrate, false))
            {
                BassEnc.EncodeStop(encoder);
                if (!ErrorSent)
                {
                    ErrorHandling.AddMessage(MessageType.Error, "Could not connect to streaming server: " + Bass.LastError);
                    ErrorSent = true;
                }
                else
                {
                    ErrorHandling.AddMessage(MessageType.Debug, "Could not connect to streaming server: " + Bass.LastError);
                }
                // a reconnect is attempted later
                return !reportErrors;
            }
            m_EncoderNotify = EncoderNotification;
            BassEnc.EncodeSetNotify(encoder, m_EncoderNotify, IntPtr.Zero);
            m_Encoder = encoder;
            ErrorHandling.AddMessage(MessageType.Info, "Connected to streaming server");
            return true;
        }

        private void StopEncoder()
        {
            if (m_Encoder != 0)
            {
                BassEnc.EncodeStop(m_Encoder);
                m_Encoder = 0;
            }
        }

        private void EncoderNotification(int handle, EncodeNotifyStatus status, IntPtr user)
        {
            if (status == EncodeNotifyStatus.CastServerConnectionDied || status == EncodeNotifyStatus.EncoderDied || status == EncodeNotifyStatus.CastTimeout)
            {
                // Called from a BASS thread; the encoder is stopped and restarted by the reconnect timer.
                ErrorHandling.AddMessage(ErrorSent ? MessageType.Debug : MessageType.Info, "Connection to streaming server lost (" + status + ")");
                ErrorSent = true;
            }
        }

        private void CheckConnection(object state)
        {
            lock (m_SyncObject)
            {
                if (!IsStreaming || m_MixerChannel == 0 || m_Parameters == null)
                    return;
                if (m_Encoder != 0 && BassEnc.EncodeIsActive(m_Encoder) != PlaybackState.Stopped)
                    return;
                StopEncoder();
                StartEncoder(false);
            }
        }

        public void EndStreaming()
        {
            if (!IsStreaming)
                return;
            bool cast;
            lock (m_SyncObject)
            {
                cast = m_Parameters != null && m_Parameters.CastToServer;
                EndAudioListenersLocked();
                if (m_ReconnectTimer != null)
                {
                    m_ReconnectTimer.Dispose();
                    m_ReconnectTimer = null;
                }
                StopEncoder();
                m_Parameters = null;
                if (m_MixerChannel != 0)
                    Bass.StreamFree(m_MixerChannel);
                m_MixerChannel = 0;
                IsStreaming = false;
            }
            if (cast)
                ErrorHandling.AddMessage(MessageType.Info, "Disconnected from streaming server");
            ErrorSent = false;
        }

        #region Web listeners

        /// <summary>Opus bitrate (kbit/s) of the web listeners' stream.</summary>
        private const int AudioBitrate = 128;

        // m_SyncObject guards the encoder handle, m_AudioSync the listeners and the header pages:
        // the encoder calls back on its own thread, and EncodeStop may wait for it.
        // Order: m_SyncObject before m_AudioSync.
        private readonly Object m_AudioSync = new Object();
        private readonly List<IAudioStreamListener> m_AudioListeners = new List<IAudioStreamListener>();
        private readonly List<byte[]> m_AudioHeaders = new List<byte[]>();
        private bool m_AudioHeadersComplete;
        private OggPageSplitter m_AudioSplitter;
        private int m_AudioEncoder;
        /// <summary>Passed to the encoder as user data: callbacks of an encoder that was stopped are ignored.</summary>
        private long m_AudioGeneration;
        private EncodeProcedure m_AudioProc;

        public bool AddAudioListener(IAudioStreamListener listener)
        {
            lock (m_SyncObject)
            {
                if (!IsStreaming || m_MixerChannel == 0)
                    return false;
                if (m_AudioEncoder == 0 && !StartAudioEncoder())
                    return false;
                lock (m_AudioSync)
                {
                    // the header pages that came so far; the rest follows with the other pages
                    foreach (byte[] header in m_AudioHeaders)
                        listener.PageReceived(header);
                    m_AudioListeners.Add(listener);
                }
                return true;
            }
        }

        public void RemoveAudioListener(IAudioStreamListener listener)
        {
            lock (m_SyncObject)
            {
                bool last;
                lock (m_AudioSync)
                {
                    if (!m_AudioListeners.Remove(listener))
                        return;
                    last = m_AudioListeners.Count == 0;
                }
                if (last)
                    StopAudioEncoder();
            }
        }

        public void EndAudioListeners()
        {
            lock (m_SyncObject)
            {
                EndAudioListenersLocked();
            }
        }

        private void EndAudioListenersLocked()
        {
            StopAudioEncoder();
            List<IAudioStreamListener> listeners;
            lock (m_AudioSync)
            {
                listeners = new List<IAudioStreamListener>(m_AudioListeners);
                m_AudioListeners.Clear();
            }
            foreach (IAudioStreamListener listener in listeners)
                listener.StreamEnded();
        }

        /// <summary>Must be called with m_SyncObject held.</summary>
        private bool StartAudioEncoder()
        {
            long generation;
            lock (m_AudioSync)
            {
                m_AudioHeaders.Clear();
                m_AudioHeadersComplete = false;
                m_AudioSplitter = new OggPageSplitter();
                generation = ++m_AudioGeneration;
            }
            m_AudioProc ??= AudioEncoded;
            int encoder;
            try
            {
                String options = String.Format(CultureInfo.InvariantCulture, "--bitrate {0} --max-delay 100", AudioBitrate);
                encoder = BassEnc_Opus.Start(m_MixerChannel, options, EncodeFlags.Queue, m_AudioProc, new IntPtr(generation));
            }
            catch (DllNotFoundException)
            {
                ErrorHandling.AddMessage(MessageType.Error, String.Format(StringResources.EncoderNotFound, "bassenc_opus"));
                return false;
            }
            if (encoder == 0)
            {
                HandleBassError();
                return false;
            }
            m_AudioEncoder = encoder;
            return true;
        }

        /// <summary>Must be called with m_SyncObject held.</summary>
        private void StopAudioEncoder()
        {
            if (m_AudioEncoder == 0)
                return;
            lock (m_AudioSync)
            {
                ++m_AudioGeneration;
            }
            BassEnc.EncodeStop(m_AudioEncoder);
            m_AudioEncoder = 0;
        }

        private void AudioEncoded(int handle, int channel, IntPtr buffer, int length, IntPtr user)
        {
            if (buffer == IntPtr.Zero || length <= 0)
                return;
            byte[] data = new byte[length];
            Marshal.Copy(buffer, data, 0, length);
            lock (m_AudioSync)
            {
                if (user.ToInt64() != m_AudioGeneration)
                    return;
                m_AudioSplitter.Append(data, page =>
                {
                    if (!m_AudioHeadersComplete)
                    {
                        // OpusHead and OpusTags; a listener that joins later needs them first
                        if (OggPageSplitter.GranulePosition(page) == 0)
                            m_AudioHeaders.Add(page);
                        else
                            m_AudioHeadersComplete = true;
                    }
                    foreach (IAudioStreamListener listener in m_AudioListeners)
                        listener.PageReceived(page);
                });
            }
        }

        #endregion


        public bool IsStreaming { get; set; }

        private bool ErrorSent { get; set; }

        public bool AddChannel(int channel)
        {
            if (!IsStreaming)
                return false;
            bool result = BassMix.MixerAddChannel(m_MixerChannel, channel, BassFlags.MixerChanDownMix | BassFlags.MixerChanNoRampin | BassFlags.AutoFree);
            if (!result)
                HandleBassError();
            return result;
        }

        private Object m_SyncObject = new object();

        public void RemoveChannel(int channel)
        {
            if (!IsStreaming)
                return;
            BassMix.MixerRemoveChannel(channel);
        }

        private void HandleBassError()
        {
            ErrorHandling.BassErrorOccurred(0, StringResources.StreamingError);
        }

        public static BassStreamer Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = new BassStreamer();
                }
                return s_Instance;
            }
        }

        private int m_MixerChannel;
        private int m_Encoder;
        private StreamingParameters m_Parameters;
        private EncodeNotifyProcedure m_EncoderNotify;
        private System.Threading.Timer m_ReconnectTimer;
        private static BassStreamer s_Instance;
    }
}
