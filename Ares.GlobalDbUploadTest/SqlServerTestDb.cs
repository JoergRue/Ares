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
using Microsoft.Data.SqlClient;

namespace Ares.Tests
{
    /// <summary>
    /// Optional SQL Server mode of the global database tests: if the environment variable
    /// ARES_TEST_SQLSERVER holds a connection string, the global database of each test case
    /// is copied into that SQL Server database (all its tables are dropped first, so its name
    /// must contain "test") and the global side of the test runs there. Results are the same
    /// as with SQLite, so the same reference files apply.
    /// </summary>
    static class SqlServerTestDb
    {
        public static String ConnectionString
        {
            get { return Environment.GetEnvironmentVariable("ARES_TEST_SQLSERVER"); }
        }

        public static bool Enabled
        {
            get { return !String.IsNullOrWhiteSpace(ConnectionString); }
        }

        /// <summary>
        /// SQL Server returns rows of queries without ORDER BY in another order than SQLite,
        /// so the log lines may come in another order: compares the sorted lines.
        /// </summary>
        public static bool CompareIgnoringOrder(String file1, String file2)
        {
            var lines1 = new System.Collections.Generic.List<String>(System.IO.File.ReadAllLines(file1));
            var lines2 = new System.Collections.Generic.List<String>(System.IO.File.ReadAllLines(file2));
            lines1.Sort(StringComparer.Ordinal);
            lines2.Sort(StringComparer.Ordinal);
            bool equal = lines1.Count == lines2.Count;
            for (int i = 0; equal && i < lines1.Count; ++i)
            {
                equal = lines1[i] == lines2[i];
            }
            System.Console.WriteLine(equal ? "Result file has the same lines as the Reference file (order ignored)."
                : "ERROR: Result file has other lines than the Reference file (order ignored).");
            return equal;
        }

        public static void OpenCopy(Ares.Tags.ITagsDB globalDb, String sqliteFile)
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString) { MultipleActiveResultSets = true };
            if (builder.InitialCatalog.IndexOf("test", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidOperationException("The name of the test database must contain 'test': all its tables are deleted");
            using (var connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "DROP TABLE IF EXISTS TagExport, FileExport, RemovedTags, FileTags, Files, TagNames, Tags, "
                        + "CategoryNames, Categories, LanguageNames, Languages, DBInfo";
                    command.ExecuteNonQuery();
                }
            }
            globalDb.FilesInterface.CreateFromSqliteDatabase(new SqlConnection(builder.ConnectionString), sqliteFile, Console.Out);
        }
    }
}
