/*
 Copyright (c) 2026  [Joerg Ruedenauer]
 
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

namespace Ares.Tags
{
    /// <summary>
    /// The HTTP API of the tags service (Ares.TagsService), which hosts the global tags
    /// database, and its JSON messages (camelCase). The Editor uploads and downloads tags
    /// through it (Ares.TagsImport/GlobalDB.cs).
    /// </summary>
    public static class TagsServiceApi
    {
        public const String UploadPath = "api/v1/upload";
        public const String DownloadPath = "api/v1/download";
        public const String StatisticsPath = "api/v1/statistics";

        /// <summary>
        /// Most files in one upload or download request; clients send them in chunks.
        /// </summary>
        public const int MaxFilesPerRequest = 100;
    }

    public class TagsUploadRequest
    {
        /// <summary>
        /// Hash of the user id from the Editor's settings (never the id itself).
        /// </summary>
        public String User { get; set; }
        public TagsExportedData<FileIdentification> TagsData { get; set; }
        public bool IncludeLog { get; set; }
    }

    public class TagsUploadResponse
    {
        public String Log { get; set; }
        public int NewFiles { get; set; }
        public int NewTags { get; set; }
    }

    public class TagsDownloadRequest
    {
        public List<FileIdentification> Files { get; set; }
    }

    public class TagsDownloadResponse
    {
        public TagsExportedData<FileIdentification> TagsData { get; set; }
        public int FoundFiles { get; set; }
    }

    /// <summary>
    /// Body of every error response (status 4xx/5xx).
    /// </summary>
    public class TagsServiceError
    {
        public String Error { get; set; }
    }
}
