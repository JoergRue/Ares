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
using System.Globalization;
using System.Threading;
using ManagedBass;
using ManagedBass.Mix;

namespace Ares.Playing
{
    /// <summary>
    /// The source channel of a web radio element, which survives broken connections.
    /// </summary>
    /// <remarks>
    /// BASS's own reconnecting only resumes downloads of a known length: an endless radio
    /// stream simply ends when the connection is lost, and a connection that stops delivering
    /// data without closing stalls the stream for ever. Therefore the internet stream is played
    /// through a decoding mixer that never ends (BASS_MIXER_NONSTOP: silence without a source).
    /// The player builds its effects on the mixer, so the player's channel stays the same while
    /// a watchdog replaces a broken internet stream inside the mixer, with growing delays between
    /// the attempts. The mixer ends (and the element finishes) only when a stream of a known
    /// length (HTTP Content-Length) has been played completely, or when reconnecting has failed
    /// for too long. Freeing the mixer (the player stops the element) stops the watchdog.
    /// </remarks>
    sealed class WebRadioSource
    {
        private const int WatchIntervalMs = 1000;
        // no new data for this long: the connection is considered broken
        private const int StallTimeoutMs = 10000;
        // the mixer hasn't been played for this long: the player has lost it, stop watching
        private const int OrphanTimeoutMs = 30000;
        // a connection which worked for this long resets the delays and the time limit
        private const int StableConnectionMs = 20000;
        // stop trying after this long without a stable connection
        private const int GiveUpAfterMs = 5 * 60 * 1000;
        private static readonly int[] RetryDelaysMs = { 1000, 2000, 4000, 8000, 15000, 30000 };

        /// <summary>
        /// Opens the stream and returns the mixer channel (a decoding channel), or 0 on error.
        /// </summary>
        public static int Create(int elementId, String url, BassFlags decodeFlags, out Errors error)
        {
            BassFlags streamFlags = decodeFlags | BassFlags.Decode | BassFlags.StreamDownloadBlocks;
            int stream = Bass.CreateStream(url, 0, streamFlags, null, IntPtr.Zero);
            if (stream == 0)
            {
                error = Bass.LastError;
                return 0;
            }
            ChannelInfo info = Bass.ChannelGetInfo(stream);
            int mixer = BassMix.CreateMixerStream(info.Frequency, info.Channels, BassFlags.Decode | BassFlags.MixerNonStop);
            if (mixer == 0)
            {
                error = Bass.LastError;
                Bass.StreamFree(stream);
                return 0;
            }
            WebRadioSource source = new WebRadioSource(elementId, url, streamFlags, mixer);
            if (Bass.ChannelSetSync(mixer, SyncFlags.Free, 0, source.m_FreeSyncProc, IntPtr.Zero) == 0
                || !source.AttachStream(stream))
            {
                error = Bass.LastError;
                Bass.StreamFree(mixer);
                Bass.StreamFree(stream);
                return 0;
            }
            lock (s_Sources)
            {
                // keeps the sync delegates and the timer alive while BASS may call them
                s_Sources[mixer] = source;
            }
            source.m_MixerProgressAt = Environment.TickCount64;
            source.m_Timer.Change(WatchIntervalMs, Timeout.Infinite);
            error = Errors.OK;
            return mixer;
        }

