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
using System.Threading;
using System.Threading.Tasks;
using Ares.Tags;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Ares.TagsService
{
    /// <summary>
    /// Access to the global tags database: SQL Server (Azure SQL) if the connection
    /// string "TagsDb" is set, otherwise the SQLite file TagsDb:SqliteFile.
    /// Requests are served one after another: the import logic of Ares.Tags uses
    /// helper tables (FileExport, TagExport) and isn't meant to run concurrently,
    /// and the service has little traffic.
    /// </summary>
    sealed class TagsDatabase
    {
        private readonly SemaphoreSlim m_Lock = new SemaphoreSlim(1, 1);
        private readonly String? m_ConnectionString;
        private readonly String m_SqliteFile = String.Empty;

        // Azure SQL serverless databases pause when idle and need up to a minute to resume;
        // the first connections meanwhile fail with transient errors (e.g. 40613).
        private static readonly SqlRetryLogicBaseProvider s_RetryProvider = SqlConfigurableRetryFactory.CreateExponentialRetryProvider(
            new SqlRetryLogicOption
            {
                NumberOfTries = 6,
                DeltaTime = TimeSpan.FromSeconds(3),
                MaxTimeInterval = TimeSpan.FromSeconds(20),
            });

        public TagsDatabase(IConfiguration configuration)
        {
            String? connectionString = configuration.GetConnectionString("TagsDb");
            if (!String.IsNullOrWhiteSpace(connectionString))
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                // the import code runs commands while a reader is open
                builder.MultipleActiveResultSets = true;
                m_ConnectionString = builder.ConnectionString;
                Description = "SQL Server database " + builder.InitialCatalog + " on " + builder.DataSource;
            }
            else
            {
                String file = configuration["TagsDb:SqliteFile"] ?? "App_Data/GlobalTagsDB.sqlite";
                // relative to the program, not to the current directory (dotnet run starts it in the caller's)
                m_SqliteFile = System.IO.Path.GetFullPath(file, AppContext.BaseDirectory);
                String? folder = System.IO.Path.GetDirectoryName(m_SqliteFile);
                if (!String.IsNullOrEmpty(folder))
                    System.IO.Directory.CreateDirectory(folder);
                Description = "SQLite file " + m_SqliteFile;
            }
        }

        public String Description { get; }

        /// <summary>
        /// Opens the database, runs the action and closes the database again.
        /// </summary>
        public async Task<T> RunAsync<T>(Func<ITagsDB, T> action, CancellationToken cancellationToken)
        {
            await m_Lock.WaitAsync(cancellationToken);
            try
            {
                // Ares.Tags is synchronous; keep the blocking work off the request thread.
                // Once started, an operation isn't cancelled: it runs in a transaction anyway.
                return await Task.Run(() =>
                {
                    ITagsDB tagsDb = TagsModule.GetNewTagsDB();
                    Open(tagsDb);
                    try
                    {
                        return action(tagsDb);
                    }
                    finally
                    {
                        tagsDb.FilesInterface.CloseDatabase();
                    }
                }, CancellationToken.None);
            }
            finally
            {
                m_Lock.Release();
            }
        }

        /// <summary>
        /// Copies a global tags database in SQLite format (e.g. the one of rpgmusictags.org)
        /// into the configured SQL Server database, which must be empty.
        /// </summary>
        public void ImportSqliteDatabase(String sqliteFile, System.IO.TextWriter log)
        {
            if (m_ConnectionString == null)
                throw new InvalidOperationException("Importing needs a SQL Server database (connection string TagsDb)");
            var connection = new SqlConnection(m_ConnectionString);
            connection.RetryLogicProvider = s_RetryProvider;
            ITagsDB tagsDb = TagsModule.GetNewTagsDB();
            tagsDb.FilesInterface.CreateFromSqliteDatabase(connection, sqliteFile, log);
            tagsDb.FilesInterface.CloseDatabase();
        }

        private void Open(ITagsDB tagsDb)
        {
            if (m_ConnectionString != null)
            {
                var connection = new SqlConnection(m_ConnectionString);
                connection.RetryLogicProvider = s_RetryProvider;
                tagsDb.FilesInterface.OpenOrCreateDatabase(connection);
            }
            else
            {
                tagsDb.FilesInterface.OpenOrCreateDatabase(m_SqliteFile);
            }
        }
    }
}
