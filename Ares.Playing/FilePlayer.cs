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
using ManagedBass;
using ManagedBass.Fx;
using ManagedBass.Mix;
#if ANDROID
using Ares.Settings;
#endif

namespace Ares.Playing
{
    class FilePlayer : IFilePlayer
    {
        public int PlayFile(ISoundFile file, int fadeInTime, PlayingFinished callback, bool loop)
        {
            int channel = 0;
            BassFlags speakerFlag = GetSpeakerFlag(file);
            BassFlags decodeFlag = BassFlags.Decode;
            if (file.SoundFileType == SoundFileType.Music && file.Effects.SpeakerAssignment.Active)
            {
                switch (file.Effects.SpeakerAssignment.Assignment)
                {
                    case Data.SpeakerAssignment.AllSpeakers:
                    case Data.SpeakerAssignment.BothCenterRears:
                    case Data.SpeakerAssignment.BothFronts:
                    case Data.SpeakerAssignment.BothRears:
                    case Data.SpeakerAssignment.CenterAndSubwoofer:
                    case Data.SpeakerAssignment.Default:
                        break;
                    default:
                        decodeFlag |= BassFlags.Mono;
                        break;
                }
            }
#if ANDROID
			System.Runtime.InteropServices.GCHandle gcHandle = new System.Runtime.InteropServices.GCHandle();
#endif
            if (file.SoundFileType == SoundFileType.WebRadio)
            {
                channel = Bass.CreateStream(file.Path, 0, decodeFlag | BassFlags.StreamDownloadBlocks, null, IntPtr.Zero);
            }
            else
            {
#if ANDROID
			    byte[] buffer = null;
			    long length = 0;
			    try 
			    {
#if ANDROID
					if (file.Path.IsSmbFile())
					{
						buffer = SambaHelpers.GetFileContent(file.Path);
						length = buffer.Length;
					}
					else
					{
#endif						
					    System.IO.FileStream fs = System.IO.File.OpenRead(file.Path);
					    length = fs.Length;
					    buffer = new byte[length];
					    fs.Read (buffer, 0, (int)length);
					    fs.Close ();
#if ANDROID
					}
#endif
			    }
			    catch (System.IO.IOException e)
			    {
				    ErrorHandling.ErrorOccurred(file.Id, e.Message);
				    return 0;
			    }
			    gcHandle = System.Runtime.InteropServices.GCHandle.Alloc(buffer, System.Runtime.InteropServices.GCHandleType.Pinned);
			    channel = Bass.CreateStream(gcHandle.AddrOfPinnedObject(), 0L, length, decodeFlag);
#else // #if ANDROID
                channel = Bass.CreateStream(file.Path, 0, 0, decodeFlag);
#endif
            }
            if (channel == 0)
            {
#if ANDROID
				if (gcHandle.IsAllocated)
				  gcHandle.Free();
#endif
                ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                return 0;
            }
            RunningFileInfo info = new RunningFileInfo();
            bool isStreaming = BassStreamer.Instance.IsStreaming;
            bool useMultiSpeakerChannels = false;
            int speakers = 2;
            int origChannel = channel;
            if (!isStreaming && file.Effects != null 
                && file.Effects.SpeakerAssignment.Active && file.Effects.SpeakerAssignment.Assignment == Data.SpeakerAssignment.AllSpeakers 
                && !file.Effects.Balance.Active && !file.Effects.Pitch.Active && !file.Effects.Tempo.Active)
            {
                speakers = GetSpeakerCount();
                if (speakers > 2)
                {
                    useMultiSpeakerChannels = true;
                }
            }

            BassFlags flags = BassFlags.Default;
            if (isStreaming)
                flags = BassFlags.FxFreeSource | BassFlags.Decode;
            else if (useMultiSpeakerChannels)
                flags = BassFlags.FxFreeSource | BassFlags.Decode;
            else
                flags = BassFlags.AutoFree | BassFlags.FxFreeSource | speakerFlag;
            channel = BassFx.TempoCreate(channel, flags);
            if (channel == 0)
            {
#if ANDROID
				if (gcHandle.IsAllocated)
				  gcHandle.Free();
#endif
                ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                return 0;
            }
            bool result = true;
            if (useMultiSpeakerChannels)
            {
                int splitStream = BassMix.CreateSplitStream(channel, BassFlags.AutoFree | BassFlags.SpeakerFront, null);
                if (splitStream == 0)
                {
                    result = false;
                }
                else
                {
                    int splitStream2 = BassMix.CreateSplitStream(channel, BassFlags.AutoFree | BassFlags.SpeakerRear, null);
                    if (splitStream2 == 0)
                    {
                        result = false;
                    }
                    else
                    {
                        Bass.ChannelSetLink(splitStream, splitStream2);
                        info.LinkedChannels = new List<int>();
                        info.LinkedChannels.Add(splitStream2);
                    }
                    if (result && speakers > 4)
                    {
                        int splitStream3 = BassMix.CreateSplitStream(channel, BassFlags.AutoFree | BassFlags.SpeakerCenterLFE, null);
                        if (splitStream3 == 0)
                        {
                            result = false;
                        }
                        else
                        {
                            Bass.ChannelSetLink(splitStream, splitStream3);
                            info.LinkedChannels.Add(splitStream3);
                        }
                    }
                    if (result && speakers > 6)
                    {
                        int splitStream4 = BassMix.CreateSplitStream(channel, BassFlags.AutoFree | BassFlags.SpeakerRearCenter, null);
                        if (splitStream4 == 0)
                        {
                            result = false;
                        }
                        else
                        {
                            Bass.ChannelSetLink(splitStream, splitStream4);
                            info.LinkedChannels.Add(splitStream4);
                        }
                    }
                    if (result)
                        channel = splitStream;
                }
            }
            if (result)
            {
                lock (m_Mutex)
                {
                    info.EndAction = new Action(() =>
                    {
                        callback(file.Id, channel);
                    });
                    info.Volume = file.Volume;
                }
                if (!loop)
                {
                    int sync = 0;
                    // If CueOut is active ...
                    if (file.Effects.CueOut.Active)
                    {
                        // Convert the CueOut position (seconds) into a byte offset
                        long cueOutPos = Bass.ChannelSeconds2Bytes(channel, file.Effects.CueOut.Position);
                        // Set the "end" sync to that position
                        sync = Bass.ChannelSetSync(channel, SyncFlags.Position, cueOutPos, m_CueOutSync, new IntPtr(file.Id));
                    }
                    else
                    {
                        // Default: set the "end" sync to the end of the stream
                        sync = Bass.ChannelSetSync(channel, SyncFlags.End, 0, m_EndSync, IntPtr.Zero);
                    }

                    if (sync == 0)
                    {
#if ANDROID
						if (gcHandle.IsAllocated)
						  gcHandle.Free();
#endif
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                        return 0;
                    }
                    else
                    {
                        lock (m_Mutex)
                        {
                            m_NotLoops[channel] = sync;
                        }
                    }
                }
                if (!SetStartVolume(file, fadeInTime, channel, info))
                {
                    return 0;
                }
                info.CrossFade = false;
                if (file.Effects != null && file.Effects.FadeOutTime != 0)
                {
                    long totalLength = Bass.ChannelGetLength(channel);
                    if (totalLength == -1)
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                        return 0;
                    }
                    long fadeOutLength = Bass.ChannelSeconds2Bytes(channel, 0.001 * file.Effects.FadeOutTime);
                    if (fadeOutLength == -1)
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                        return 0;
                    }
                    if (fadeOutLength > totalLength)
                    {
                        fadeOutLength = totalLength;
                    }
                    // If CueOut is active ...
                    if (file.Effects.CueOut.Active)
                    {
                        // Convert the CueOut position (seconds) into a byte offset
                        long cueOutPos = Bass.ChannelSeconds2Bytes(channel, file.Effects.CueOut.Position);
                        // Set the "end" sync to that position
                        if (Bass.ChannelSetSync(channel, SyncFlags.Position, cueOutPos - fadeOutLength, m_FadeOutSync, new IntPtr(file.Effects.FadeOutTime)) == 0)
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                            return 0;
                        }
                    }
                    else
                    {
                        if (Bass.ChannelSetSync(channel, SyncFlags.Position, totalLength - fadeOutLength, m_FadeOutSync, new IntPtr(file.Effects.FadeOutTime)) == 0)
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                            return 0;
                        }
                    }
                    if (loop)
                    {
                        // If CueOut is active ...
                        if (file.Effects.CueOut.Active)
                        {
                            // Convert the CueOut position (seconds) into a byte offset
                            long cueOutPos = Bass.ChannelSeconds2Bytes(channel, file.Effects.CueOut.Position);
                            // Set the "end" sync to that position
                            if (Bass.ChannelSetSync(channel, SyncFlags.Position, cueOutPos, m_LoopSync, new IntPtr(file.Id)) == 0)
                            {
                                ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                                return 0;
                            }
                        }
                        else
                        {
                            if (Bass.ChannelSetSync(channel, SyncFlags.Position, totalLength, m_LoopSync, new IntPtr(file.Id)) == 0)
                            {
                                ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                                return 0;
                            }
                        }
                    }
                    else
                    {
                        info.CrossFade = file.Effects.CrossFading;
                    }
                }
                if (file.Effects != null && file.Effects.Pitch.Active)
                {
                    float pitchValue = DetermineIntEffectValue(file.Effects.Pitch);
                    if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Pitch, pitchValue))
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                }
                if (file.Effects != null && file.Effects.Tempo.Active)
                {
                    float tempoValue = DetermineIntEffectValue(file.Effects.Tempo);
                    if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Tempo, tempoValue))
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                }
                if (file.Effects != null && file.Effects.Balance.Active && !useMultiSpeakerChannels)
                {
                    SetBalanceEffect(channel, file.Id, file.Effects.Balance);
                }
                if (file.Effects != null && file.Effects.VolumeDB.Active)
                {
                    float volumeDB = DetermineIntEffectValue(file.Effects.VolumeDB);
                    float linear = (float)Math.Pow(10d, volumeDB / 20);
                    int volFx = Bass.ChannelSetFX(channel, EffectType.Volume, 1);
                    if (volFx == 0)
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                    // BASS's own volume effect (replaces the BFX_VOLUME effect of bass_fx): constant gain.
                    VolumeParameters fxVol = new VolumeParameters() { fTarget = linear, fCurrent = linear, fTime = 0 };
                    if (!Bass.FXSetParameters(volFx, fxVol))
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                    if (info.LinkedChannels != null) foreach (int splitStream2 in info.LinkedChannels)
                        {
                            int volFx2 = splitStream2 != 0 ? Bass.ChannelSetFX(splitStream2, EffectType.Volume, 1) : 0;
                            if (splitStream2 != 0 && volFx2 == 0)
                            {
                                ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                                return 0;
                            }
                            if (volFx2 != 0 && !Bass.FXSetParameters(volFx2, fxVol))
                            {
                                ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                                return 0;
                            }
                        }
                }
                if (file.Effects != null && file.Effects.Reverb.Active)
                {
                    int reverbFx = Bass.ChannelSetFX(channel, EffectType.Freeverb, 1);
                    if (reverbFx == 0)
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                    ReverbParameters fxReverb = CreateReverbParameters(file.Effects.Reverb.Level, file.Effects.Reverb.Delay);
                    if (!Bass.FXSetParameters(reverbFx, fxReverb))
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                        return 0;
                    }
                    if (info.LinkedChannels != null) foreach (int splitStream2 in info.LinkedChannels)
                    {
                        int reverbFx2 = splitStream2 != 0 ? Bass.ChannelSetFX(splitStream2, EffectType.Freeverb, 1) : 0;
                        if (splitStream2 != 0 && reverbFx2 == 0)
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                            return 0;
                        }
                        if (reverbFx2 != 0 && !Bass.FXSetParameters(reverbFx2, fxReverb))
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetEffectError);
                            return 0;
                        }
                    }
                }
                if (loop)
                {
                    Bass.ChannelFlags(channel, BassFlags.Loop, BassFlags.Loop);
                }
                lock (m_Mutex)
                {
                    m_Loops[file.Id] = file;
                    if (file.Effects != null && file.Effects.CueOut.Active)
                    {
                        m_CueOutRepeats[channel] = loop;
                    }
                }

                if (file.Effects.CueIn.Active)
                {
                    Bass.ChannelSetPosition(channel, Bass.ChannelSeconds2Bytes(channel, file.Effects.CueIn.Position), PositionFlags.Bytes);
                }

                if (isStreaming)
                {
                    result = BassStreamer.Instance.AddChannel(channel);
                }
                else
                {
                    result = Bass.ChannelPlay(channel, false);
                }
                if (!result)
                {
                    ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                    Bass.StreamFree(channel);
#if ANDROID
					if (gcHandle.IsAllocated)
                      gcHandle.Free();
#endif
                    return 0;
                }
                lock (m_Mutex)
                {
                    m_RunningFiles[channel] = info;
#if ANDROID
					if (gcHandle.IsAllocated)
                      m_GCHandles[channel] = gcHandle;
#endif
                }
                return channel;
            }
            else
            {
                ErrorHandling.BassErrorOccurred(file.Id, StringResources.FilePlayingError);
                return 0;
            }
        }

        public void StopFile(int handle)
        {
            StopFile(handle, false, 0, false);
        }

        public void StopFile(int handle, bool fadeOut, int fadeOutTime, bool isCrossFade)
        {
            if (!fadeOut || fadeOutTime == 0)
            {
                Bass.ChannelStop(handle); // no error handling, unimportant
                FileFinished(handle, true);
            }
            else
            {
                long pos = Bass.ChannelGetPosition(handle, PositionFlags.Bytes);
                long length = Bass.ChannelGetLength(handle);
                long remaining = length - pos;
                long fadeOutLength = Bass.ChannelSeconds2Bytes(handle, 0.001 * fadeOutTime);
                if (fadeOutLength == -1)
                {
                    // on error, just stop the file
                    Bass.ChannelStop(handle);
                    FileFinished(handle, true);
                    return;
                }
                if (pos == -1 || length == -1 || remaining <= 0)
                {
                    // web radio doesn't have a length
                    remaining = fadeOutLength;
                }
                if (fadeOutLength > remaining)
                {
                    fadeOutLength = remaining;
                }
                // if (Bass.ChannelSetSync(handle, SyncFlags.Position, pos + fadeOutLength, m_StopSync, new IntPtr(0)) == 0)
                if (Bass.ChannelSetSync(handle, SyncFlags.Slided | SyncFlags.Onetime, 0, m_StopSync, new IntPtr(handle)) == 0)
                {
                    // on error, just stop the file
                    Bass.ChannelStop(handle);
                    FileFinished(handle, true);
                    return;
                }
                FadeOut(handle, fadeOutTime);
                if (isCrossFade)
                {
                    // call finished immediately to start the next file
                    FileFinished(handle, false);
                }
            }
        }

        private static int GetSpeakerCount()
        {
            BassInfo info;
            return Bass.GetInfo(out info) ? info.SpeakerCount : 2;
        }

        /// <summary>
        /// The BFX_REVERB effect of older bass_fx versions no longer exists; its successor
        /// Freeverb is used instead. The level (linear) becomes the wet mix, the delay
        /// (1200 to 10000 ms in the editor) the room size.
        /// </summary>
        /// <summary>
        /// Freeverb parameters for the reverb effect. levelDb (-50..+50) is the level of the
        /// reverb relative to the original signal: for negative values the wet signal is
        /// lowered, for positive values the dry signal, so the output never gets louder
        /// than the original (Freeverb's mix levels are linear factors; large ones clip).
        /// </summary>
        // Freeverb room size and the reverb time (decay by 60 dB) it gives, measured with bass_fx 2.4.12
        private static readonly float[] s_ReverbRoomSizes = { 0.3f, 0.5f, 0.6f, 0.7f, 0.8f, 0.85f, 0.9f, 0.95f, 1.0f };
        private static readonly float[] s_ReverbTimesMs = { 1000f, 1400f, 1700f, 2000f, 2900f, 3500f, 4200f, 6300f, 10100f };

        /// <summary>
        /// Maps the project's reverb settings (from bass_fx's old reverb effect: level in dB,
        /// 'delay' = reverb time in ms) onto Freeverb.
        /// </summary>
        private static ReverbParameters CreateReverbParameters(int levelDb, int delay)
        {
            float relative = (float)Math.Pow(10d, Math.Clamp(levelDb, -50, 50) / 20.0);
            // at 0 dB the reverb starts about 4 dB below the music; 3 is Freeverb's maximum
            float wet = Math.Min(2.0f * relative, 3.0f);
            float dry = relative > 1.0f ? 1.0f / relative : 1.0f;
            float time = Math.Clamp((float)delay, s_ReverbTimesMs[0], s_ReverbTimesMs[s_ReverbTimesMs.Length - 1]);
            float roomSize = s_ReverbRoomSizes[s_ReverbRoomSizes.Length - 1];
            for (int i = 1; i < s_ReverbTimesMs.Length; ++i)
            {
                if (time <= s_ReverbTimesMs[i])
                {
                    float f = (time - s_ReverbTimesMs[i - 1]) / (s_ReverbTimesMs[i] - s_ReverbTimesMs[i - 1]);
                    roomSize = s_ReverbRoomSizes[i - 1] + f * (s_ReverbRoomSizes[i] - s_ReverbRoomSizes[i - 1]);
                    break;
                }
            }
            // long reverbs raise the peaks; compensate so that the music doesn't clip
            float gain = 1.0f / (1.0f + 0.25f * wet * (roomSize - s_ReverbRoomSizes[0]) / (1.0f - s_ReverbRoomSizes[0]));
            return new ReverbParameters() { fDryMix = dry * gain, fWetMix = wet * gain, fRoomSize = roomSize, fDamp = 0.5f, fWidth = 1.0f };
        }

        private static float DetermineVolume(Data.IEffects effects, float baseVolume, out float specificVolume)
        {
            if (!effects.HasRandomVolume)
            {
                specificVolume = effects.Volume / 100.0f;
            }
            else
            {
                specificVolume = (float)(0.01 * ((PlayingModule.Randomizer.NextDouble() * (effects.MaxRandomVolume - effects.MinRandomVolume) + effects.MinRandomVolume)));
            }
            return baseVolume * specificVolume;
        }

        private static float DetermineIntEffectValue(Data.IIntEffect effect)
        {
            if (!effect.Random)
            {
                return effect.FixValue;
            }
            else
            {
                return (float)(PlayingModule.Randomizer.NextDouble() * (effect.MaxRandomValue - effect.MinRandomValue) + effect.MinRandomValue);
            }
        }

        private static BassFlags GetSpeakerFlag(ISoundFile file)
        {
            if (file.Effects == null || !file.Effects.SpeakerAssignment.Active)
                return BassFlags.Default;
            Data.SpeakerAssignment assignment = file.Effects.SpeakerAssignment.Assignment;
            int speakers = GetSpeakerCount();
            while (true)
            {
                if (file.Effects.SpeakerAssignment.Random)
                {
                    assignment = (Data.SpeakerAssignment)(PlayingModule.Randomizer.Next(1, speakers + 1));
                }
                BassFlags flag = BassFlags.Default;
                int neededNrOfSpeakers = 2;
                switch (assignment)
                {
                    case Data.SpeakerAssignment.LeftFront:
                        flag = BassFlags.SpeakerFrontLeft;
                        break;
                    case Data.SpeakerAssignment.RightFront:
                        flag = BassFlags.SpeakerFrontRight;
                        break;
                    case Data.SpeakerAssignment.LeftBack:
                        flag = BassFlags.SpeakerRearLeft;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.RightBack:
                        flag = BassFlags.SpeakerRearRight;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.Center:
                        flag = BassFlags.SpeakerCenter;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.LeftCenterBack:
                        flag = BassFlags.SpeakerRearCenterLeft;
                        neededNrOfSpeakers = 7;
                        break;
                    case Data.SpeakerAssignment.RightCenterBack:
                        flag = BassFlags.SpeakerRearCenterRight;
                        neededNrOfSpeakers = 7;
                        break;
                    case Data.SpeakerAssignment.Subwoofer:
                        flag = BassFlags.SpeakerLFE;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.BothFronts:
                        flag = BassFlags.SpeakerFront;
                        break;
                    case Data.SpeakerAssignment.BothRears:
                        flag = BassFlags.SpeakerRear;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.BothCenterRears:
                        flag = BassFlags.SpeakerRearCenter;
                        neededNrOfSpeakers = 7;
                        break;
                    case Data.SpeakerAssignment.CenterAndSubwoofer:
                        flag = BassFlags.SpeakerCenterLFE;
                        neededNrOfSpeakers = 5;
                        break;
                    case Data.SpeakerAssignment.AllSpeakers:
                        flag = BassFlags.Default;
                        break;
                    default:
                        break;
                }
                if (flag == BassFlags.Default)
                    return BassFlags.Default;
                if (neededNrOfSpeakers > speakers)
                {
                    if (file.Effects.SpeakerAssignment.Random)
                    {
                        // just choose another speaker
                        continue;
                    }
                    else
                    {
                        ErrorHandling.BassErrorOccurred(file.Id, StringResources.SpeakerNotAvailable);
                        return BassFlags.Default;
                    }
                }
                else
                {
                    return flag;
                }
            }
        }

        private bool SetBalanceEffect(int channel, int id, Data.IBalanceEffect effect)
        {
            if (!effect.IsPanning)
            {
                float balanceValue = DetermineIntEffectValue(effect);
                // balance is stored as [-10..10], but must be set as [-1..1]
                if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Pan, balanceValue / 10.0f))
                {
                    ErrorHandling.BassErrorOccurred(id, StringResources.SetEffectError);
                    return false;
                }
                return true;
            }
            else
            {
                long totalLength = Bass.ChannelGetLength(channel);
                if (totalLength == -1)
                {
                    ErrorHandling.BassErrorOccurred(id, StringResources.SetEffectError);
                    return false;
                }
                double totalLengthSeconds = Bass.ChannelBytes2Seconds(channel, totalLength);
                if (totalLengthSeconds < 0)
                {
                    ErrorHandling.BassErrorOccurred(id, StringResources.SetEffectError);
                    return false;
                }
                // first set to start value
                // balance is stored as [-10..10], but must be set as [-1..1]
                if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Pan, effect.PanningStart / 10.0f))
                {
                    ErrorHandling.BassErrorOccurred(id, StringResources.SetEffectError);
                    return false;
                }
                // now slide over all time to end value
                if (!Bass.ChannelSlideAttribute(channel, ChannelAttribute.Pan, effect.PanningEnd / 10.0f, (int)(totalLengthSeconds * 1000), false))
                {
                    ErrorHandling.BassErrorOccurred(id, StringResources.SetEffectError);
                    return false;
                }
                return true;
            }
        }

        public void SetVolume(int handle, int volume)
        {
            if (volume < 0 || volume > 100)
                throw new ArgumentException("Invalid volume!");
            bool error = false;
            lock (m_Mutex)
            {
                var info = m_RunningFiles.ContainsKey(handle) ? m_RunningFiles[handle] : null;
                float specificVolume = info != null ? info.Volume : 0.01f;
                specificVolume *= volume * 0.01f;
                if (!Bass.ChannelSetAttribute(handle, ChannelAttribute.Volume, specificVolume))
                {
                    error = true;
                }
                if (info != null && info.LinkedChannels != null) foreach (int secondChannel in info.LinkedChannels)
                        if (secondChannel != 0 && !Bass.ChannelSetAttribute(secondChannel, ChannelAttribute.Volume, specificVolume))
                        {
                            error = true;
                        }
            }
            if (error)
            {
                ErrorHandling.BassErrorOccurred(-1, StringResources.SetVolumeError);
            }
        }

        public void SetRepeatFile(int handle, bool repeat)
        {
            lock (m_Mutex)
            {
                if (!m_NotLoops.ContainsKey(handle))
                    return; // file is looped anyway

                if (m_CueOutRepeats.ContainsKey(handle))
                {
                    m_CueOutRepeats[handle] = repeat;
                    return;
                }

                if (repeat)
                {
                    Bass.ChannelFlags(handle, BassFlags.Loop, BassFlags.Loop);
                    Bass.ChannelRemoveSync(handle, m_NotLoops[handle]);
                }
                else
                {
                    Bass.ChannelFlags(handle, BassFlags.Default, BassFlags.Loop);
                    int sync = Bass.ChannelSetSync(handle, SyncFlags.End, 0, m_EndSync, IntPtr.Zero);
                    m_NotLoops[handle] = sync;
                }
            }
        }

        private System.Collections.Generic.Dictionary<int, ISoundFile> m_Loops = new Dictionary<int, ISoundFile>();
        private System.Collections.Generic.Dictionary<int, int> m_NotLoops = new Dictionary<int, int>(); // channel to sync
        private System.Collections.Generic.Dictionary<int, bool> m_CueOutRepeats = new Dictionary<int, bool>(); // channel to repeat

        private bool SetStartVolume(ISoundFile file, int fadeInTime, int channel, RunningFileInfo info)
        {
            float volume = file.Volume / 100.0f;
            float specificVolume = 1.0f;
            if (file.Effects != null)
            {
                volume = DetermineVolume(file.Effects, volume, out specificVolume);
            }
            info.Volume = specificVolume;
            if ((file.Effects != null && file.Effects.FadeInTime != 0) || fadeInTime > 0)
            {

                if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Volume, 0.0f))
                {
                    ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                    return false;
                }
                if (info.LinkedChannels != null) foreach (int secondChannel in info.LinkedChannels)
                        if (secondChannel != 0 && !Bass.ChannelSetAttribute(secondChannel, ChannelAttribute.Volume, 0.0f))
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                            return false;
                        }
                int maxFadeInTime = file.Effects != null ? Math.Max(file.Effects.FadeInTime, fadeInTime) : fadeInTime;
                if (!Bass.ChannelSlideAttribute(channel, ChannelAttribute.Volume, volume, maxFadeInTime, false))
                {
                    ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                    return false;
                }
                if (info.LinkedChannels != null) foreach (int secondChannel in info.LinkedChannels)
                        if (secondChannel != 0 && !Bass.ChannelSlideAttribute(secondChannel, ChannelAttribute.Volume, volume, maxFadeInTime, false))
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                            return false;
                        }
            }
            else
            {
                if (!Bass.ChannelSetAttribute(channel, ChannelAttribute.Volume, volume))
                {
                    ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                    return false;
                }
                if (info.LinkedChannels != null) foreach (int secondChannel in info.LinkedChannels)
                        if (secondChannel != 0 && !Bass.ChannelSetAttribute(secondChannel, ChannelAttribute.Volume, volume))
                        {
                            ErrorHandling.BassErrorOccurred(file.Id, StringResources.SetVolumeError);
                            return false;
                        }
            }
            return true;
        }

        public FilePlayer()
        {
            m_EndSync = new SyncProcedure(EndSync);
            m_CueOutSync = new SyncProcedure(CueOutSync);
            m_FadeOutSync = new SyncProcedure(FadeOutSync);
            m_LoopSync = new SyncProcedure(LoopSync);
            m_StopSync = new SyncProcedure(StopSync);
            m_RunningFiles = new Dictionary<int, RunningFileInfo>();
#if ANDROID
            m_GCHandles = new Dictionary<int, System.Runtime.InteropServices.GCHandle>();
#endif
        }

        public void Dispose()
        {
        }

        private void EndSync(int handle, int channel, int data, IntPtr user)
        {
            lock (m_Mutex)
            {
                if (m_NotLoops.ContainsKey(user.ToInt32()))
                    m_NotLoops.Remove(user.ToInt32());
                if (m_Loops.ContainsKey(user.ToInt32()))
                    m_Loops.Remove(user.ToInt32());
                if (m_CueOutRepeats.ContainsKey(channel))
                    m_CueOutRepeats.Remove(channel);
            }
            FileFinished(channel, true);
        }

        private void CueOutSync(int handle, int channel, int data, IntPtr user)
        {
            bool cueOutRepeat = false;
            lock (m_Mutex)
            {
                cueOutRepeat = m_CueOutRepeats.ContainsKey(channel) && m_CueOutRepeats[channel];
            }
            if (cueOutRepeat)
            {
                LoopSync(handle, channel, data, user);
            }
            else
            {
                Bass.ChannelStop(channel);
                EndSync(handle, channel, data, user);
            }
        }

        private void StopSync(int handle, int channel, int data, IntPtr user)
        {
            if (user.ToInt32() == channel)
            {
                if (data == (int)ChannelAttribute.Volume) // the volume slide has finished
                {
                    float val = 1.0f;
                    if (Bass.ChannelGetAttribute(channel, ChannelAttribute.Volume, out val))
                    {
                        if (val < 0.001)
                        {
                            Bass.ChannelStop(channel);
                            FileFinished(channel, true);
                        }
                    }
                }
            }
        }

        private void FadeOutSync(int handle, int channel, int data, IntPtr user)
        {
            FadeOut(channel, user.ToInt32());
            bool crossFade = false;
            lock (m_Mutex)
            {
                if (m_RunningFiles.ContainsKey(channel))
                {
                    var info = m_RunningFiles[channel];
                    crossFade = info.CrossFade;
                }
            }
            if (crossFade)
            {
                CallEndAction(channel);
            }
        }

        private void LoopSync(int handle, int channel, int data, IntPtr user)
        {
            int id = user.ToInt32();
            ISoundFile file = null;
            RunningFileInfo info = null;
            lock (m_Mutex)
            {
                file = m_Loops[id];
                info = m_RunningFiles.ContainsKey(channel) ? m_RunningFiles[channel] : null;
            }
            if (info != null)
            {
                SetStartVolume(file, 0, channel, info);
            }
            if (file.Effects.CueIn.Active)
            {
                Bass.ChannelSetPosition(channel, Bass.ChannelSeconds2Bytes(channel, file.Effects.CueIn.Position), PositionFlags.Bytes);
            }
        }

        private void FadeOut(int channel, int time)
        {
            Bass.ChannelSlideAttribute(channel, ChannelAttribute.Volume, 0.0f, time, false);
            RunningFileInfo info = null;
            lock (m_Mutex)
            {
                info = m_RunningFiles.ContainsKey(channel) ? m_RunningFiles[channel] : null;
            }
            if (info != null)
            {
                if (info.LinkedChannels != null) foreach (int secondChannel in info.LinkedChannels)
                    {
                        Bass.ChannelSlideAttribute(secondChannel, ChannelAttribute.Volume, 0.0f, time, false);
                    }
            }
        }

        private void CallEndAction(int channel)
        {
            Action endAction = null;
            lock (m_Mutex)
            {
                if (m_RunningFiles.ContainsKey(channel))
                {
                    var info = m_RunningFiles[channel];
                    endAction = info.EndAction;
                    info.EndAction = null; // call only once
                }
            }
            if (endAction != null)
            {
                endAction();
            }
        }

        private void FileFinished(int channel, bool deleteMemory)
        {
            Action endAction = null;
            lock (m_Mutex)
            {
                if (m_RunningFiles.ContainsKey(channel))
                {
                    var info = m_RunningFiles[channel];
                    if (info.EndAction != null)
                    {
                        endAction = info.EndAction;
                    }
                    m_RunningFiles.Remove(channel);
                }
            }

            if (BassStreamer.Instance.IsStreaming)
                BassStreamer.Instance.RemoveChannel(channel);

            if (endAction != null)
            {
                endAction();
            }
#if ANDROID
            if (deleteMemory)
            {
				lock (m_Mutex)
				{
	                if (m_GCHandles.ContainsKey(channel))
	                {
                        m_GCHandles[channel].Free();
	                    m_GCHandles.Remove(channel);
	                }
				}
            }
#endif
        }

        private SyncProcedure m_EndSync;
        private SyncProcedure m_FadeOutSync;
        private SyncProcedure m_LoopSync;
        private SyncProcedure m_StopSync;
        private SyncProcedure m_CueOutSync;

        private class RunningFileInfo
        {
            public Action EndAction { get; set; }
            public float Volume { get; set; }
            public List<int> LinkedChannels { get; set; }
            public bool CrossFade { get; set; }
        }

        private Dictionary<int, RunningFileInfo> m_RunningFiles;
#if ANDROID
        private Dictionary<int, System.Runtime.InteropServices.GCHandle> m_GCHandles { get; set; }
#endif
        private Object m_Mutex = new Int16();

    }
}
