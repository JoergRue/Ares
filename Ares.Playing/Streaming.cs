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

namespace Ares.Playing
{
    public enum StreamEncoding
    {
        Wma,
        Ogg,
        Lame,
        Wav,
        Opus
    }

    public enum StreamerType
    {
        Shoutcast,
        Icecast
    }

    public enum StreamingBitrate
    {
            kbps_32 = 32,
            kbps_48 = 48,
            kbps_64 = 64,
            kbps_96 = 96,
            kbps_128 = 128,
            kbps_144 = 144,
            kbps_192 = 192
    }

    public class StreamingParameters
    {
        public StreamEncoding Encoding { get; set; }
        public StreamerType Streamer { get; set; }
        public String Username { get; set; }
        public String Password { get; set; }
        public String ServerAddress { get; set; }
        public int ServerPort { get; set; }
        public String StreamName { get; set; }
        public StreamingBitrate Bitrate { get; set; }
        /// <summary>Whether the output goes to an Icecast or Shoutcast server (the other settings above)</summary>
        public bool CastToServer { get; set; } = true;
        /// <summary>Whether the output is also offered to web listeners (IStreamer.AddAudioListener);
        /// then streaming goes on while the server can't be reached</summary>
        public bool WebAudio { get; set; }
    }

    /// <summary>
    /// Receives the player's output as an Ogg Opus stream, page by page (the web API's audio stream).
    /// A new listener gets the stream's header pages first.
    /// </summary>
    public interface IAudioStreamListener
    {
        /// <summary>One complete Ogg page. Called on an encoder thread; must not block.</summary>
        void PageReceived(byte[] page);
        /// <summary>The stream ended (streaming stopped); no more pages follow.</summary>
        void StreamEnded();
    }

    public interface IStreamer
    {
        void BeginStreaming(StreamingParameters parameters);
        bool IsStreaming { get; }
        void EndStreaming();
        /// <summary>Adds a listener while streaming; false if not streaming or the encoder can't start.</summary>
        bool AddAudioListener(IAudioStreamListener listener);
        void RemoveAudioListener(IAudioStreamListener listener);
        /// <summary>Ends the web listeners' streams, but goes on streaming to the server.</summary>
        void EndAudioListeners();
    }

}