        private WebRadioSource(int elementId, String url, BassFlags streamFlags, int mixer)
        {
            m_ElementId = elementId;
            m_Url = url;
            m_StreamFlags = streamFlags;
            m_Mixer = mixer;
            m_EndSyncProc = new SyncProcedure(StreamEndSync);
            m_FreeSyncProc = new SyncProcedure(MixerFreeSync);
            m_Timer = new Timer(WatchTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
        }

        // Puts a new internet stream into the mixer. BASS is called without holding m_Lock,
        // because the mixer calls StreamEndSync while it holds its own lock.
        private bool AttachStream(int stream)
        {
            if (Bass.ChannelSetSync(stream, SyncFlags.End | SyncFlags.Mixtime, 0, m_EndSyncProc, IntPtr.Zero) == 0)
                return false;
            long contentLength = GetContentLength(stream);
            lock (m_Lock)
            {
                if (m_Stopped)
                    return false;
                m_ContentLength = contentLength;
                m_DownloadAtEnd = -1;
                m_ConnectedAt = Environment.TickCount64;
                m_LastDownloadPos = -1;
                m_LastBufferPos = -1;
                m_LastProgressAt = m_ConnectedAt;
                m_EndSeenWithoutSync = false;
                Volatile.Write(ref m_EndedStream, 0);
                Volatile.Write(ref m_Stream, stream);
            }
            if (!BassMix.MixerAddChannel(m_Mixer, stream, BassFlags.MixerChanDownMix | BassFlags.AutoFree))
            {
                lock (m_Lock)
                {
                    Volatile.Write(ref m_Stream, 0);
                }
                return false;
            }
            return true;
        }

        // Content-Length of the HTTP answer: a file, not a radio station. -1 if there is none.
        private static long GetContentLength(int stream)
        {
            IntPtr tags = Bass.ChannelGetTags(stream, TagType.HTTP);
            if (tags == IntPtr.Zero)
                return -1;
            foreach (String header in Extensions.ExtractMultiStringAnsi(tags))
            {
                const String name = "Content-Length:";
                if (header.StartsWith(name, StringComparison.OrdinalIgnoreCase)
                    && long.TryParse(header.Substring(name.Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long length))
                {
                    return length;
                }
            }
            return -1;
        }

        // BASS calls this while the mixer decodes: only take note and wake the watchdog.
        private void StreamEndSync(int handle, int channel, int data, IntPtr user)
        {
            if (channel != Volatile.Read(ref m_Stream))
                return;
            Interlocked.Exchange(ref m_DownloadAtEnd, Bass.StreamGetFilePosition(channel, FileStreamPosition.Download));
            Volatile.Write(ref m_EndedStream, channel);
            try
            {
                m_Timer.Change(0, Timeout.Infinite);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private void MixerFreeSync(int handle, int channel, int data, IntPtr user)
        {
            int stream;
            lock (m_Lock)
            {
                m_Stopped = true;
                stream = Volatile.Read(ref m_Stream);
                Volatile.Write(ref m_Stream, 0);
                m_Timer.Dispose();
            }
            lock (s_Sources)
            {
                s_Sources.Remove(m_Mixer);
            }
            if (stream != 0)
            {
                // not inside BASS's callback
                ThreadPool.QueueUserWorkItem(_ => Bass.StreamFree(stream));
            }
        }

        private void WatchTimerElapsed(object state)
        {
            // The end sync can wake the watchdog while it runs; never run it twice at once.
            if (Interlocked.Exchange(ref m_Watching, 1) == 1)
            {
                Volatile.Write(ref m_WatchAgain, 1);
                return;
            }
            try
            {
                do
                {
                    Volatile.Write(ref m_WatchAgain, 0);
                    Watch();
                }
                while (Volatile.Read(ref m_WatchAgain) == 1);
            }
            catch (Exception ex)
            {
                ErrorHandling.AddMessage(MessageType.Error, ex.Message);
            }
            finally
            {
                Volatile.Write(ref m_Watching, 0);
            }
        }

        private void Watch()
        {
            int stream;
            lock (m_Lock)
            {
                if (m_Stopped || m_Finishing)
                    return;
                stream = Volatile.Read(ref m_Stream);
            }
            // Only a mixer which is played can tell whether the stream works. One which nobody
            // plays any more (the player lost its channel without freeing it) is given up.
            long now = Environment.TickCount64;
            long mixerPos = Bass.ChannelGetPosition(m_Mixer, PositionFlags.Bytes);
            if (mixerPos != m_LastMixerPos)
            {
                m_LastMixerPos = mixerPos;
                m_MixerProgressAt = now;
            }
            if (now - m_MixerProgressAt >= OrphanTimeoutMs)
            {
                Abandon();
                return;
            }
            bool mixerPlays = now - m_MixerProgressAt < 2 * WatchIntervalMs;
            if (stream != 0)
            {
                if (mixerPlays)
                    CheckStream(stream);
                else
                    m_LastProgressAt = now; // no stall while nothing is played
            }
            else if (mixerPlays)
            {
                TryReconnect();
            }
            lock (m_Lock)
            {
                if (!m_Stopped && !m_Finishing)
                {
                    int delay = WatchIntervalMs;
                    if (Volatile.Read(ref m_Stream) == 0)
                        delay = (int)Math.Clamp(m_NextAttemptAt - Environment.TickCount64, 10, WatchIntervalMs);
                    m_Timer.Change(delay, Timeout.Infinite);
                }
            }
        }

        private void CheckStream(int stream)
        {
            long now = Environment.TickCount64;
            // The end sync can be missed if the stream ended while it was attached; the
            // stream also frees itself when it ends (AutoFree), so ask BASS as well.
            bool endSynced = Volatile.Read(ref m_EndedStream) == stream;
            bool ended = endSynced || Bass.ChannelIsActive(stream) == PlaybackState.Stopped;
            bool stalled = false;
            if (ended)
            {
                long downloaded = Interlocked.Read(ref m_DownloadAtEnd);
                if (!endSynced && m_ContentLength > 0)
                {
                    // the end sync may still be on its way: ask BASS, or wait for it once
                    downloaded = Math.Max(downloaded, Bass.StreamGetFilePosition(stream, FileStreamPosition.Download));
                    if (downloaded < m_ContentLength && !m_EndSeenWithoutSync)
                    {
                        m_EndSeenWithoutSync = true;
                        return;
                    }
                    downloaded = Math.Max(downloaded, Interlocked.Read(ref m_DownloadAtEnd));
                }
                if (m_ContentLength > 0 && downloaded >= m_ContentLength)
                {
                    // a file which was played completely
                    Finish();
                    return;
                }
            }
            else
            {
                // Progress: new data arrives, or the buffer is still being played (the download
                // pauses while the buffer is full, and ends with a file of a known length).
                long downloadPos = Bass.StreamGetFilePosition(stream, FileStreamPosition.Download);
                long bufferPos = Bass.StreamGetFilePosition(stream, FileStreamPosition.Buffer);
                if (downloadPos != m_LastDownloadPos || bufferPos != m_LastBufferPos
                    || (m_ContentLength > 0 && downloadPos >= m_ContentLength))
                {
                    m_LastDownloadPos = downloadPos;
                    m_LastBufferPos = bufferPos;
                    m_LastProgressAt = now;
                    return;
                }
                if (now - m_LastProgressAt < StallTimeoutMs)
                    return;
                stalled = true;
            }

            int delay;
            lock (m_Lock)
            {
                if (m_Stopped || Volatile.Read(ref m_Stream) != stream)
                    return;
                Volatile.Write(ref m_Stream, 0);
                if (m_FailingSince == 0 || now - m_ConnectedAt >= StableConnectionMs)
                {
                    // the connection worked for a while: start again with short delays
                    m_FailingSince = now;
                    m_Attempt = 0;
                }
                else
                {
                    // broken again soon after reconnecting: wait longer
                    ++m_Attempt;
                }
                delay = RetryDelay(m_Attempt);
                m_NextAttemptAt = now + delay;
            }
            BassMix.MixerRemoveChannel(stream);
            Bass.StreamFree(stream);
            ErrorHandling.AddMessage(MessageType.Warning, String.Format(
                stalled ? StringResources.WebRadioStalled : StringResources.WebRadioConnectionLost,
                m_Url, delay / 1000));
        }

        private void TryReconnect()
        {
            long now = Environment.TickCount64;
            lock (m_Lock)
            {
                if (now < m_NextAttemptAt)
                    return;
            }
            if (now - m_FailingSince >= GiveUpAfterMs)
            {
                ErrorHandling.ErrorOccurred(m_ElementId, String.Format(StringResources.WebRadioGivingUp, m_Url, GiveUpAfterMs / 60000));
                Finish();
                return;
            }
            // blocks until connected or until the connection timeout (BASS_CONFIG_NET_TIMEOUT)
            int stream = Bass.CreateStream(m_Url, 0, m_StreamFlags, null, IntPtr.Zero);
            Errors error = Bass.LastError;
            if (stream != 0)
            {
                if (AttachStream(stream))
                {
                    ErrorHandling.AddMessage(MessageType.Info, String.Format(StringResources.WebRadioReconnected, m_Url));
                    return;
                }
                error = Bass.LastError;
                Bass.StreamFree(stream);
            }
            int delay;
            lock (m_Lock)
            {
                if (m_Stopped)
                    return;
                ++m_Attempt;
                delay = RetryDelay(m_Attempt);
                m_NextAttemptAt = Environment.TickCount64 + delay;
            }
            ErrorHandling.AddMessage(MessageType.Info, String.Format(StringResources.WebRadioReconnectFailed,
                m_Url, error, delay / 1000));
        }

        // The player no longer plays the mixer: stop watching and free the stream.
        private void Abandon()
        {
            int stream;
            lock (m_Lock)
            {
                m_Stopped = true;
                stream = Volatile.Read(ref m_Stream);
                Volatile.Write(ref m_Stream, 0);
                m_Timer.Dispose();
            }
            lock (s_Sources)
            {
                s_Sources.Remove(m_Mixer);
            }
            if (stream != 0)
            {
                BassMix.MixerRemoveChannel(stream);
                Bass.StreamFree(stream);
            }
            ErrorHandling.AddMessage(MessageType.Debug, "Web radio " + m_Url + " is no longer played; not reconnecting any more");
        }

        // Lets the mixer end once it has no source: the element finishes like a file.
        private void Finish()
        {
            lock (m_Lock)
            {
                m_Finishing = true;
            }
            Bass.ChannelFlags(m_Mixer, BassFlags.MixerEnd, BassFlags.MixerEnd | BassFlags.MixerNonStop);
        }

        private static int RetryDelay(int attempt)
        {
            return RetryDelaysMs[Math.Min(attempt, RetryDelaysMs.Length - 1)];
        }

        private static readonly Dictionary<int, WebRadioSource> s_Sources = new Dictionary<int, WebRadioSource>();

        private readonly int m_ElementId;
        private readonly String m_Url;
        private readonly BassFlags m_StreamFlags;
        private readonly int m_Mixer;
        private readonly SyncProcedure m_EndSyncProc;
        private readonly SyncProcedure m_FreeSyncProc;
        private readonly Timer m_Timer;
        private readonly Object m_Lock = new Object();

        // read by the end sync without the lock
        private int m_Stream;
        private int m_EndedStream;
        private long m_DownloadAtEnd;

        private bool m_Stopped;
        private bool m_Finishing;
        private long m_ContentLength;
        private long m_ConnectedAt;
        private long m_FailingSince;
        private long m_NextAttemptAt;
        private int m_Attempt;

        // used only by the watchdog
        private long m_LastDownloadPos;
        private long m_LastBufferPos;
        private long m_LastProgressAt;
        private bool m_EndSeenWithoutSync;
        private long m_LastMixerPos = -1;
        private long m_MixerProgressAt;
        private int m_Watching;
        private int m_WatchAgain;
    }
}
