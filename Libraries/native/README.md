# Native libraries

Native libraries, one folder per .NET runtime identifier: the BASS audio libraries from [un4seen.com](https://www.un4seen.com/) and, for Windows, Chromaprint.
`Directory.Build.targets` copies the folder that matches the build's runtime identifier into the output of every executable that uses audio.

Downloaded 2026-12-22:

| Library | Version | Purpose |
|---|---|---|
| bass | 2.4.18 | Core playback |
| bass_fx | 2.4.x | Tempo, pitch, reverb |
| bassmix | 2.4.13 | Mixer (streaming output) |
| bassenc | 2.4.17 | Encoder framework, Icecast/Shoutcast casting |
| bassenc_ogg | 2.4.3 | Ogg Vorbis encoder (streaming) |
| bassenc_mp3 | 2.4.x | MP3 encoder (streaming) |
| bassenc_opus | 2.4.4 | Opus encoder (streaming) |
| bassflac | 2.4.6 | FLAC playback plugin |
| bassopus | 2.4.3 | Opus playback plugin |
| bass_aac | 2.4.7 | AAC/MP4 playback plugin (GPL, includes FAAD2) |

BASS is free for non-commercial use; see the licence in the BASS packages from un4seen.com.

## Chromaprint

`win-x64/chromaprint.dll` is [Chromaprint](https://acoustid.org/chromaprint) 1.6.2 (audio fingerprinting for the Editor's tag import), built 2026-12-22 with `build_chromaprint.sh` from the release sources. The Chromaprint releases only contain the `fpcalc` tool, not the library. The build uses the bundled Kiss FFT instead of FFmpeg and links the C++ runtime statically, so the DLL needs no other DLLs. Licences: `ChromaprintLicence.txt` in the repository root.

On Linux, Ares uses the distribution's library (`libchromaprint.so.1`, package `libchromaprint1`); no copy is kept here.

## Updating BASS

To update: download `<name>24.zip` (Windows, use the `x64` folder) and `<name>24-linux.zip` (folders `x86_64`, `aarch64`, `armhf`) from un4seen.com and replace the files here.
