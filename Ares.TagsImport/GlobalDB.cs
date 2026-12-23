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

    /// <summary>
    /// Client of the tags service (Ares.TagsService), which hosts the global tags
    /// database (formerly rpgmusictags.org). The settings choose the production or
    /// the test service, or another address (e.g. a service running locally).
    /// </summary>
    public static class GlobalDb
    {
        // The default domains of the App Service apps ares-tags and ares-tags-test; they stay
        // as long as the apps exist (see Ares.TagsService/README.md). Don't recreate the apps.
        public const String ProductionUrl = "https://ares-tags-gudrbca2adhudehm.swedencentral-01.azurewebsites.net/";
        public const String TestUrl = "https://ares-tags-test-fechardthugva2fk.swedencentral-01.azurewebsites.net/";

        public static String BaseUrl
        {
            get
            {
                var settings = Ares.Settings.Settings.Instance;
                switch (settings.OnlineDBTarget)
                {
                    case 1:
                        return TestUrl;
                    case 2:
                        if (String.IsNullOrWhiteSpace(settings.OnlineDBCustomUrl))
                            throw new GlobalDbException(StringResources.NoOnlineDbUrl);
                        return settings.OnlineDBCustomUrl.Trim();
                    default:
                        return ProductionUrl;
                }
            }
        }

        // An Azure SQL serverless database needs up to a minute to resume after a pause.
        private static readonly System.Net.Http.HttpClient s_HttpClient = CreateHttpClient();

        private static System.Net.Http.HttpClient CreateHttpClient()
        {
            var client = new System.Net.Http.HttpClient() { Timeout = TimeSpan.FromSeconds(150) };
            String version = typeof(GlobalDb).Assembly.GetName().Version?.ToString(3) ?? "0";
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Ares/" + version);
            return client;
        }

        private static readonly System.Text.Json.JsonSerializerOptions s_JsonOptions =
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);

        /// <summary>
        /// Posts a request as JSON to the tags service and deserializes its JSON response.
        /// Throws GlobalDbException on network errors, error responses or if no data arrives.
        /// </summary>
        public static TResponse Post<TRequest, TResponse>(String path, TRequest request, CancellationToken token) where TResponse : class
        {
            String url = BaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
            String json;
            try
            {
                using (var content = System.Net.Http.Json.JsonContent.Create(request, options: s_JsonOptions))
                using (var message = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url) { Content = content })
                {
                    message.Headers.Accept.ParseAdd("application/json");
                    using (var response = s_HttpClient.SendAsync(message, token).GetAwaiter().GetResult())
                    {
                        json = response.Content.ReadAsStringAsync(token).GetAwaiter().GetResult();
                        if (!response.IsSuccessStatusCode)
                        {
                            String error = null;
                            try
                            {
                                error = String.IsNullOrEmpty(json) ? null : System.Text.Json.JsonSerializer.Deserialize<Ares.Tags.TagsServiceError>(json, s_JsonOptions)?.Error;
                            }
                            catch (System.Text.Json.JsonException)
                            {
                            }
                            throw new GlobalDbException(String.Format(StringResources.OnlineDbError, (int)response.StatusCode,
                                error ?? response.ReasonPhrase ?? response.StatusCode.ToString()));
                        }
                    }
                }
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                throw new GlobalDbException(ex);
            }
            catch (UriFormatException ex)
            {
                throw new GlobalDbException(ex);
            }
            catch (TaskCanceledException ex)
            {
                token.ThrowIfCancellationRequested();
                throw new GlobalDbException(ex); // timeout
            }
            TResponse data = null;
            try
            {
                data = String.IsNullOrEmpty(json) ? null : System.Text.Json.JsonSerializer.Deserialize<TResponse>(json, s_JsonOptions);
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
            const int MAX_FILES_PER_REQUEST = 50; // the service takes up to TagsServiceApi.MaxFilesPerRequest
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

                var request = new Ares.Tags.TagsUploadRequest { TagsData = exportedData, User = ObfuscateUser(user), IncludeLog = includeLog };
                var response = GlobalDb.Post<Ares.Tags.TagsUploadRequest, Ares.Tags.TagsUploadResponse>(Ares.Tags.TagsServiceApi.UploadPath, request, m_Token);

                m_Token.ThrowIfCancellationRequested();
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
                var request = new Ares.Tags.TagsDownloadRequest { Files = idsInRequest };
                var response = GlobalDb.Post<Ares.Tags.TagsDownloadRequest, Ares.Tags.TagsDownloadResponse>(Ares.Tags.TagsServiceApi.DownloadPath, request, m_Token);
                m_Token.ThrowIfCancellationRequested();
                if (response.TagsData == null)
                {
                    throw new GlobalDbException("No data received");
                }

                nrOfFoundFiles += response.FoundFiles;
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
}
