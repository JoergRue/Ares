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
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.RateLimiting;
using Ares.Tags;
using Ares.TagsService;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateSlimBuilder(args);

// A request carries the tags of at most MaxFilesPerRequest files (a few kB each).
long maxBodySize = builder.Configuration.GetValue("TagsService:MaxRequestBytes", 4L * 1024 * 1024);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxBodySize);

builder.Services.AddSingleton<TagsDatabase>();

// No accounts (as with rpgmusictags.org); a limit per client address keeps abuse in check.
// Behind Azure App Service's front ends the client address comes from X-Forwarded-For:
// set ASPNETCORE_FORWARDEDHEADERS_ENABLED=true there.
int requestsPerMinute = builder.Configuration.GetValue("TagsService:RequestsPerMinute", 60);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, String>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? String.Empty,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = requestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
var logger = app.Logger;
var database = app.Services.GetRequiredService<TagsDatabase>();
logger.LogInformation("Tags database: {Database}", database.Description);

// Ares.TagsService --import-sqlite <file>: copy an existing global database into the
// configured (empty) SQL Server database, then exit
int importIndex = Array.IndexOf(args, "--import-sqlite");
if (importIndex >= 0)
{
    if (importIndex + 1 >= args.Length)
    {
        logger.LogError("--import-sqlite needs the file of the SQLite database");
        return 1;
    }
    try
    {
        database.ImportSqliteDatabase(args[importIndex + 1], Console.Out);
        logger.LogInformation("Imported {File}", args[importIndex + 1]);
        return 0;
    }
    catch (Exception ex) when (ex is TagsDbException || ex is InvalidOperationException)
    {
        logger.LogError(ex, "Import failed");
        return 1;
    }
}

app.UseRateLimiter();

String version = typeof(TagsDatabase).Assembly.GetName().Version?.ToString(3) ?? "?";

app.MapGet("/", () => Results.Text("Ares tags service " + version + ". API: /api/v1 (see https://github.com/JoergRue/Ares)\n"));

// for App Service's health check: doesn't touch the database, which would keep a
// serverless database from pausing
app.MapGet("/health", () => Results.Text("OK"));
app.MapGet("/health/db", async (CancellationToken token) =>
{
    await database.RunAsync(db => 0, token);
    return Results.Text("OK");
});

app.MapPost("/" + TagsServiceApi.UploadPath, async (TagsUploadRequest? request, CancellationToken token) =>
{
    if (request == null || request.TagsData == null)
        return Error(StatusCodes.Status400BadRequest, "No tags data");
    if (String.IsNullOrWhiteSpace(request.User) || request.User.Length > 100)
        return Error(StatusCodes.Status400BadRequest, "Invalid user id");
    int nrOfFiles = request.TagsData.Files?.Count ?? 0;
    if (nrOfFiles > TagsServiceApi.MaxFilesPerRequest)
        return Error(StatusCodes.Status400BadRequest, "Too many files in one request (at most " + TagsServiceApi.MaxFilesPerRequest + ")");
    try
    {
        var response = await database.RunAsync(db =>
        {
            using var log = new StringWriter();
            db.GlobalDBInterface.ImportDataFromClient(request.TagsData, request.User, log, out int newFiles, out int newTags);
            return new TagsUploadResponse { Log = request.IncludeLog ? log.ToString() : String.Empty, NewFiles = newFiles, NewTags = newTags };
        }, token);
        logger.LogInformation("Upload: {Files} files, {NewFiles} new files, {NewTags} new tags", nrOfFiles, response.NewFiles, response.NewTags);
        return Results.Json(response);
    }
    catch (TagsDbException ex)
    {
        logger.LogError(ex, "Upload failed");
        return Error(StatusCodes.Status500InternalServerError, ex.Message);
    }
});

app.MapPost("/" + TagsServiceApi.DownloadPath, async (TagsDownloadRequest? request, CancellationToken token) =>
{
    if (request == null || request.Files == null)
        return Error(StatusCodes.Status400BadRequest, "No files");
    if (request.Files.Count > TagsServiceApi.MaxFilesPerRequest)
        return Error(StatusCodes.Status400BadRequest, "Too many files in one request (at most " + TagsServiceApi.MaxFilesPerRequest + ")");
    var files = request.Files.Where(f => f != null).ToList();
    try
    {
        var response = await database.RunAsync(db =>
        {
            var data = db.GlobalDBInterface.ExportDataForFiles(files, out int foundFiles);
            return new TagsDownloadResponse { TagsData = data, FoundFiles = foundFiles };
        }, token);
        logger.LogInformation("Download: {Files} files requested, {FoundFiles} found", files.Count, response.FoundFiles);
        return Results.Json(response);
    }
    catch (TagsDbException ex)
    {
        logger.LogError(ex, "Download failed");
        return Error(StatusCodes.Status500InternalServerError, ex.Message);
    }
});

// computed from the data; cached, so that frequent calls don't keep the database busy
Statistics? cachedStatistics = null;
DateTime cachedStatisticsTime = DateTime.MinValue;
app.MapGet("/" + TagsServiceApi.StatisticsPath, async (CancellationToken token) =>
{
    if (cachedStatistics == null || DateTime.UtcNow - cachedStatisticsTime > TimeSpan.FromMinutes(10))
    {
        try
        {
            cachedStatistics = await database.RunAsync(db => db.BrowseInterface.GetStatistics(), token);
            cachedStatisticsTime = DateTime.UtcNow;
        }
        catch (TagsDbException ex)
        {
            logger.LogError(ex, "Statistics failed");
            return Error(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }
    return Results.Json(cachedStatistics);
});

app.Run();
return 0;

static IResult Error(int status, String message)
{
    return Results.Json(new TagsServiceError { Error = message }, statusCode: status);
}
