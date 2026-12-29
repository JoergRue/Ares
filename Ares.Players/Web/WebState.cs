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

namespace Ares.Players.Web
{
    // The state the web API reports (see WebApi.md). Serialized as camelCase JSON, enums as strings.

    public sealed class PlayerState
    {
        public PlayerInfo Player { get; set; }
        public ProjectInfo Project { get; set; }
        public List<ModeInfo> Modes { get; set; } = new List<ModeInfo>();
        public String ActiveMode { get; set; }
        public List<int> ActiveElements { get; set; } = new List<int>();
        public MusicState Music { get; set; }
        public MusicListState MusicList { get; set; }
        public VolumeState Volume { get; set; } = new VolumeState();
        public bool Repeat { get; set; }
        public List<TagCategoryInfo> TagCategories { get; set; } = new List<TagCategoryInfo>();
        public TagState Tags { get; set; } = new TagState();
        public bool MusicOnAllSpeakers { get; set; }
        public FadingState PreviousNextFading { get; set; } = new FadingState();
        public ImportProgressState ImportProgress { get; set; }
        /// <summary>Whether GET /api/audio streams the player's output (setting WebAudioStream)</summary>
        public bool AudioStream { get; set; }
    }


    public sealed class PlayerInfo
    {
        public String Name { get; set; }
        public String Version { get; set; }
    }

    public sealed class ProjectInfo
    {
        public String Title { get; set; }
        public String FileName { get; set; }
    }

    public sealed class ModeInfo
    {
        public String Title { get; set; }
        public int? Key { get; set; }
        public String KeyName { get; set; }
        public List<ElementInfo> Elements { get; set; } = new List<ElementInfo>();
    }

    public sealed class ElementInfo
    {
        public int Id { get; set; }
        public String Title { get; set; }
        public int? Key { get; set; }
        public String KeyName { get; set; }
    }

    public sealed class MusicState
    {
        public int? Id { get; set; }
        public String Title { get; set; }
        public String LongTitle { get; set; }
    }

    public sealed class MusicListState
    {
        public int Id { get; set; }
        public List<TitleInfo> Titles { get; set; } = new List<TitleInfo>();
    }

    public sealed class TitleInfo
    {
        public int Id { get; set; }
        public String Title { get; set; }
    }

    public sealed class VolumeState
    {
        public int Overall { get; set; }
        public int Music { get; set; }
        public int Sounds { get; set; }
    }

    public sealed class TagCategoryInfo
    {
        public int Id { get; set; }
        public String Name { get; set; }
        public List<TagInfo> Tags { get; set; } = new List<TagInfo>();
    }

    public sealed class TagInfo
    {
        public int Id { get; set; }
        public String Name { get; set; }
    }

    public enum TagCombination
    {
        Any,
        OneOfEachCategory,
        All
    }

    public sealed class TagState
    {
        public List<int> Active { get; set; } = new List<int>();
        public TagCombination Combination { get; set; }
        public int FadeTime { get; set; }
        public bool FadeOnlyOnChange { get; set; }
    }

    public enum FadingMode
    {
        None,
        Fade,
        CrossFade
    }

    public sealed class FadingState
    {
        public FadingMode Mode { get; set; }
        public int Time { get; set; }
    }

    public sealed class ImportProgressState
    {
        public int Percent { get; set; }
        public String Info { get; set; }
    }

    public sealed class MessageEvent
    {
        public String Type { get; set; }
        public String Text { get; set; }
    }

    // Request bodies

    public sealed class ValueRequest<T>
    {
        public T Value { get; set; }
    }

    public sealed class TagFadingRequest
    {
        public int Time { get; set; }
        public bool OnlyOnChange { get; set; }
    }

    public sealed class FadingRequest
    {
        public FadingMode Mode { get; set; }
        public int Time { get; set; }
    }

    public sealed class ProjectList
    {
        public List<String> Files { get; set; } = new List<String>();
    }
}
