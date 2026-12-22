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
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Xml;

using System.Threading;
using System.Threading.Tasks;


namespace Ares.TagsImport
{
    public class GlobalDbException : Exception
    {
        public GlobalDbException(String message)
            : base(message)
        {
        }

        public GlobalDbException(Exception inner)
            : base(inner.Message, inner)
        {
        }
    }

    class GlobalDb
    {
        public static String BaseUrl { get { return Settings.Default.GlobalDbUrl; } }
        public static String UploadPath { get { return Settings.Default.UploadPath; } }
        public static String DownloadPath { get { return Settings.Default.DownloadPath; } }

        private static readonly System.Net.Http.HttpClient s_HttpClient = new System.Net.Http.HttpClient() { Timeout = TimeSpan.FromSeconds(20) };

        private static readonly System.Text.Json.JsonSerializerOptions s_JsonOptions =
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Posts a form to the global DB and deserializes the JSON response (replaces RestSharp).
        /// Throws GlobalDbException on network errors or if no data arrives.
        /// </summary>
        public static T PostForm<T>(String path, IDictionary<String, String> parameters, CancellationToken token) where T : class
        {
            String url = BaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
            String json;
            try
            {
                using (var content = new System.Net.Http.FormUrlEncodedContent(parameters))
                using (var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url) { Content = content })
                {
                    request.Headers.Accept.ParseAdd("application/json");
                    using (var response = s_HttpClient.SendAsync(request, token).GetAwaiter().GetResult())
                    {
                        json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        if (!response.IsSuccessStatusCode && String.IsNullOrEmpty(json))
                            throw new GlobalDbException(response.ReasonPhrase ?? response.StatusCode.ToString());
                    }
                }
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                throw new GlobalDbException(ex);
            }
            catch (TaskCanceledException ex)
            {
                token.ThrowIfCancellationRequested();
                throw new GlobalDbException(ex); // timeout
            }
            T data = null;
            try
            {
                data = String.IsNullOrEmpty(json) ? null : System.Text.Json.JsonSerializer.Deserialize<T>(json, s_JsonOptions);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new GlobalDbException(ex);
            }
            if (data == null)
            {
                throw new GlobalDbException("No data received");
            }
            return data;
        }
    }

    public class GlobalDbUpload
    {
        private Ares.ModelInfo.IProgressMonitor m_Monitor;
        private CancellationToken m_Token;

        public static Task<String> UploadTagsAsync(Ares.ModelInfo.IProgressMonitor monitor, IList<String> files, String user, bool includeLog, CancellationToken cancellationToken)
        {
            GlobalDbUpload instance = new GlobalDbUpload(monitor, cancellationToken);
            return Task.Factory.StartNew(() =>
                {
                    return instance.DoUploadTags(files, user, includeLog);
                });
        }

        private GlobalDbUpload(Ares.ModelInfo.IProgressMonitor monitor, CancellationToken token)
        {
            m_Monitor = monitor;
            m_Token = token;
        }

        private static String ObfuscateUser(String user)
        {
            byte[] hashBytes = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(user));
            return Convert.ToBase64String(hashBytes);
        }

        private String DoUploadTags(IList<String> files, String user, bool includeLog)
        {
            m_Monitor.SetIndeterminate(StringResources.UploadingTags);


            // upload in chunks; otherwise request size gets too large
            const int MAX_FILES_PER_REQUEST = 50;
            int nrOfRequests = (files.Count + MAX_FILES_PER_REQUEST - 1) / MAX_FILES_PER_REQUEST;
            StringBuilder logBuilder = new StringBuilder();
            for (int i = 0; i < nrOfRequests; ++i)
            {
                List<String> filesInRequest = new List<string>();
                for (int j = i * MAX_FILES_PER_REQUEST; j < (i+1)*MAX_FILES_PER_REQUEST; ++j)
                {
                    if (j >= files.Count)
                        break;
                    filesInRequest.Add(files[j]);
                }
                var exportedData = Ares.Tags.TagsModule.GetTagsDB().FilesInterface.ExportDatabaseForGlobalDB(filesInRequest);

                var parameters = new Dictionary<String, String>();
                String serializedTagsData = ServiceStack.Text.TypeSerializer.SerializeToString<Ares.Tags.TagsExportedData<Ares.Tags.FileIdentification>>(exportedData);
                parameters["TagsData"] = serializedTagsData;
                parameters["User"] = ObfuscateUser(user);
                parameters["IncludeLog"] = includeLog.ToString();
                if (Settings.Default.UseTestDB)
                {
                    parameters["Test"] = true.ToString();
                }
                var response = GlobalDb.PostForm<UploadResponse>(GlobalDb.UploadPath, parameters, m_Token);

                m_Token.ThrowIfCancellationRequested();
                if (response.Status != 0)
                {
                    throw new GlobalDbException(response.ErrorMessage);
                }
                if (i > 0)
                {
                    logBuilder.AppendLine("---------------------------------------------------------");
                }
                logBuilder.Append(response.Log);
            }
            return logBuilder.ToString();
        }
    }

    public class GlobalDbDownload
    {
        private Ares.ModelInfo.IProgressMonitor m_Monitor;
        private CancellationToken m_Token;

        public class DownloadResult
        {
            public String Result { get; set; }
            public int NrOfFoundFiles { get; set; }
        }

        public static Task<DownloadResult> DownloadTagsAsync(Ares.ModelInfo.IProgressMonitor monitor, IList<String> files, bool includeLog, CancellationToken cancellationToken)
        {
            GlobalDbDownload instance = new GlobalDbDownload(monitor, cancellationToken);
            return Task.Factory.StartNew(() =>
                {
                    int nrOfFoundFiles = 0;
                    String res = instance.DoDownloadTags(files, out nrOfFoundFiles, includeLog);
                    return new DownloadResult { Result = res, NrOfFoundFiles = nrOfFoundFiles };
                });
        }

        private GlobalDbDownload(Ares.ModelInfo.IProgressMonitor monitor, CancellationToken token)
        {
            m_Monitor = monitor;
            m_Token = token;
        }

        private String DoDownloadTags(IList<String> files, out int nrOfFoundFiles, bool includeLog)
        {

            nrOfFoundFiles = 0;
            m_Monitor.SetIndeterminate(StringResources.QueryingGlobalDB);
            IList<Ares.Tags.FileIdentification> ids = Ares.Tags.TagsModule.GetTagsDB().ReadInterface.GetIdentificationForFiles(files);
            List<Ares.Tags.FileIdentification> usableIds = new List<Tags.FileIdentification>();
            foreach (var id in ids)
            {
                if (!String.IsNullOrEmpty(id.AcoustId))
                    usableIds.Add(id);
                else if (!String.IsNullOrEmpty(id.Artist) && !String.IsNullOrEmpty(id.Title))
                    usableIds.Add(id);
            }
            // download in chunks; otherwise request size gets too large
            const int MAX_FILES_PER_REQUEST = 50;
            int nrOfRequests = (usableIds.Count + MAX_FILES_PER_REQUEST - 1) / MAX_FILES_PER_REQUEST;
            StringBuilder logBuilder = new StringBuilder();
            for (int i = 0; i < nrOfRequests; ++i)
            {
                m_Monitor.SetIndeterminate(StringResources.QueryingGlobalDB);
                List<Ares.Tags.FileIdentification> idsInRequest = new List<Tags.FileIdentification>();
                for (int j =  i * MAX_FILES_PER_REQUEST; j < (i+1)* MAX_FILES_PER_REQUEST; ++j)
                {
                    if (j >= usableIds.Count)
                        break;
                    idsInRequest.Add(usableIds[j]);
                }
                var parameters = new Dictionary<String, String>();
                String serializedFileIds = ServiceStack.Text.TypeSerializer.SerializeToString<List<Ares.Tags.FileIdentification>>(idsInRequest);
                parameters["FileIdentification"] = serializedFileIds;
                if (Settings.Default.UseTestDB)
                {
                    parameters["Test"] = true.ToString();
                }
                var response = GlobalDb.PostForm<DownloadResponse>(GlobalDb.DownloadPath, parameters, m_Token);
                m_Token.ThrowIfCancellationRequested();
                if (response.Status != 0)
                {
                    throw new GlobalDbException(response.ErrorMessage);
                }
                if (response.TagsData == null)
                {
                    throw new GlobalDbException("No data received");
                }

                nrOfFoundFiles += response.NrOfFoundFiles;
                m_Monitor.SetIndeterminate(StringResources.AddingTags);
                using (System.IO.StringWriter writer = new System.IO.StringWriter())
                {
                    Ares.Tags.TagsModule.GetTagsDB().FilesInterface.ImportDataFromGlobalDB(response.TagsData, files, writer);
                    if (includeLog)
                    {
                        if (i > 0)
                        {
                            logBuilder.AppendLine("-------------------------------------------------------");
                        }
                        logBuilder.Append(writer.ToString());
                    }
                }
            }
            return logBuilder.ToString();
        }
    }

    class UploadResponse
    {
        public String ErrorMessage { get; set; }
        public int Status { get; set; }
        public String Log { get; set; }
    }

    class DownloadResponse
    {
        public int Status { get; set; }
        public String ErrorMessage { get; set; }
        public Ares.Tags.TagsExportedData<Ares.Tags.FileIdentification> TagsData { get; set; }
        public int NrOfFoundFiles { get; set; }
    }


}