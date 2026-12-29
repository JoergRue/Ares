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
using System.Data.Common;

namespace Ares.Tags
{
    partial class SQLiteTagsDB
    {
        // Schema of the global tags database on SQL Server (Azure SQL). Same tables and
        // columns as the SQLite schema (CreateSchema), with these differences:
        // - ids are BIGINT IDENTITY (SQLite's INTEGER PRIMARY KEY assigns them itself);
        //   every integer column is BIGINT, because the code reads them as Int64;
        // - texts are NVARCHAR with a binary collation, which compares like SQLite
        //   (case-sensitive) and keeps any Unicode text. SQLite ignores the lengths;
        //   SQL Server enforces them, so they are larger than the SQLite ones;
        // - SQL Server forbids two cascading paths from Languages to LanguageNames;
        // - indexes for the lookups of the tags service.
        private static readonly String[] s_SqlServerSchema = new String[]
        {
            "CREATE TABLE DBInfo (version BIGINT NOT NULL)",
            "CREATE TABLE Languages (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, code NVARCHAR(10) COLLATE Latin1_General_100_BIN2 NOT NULL)",
            "CREATE TABLE LanguageNames (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "namedLanguage BIGINT NOT NULL REFERENCES Languages (id) ON DELETE CASCADE, "
                + "languageOfName BIGINT NOT NULL REFERENCES Languages (id), "
                + "name NVARCHAR(400) COLLATE Latin1_General_100_BIN2 NOT NULL)",
            "CREATE TABLE Categories (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY)",
            "CREATE TABLE CategoryNames (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "language BIGINT NOT NULL REFERENCES Languages (id) ON DELETE CASCADE, "
                + "category BIGINT NOT NULL REFERENCES Categories (id) ON DELETE CASCADE, "
                + "name NVARCHAR(400) COLLATE Latin1_General_100_BIN2 NOT NULL)",
            "CREATE TABLE Tags (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "category BIGINT NOT NULL REFERENCES Categories (id) ON DELETE CASCADE)",
            "CREATE TABLE TagNames (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "language BIGINT NOT NULL REFERENCES Languages (id) ON DELETE CASCADE, "
                + "tag BIGINT NOT NULL REFERENCES Tags (id) ON DELETE CASCADE, "
                + "name NVARCHAR(400) COLLATE Latin1_General_100_BIN2 NOT NULL)",
            "CREATE TABLE Files (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "relativePath NVARCHAR(1000) COLLATE Latin1_General_100_BIN2 NOT NULL, "
                + "artist NVARCHAR(400) COLLATE Latin1_General_100_BIN2, "
                + "album NVARCHAR(400) COLLATE Latin1_General_100_BIN2, "
                + "title NVARCHAR(400) COLLATE Latin1_General_100_BIN2, "
                + "acoustId NVARCHAR(100) COLLATE Latin1_General_100_BIN2)",
            "CREATE TABLE FileTags (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "[file] BIGINT NOT NULL REFERENCES Files (id) ON DELETE CASCADE, "
                + "tag BIGINT NOT NULL REFERENCES Tags (id) ON DELETE CASCADE, "
                + "[user] NVARCHAR(100) COLLATE Latin1_General_100_BIN2)",
            "CREATE TABLE RemovedTags (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "[file] BIGINT NOT NULL REFERENCES Files (id) ON DELETE CASCADE, "
                + "tag BIGINT NOT NULL REFERENCES Tags (id) ON DELETE CASCADE, "
                + "[user] NVARCHAR(100) COLLATE Latin1_General_100_BIN2)",
            "CREATE TABLE FileExport (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "[file] BIGINT NOT NULL REFERENCES Files (id) ON DELETE CASCADE, "
                + "relativePath NVARCHAR(1000) COLLATE Latin1_General_100_BIN2 NOT NULL)",
            "CREATE TABLE TagExport (id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY, "
                + "tag BIGINT NOT NULL REFERENCES Tags (id) ON DELETE CASCADE)",
            "CREATE INDEX IX_Files_AcoustId ON Files (acoustId)",
            "CREATE INDEX IX_Files_ArtistTitle ON Files (artist, title)",
            "CREATE INDEX IX_TagNames_Name ON TagNames (language, name)",
            "CREATE INDEX IX_TagNames_Tag ON TagNames (tag)",
            "CREATE INDEX IX_CategoryNames_Name ON CategoryNames (language, name)",
            "CREATE INDEX IX_LanguageNames_Language ON LanguageNames (namedLanguage)",
            "CREATE INDEX IX_FileTags_File ON FileTags ([file], tag)",
            "CREATE INDEX IX_RemovedTags_File ON RemovedTags ([file], tag)",
        };

        public void OpenOrCreateDatabase(DbConnection connection)
        {
            if (connection == null)
                throw new ArgumentNullException(nameof(connection));
            if (!connection.IsSqlServer())
                throw new ArgumentException("Open SQLite databases by their file path", nameof(connection));
            try
            {
                if (m_Connection != null)
                {
                    DoCloseDatabase();
                }
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    connection.Open();
                }
                m_Connection = connection;
                CreateOrCheckSqlServerDatabase();
            }
            catch (System.Data.DataException ex)
            {
                throw new TagsDbException(ex.Message, ex);
            }
            catch (DbException ex)
            {
                throw new TagsDbException(ex.Message, ex);
            }
            NotifyConnectionChanged();
        }

        private void CreateOrCheckSqlServerDatabase()
        {
            object tableId;
            using (DbCommand command = DbUtils.CreateDbCommand("SELECT OBJECT_ID(N'dbo.DBInfo', N'U')", m_Connection))
            {
                tableId = command.ExecuteScalar();
            }
            if (tableId == null || tableId == DBNull.Value)
            {
                using (DbTransaction transaction = m_Connection.BeginTrackedTransaction())
                {
                    foreach (String statement in s_SqlServerSchema)
                    {
                        using (DbCommand command = DbUtils.CreateDbCommand(statement, m_Connection, transaction))
                        {
                            command.ExecuteNonQuery();
                        }
                    }
                    using (DbCommand command = DbUtils.CreateDbCommand(String.Format("INSERT INTO {0} ({1}) VALUES ({2})",
                        Schema.DBINFO_TABLE, Schema.VERSION_COLUMN, Schema.DB_VERSION), m_Connection, transaction))
                    {
                        command.ExecuteNonQuery();
                    }
                    InsertDefaultValues(transaction);
                    transaction.Commit();
                }
            }
            else
            {
                using (DbCommand command = DbUtils.CreateDbCommand(String.Format("SELECT {0} FROM {1}", Schema.VERSION_COLUMN, Schema.DBINFO_TABLE), m_Connection))
                {
                    object version = command.ExecuteScalar();
                    if (version == null || version == DBNull.Value || Convert.ToInt64(version) != Schema.DB_VERSION)
                    {
                        throw new TagsDbException(String.Format("Unsupported version {0} of the tags database", version));
                    }
                }
            }
        }

        // tables with their columns, parents before children
        private static readonly String[][] s_CopiedTables = new String[][]
        {
            new String[] { "Languages", "id", "code" },
            new String[] { "LanguageNames", "id", "namedLanguage", "languageOfName", "name" },
            new String[] { "Categories", "id" },
            new String[] { "CategoryNames", "id", "language", "category", "name" },
            new String[] { "Tags", "id", "category" },
            new String[] { "TagNames", "id", "language", "tag", "name" },
            new String[] { "Files", "id", "relativePath", "artist", "album", "title", "acoustId" },
            new String[] { "FileTags", "id", "[file]", "tag", "[user]" },
            new String[] { "RemovedTags", "id", "[file]", "tag", "[user]" },
        };

        // Rows that refer to rows that don't exist: SQLite didn't enforce foreign keys when
        // older files were written, SQL Server rejects such rows. Parents before children.
        private static readonly String[] s_DanglingRows = new String[]
        {
            "DELETE FROM Tags WHERE category NOT IN (SELECT id FROM Categories)",
            "DELETE FROM CategoryNames WHERE language NOT IN (SELECT id FROM Languages) OR category NOT IN (SELECT id FROM Categories)",
            "DELETE FROM LanguageNames WHERE namedLanguage NOT IN (SELECT id FROM Languages) OR languageOfName NOT IN (SELECT id FROM Languages)",
            "DELETE FROM TagNames WHERE language NOT IN (SELECT id FROM Languages) OR tag NOT IN (SELECT id FROM Tags)",
            "DELETE FROM FileTags WHERE [file] NOT IN (SELECT id FROM Files) OR tag NOT IN (SELECT id FROM Tags)",
            "DELETE FROM RemovedTags WHERE [file] NOT IN (SELECT id FROM Files) OR tag NOT IN (SELECT id FROM Tags)",
        };

        public void CreateFromSqliteDatabase(DbConnection connection, String sqliteFile, System.IO.TextWriter logStream)
        {
            if (connection == null)
                throw new ArgumentNullException(nameof(connection));
            if (!connection.IsSqlServer())
                throw new ArgumentException("Only for SQL Server databases", nameof(connection));
            if (!System.IO.File.Exists(sqliteFile))
                throw new TagsDbException("File " + sqliteFile + " not found");
            // the source is read from a copy, which is brought to the current schema version first
            String sourceCopy = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AresTagsCopy_" + Guid.NewGuid().ToString("N") + ".sqlite");
            System.IO.File.Copy(sqliteFile, sourceCopy);
            SQLiteTagsDB source = new SQLiteTagsDB();
            try
            {
                source.OpenOrCreateDatabase(sourceCopy);
                foreach (String statement in s_DanglingRows)
                {
                    using (DbCommand command = DbUtils.CreateDbCommand(statement, source.m_Connection))
                    {
                        int removed = command.ExecuteNonQuery();
                        if (removed > 0 && logStream != null)
                        {
                            logStream.WriteLine(String.Format("Skipped {0} rows that refer to missing rows: {1}", removed, statement));
                        }
                    }
                }
                if (m_Connection != null)
                {
                    DoCloseDatabase();
                }
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    connection.Open();
                }
                m_Connection = connection;
                using (DbCommand command = DbUtils.CreateDbCommand("SELECT OBJECT_ID(N'dbo.DBInfo', N'U')", m_Connection))
                {
                    object tableId = command.ExecuteScalar();
                    if (tableId != null && tableId != DBNull.Value)
                        throw new TagsDbException("The target database already contains a tags database");
                }
                using (DbTransaction transaction = m_Connection.BeginTrackedTransaction())
                {
                    foreach (String statement in s_SqlServerSchema)
                    {
                        using (DbCommand command = DbUtils.CreateDbCommand(statement, m_Connection, transaction))
                        {
                            command.ExecuteNonQuery();
                        }
                    }
                    using (DbCommand command = DbUtils.CreateDbCommand(String.Format("INSERT INTO {0} ({1}) VALUES ({2})",
                        Schema.DBINFO_TABLE, Schema.VERSION_COLUMN, Schema.DB_VERSION), m_Connection, transaction))
                    {
                        command.ExecuteNonQuery();
                    }
                    foreach (String[] table in s_CopiedTables)
                    {
                        CopyTable(source.m_Connection, table, transaction);
                    }
                    transaction.Commit();
                }
            }
            catch (System.Data.DataException ex)
            {
                throw new TagsDbException(ex.Message, ex);
            }
            catch (DbException ex)
            {
                throw new TagsDbException(ex.Message, ex);
            }
            finally
            {
                source.CloseDatabase();
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                try
                {
                    System.IO.File.Delete(sourceCopy);
                }
                catch (System.IO.IOException)
                {
                }
            }
            NotifyConnectionChanged();
        }

        private void CopyTable(DbConnection sourceConnection, String[] table, DbTransaction transaction)
        {
            String tableName = table[0];
            String columns = String.Join(", ", table, 1, table.Length - 1);
            int nrOfColumns = table.Length - 1;
            // several rows per statement: far fewer round trips to Azure; SQL Server takes
            // at most 1000 rows and 2100 parameters per statement
            int rowsPerStatement = Math.Min(500, 2000 / nrOfColumns);
            using (DbCommand identityOn = DbUtils.CreateDbCommand("SET IDENTITY_INSERT " + tableName + " ON", m_Connection, transaction))
            {
                identityOn.ExecuteNonQuery();
            }
            List<object[]> rows = new List<object[]>();
            using (DbCommand query = DbUtils.CreateDbCommand("SELECT " + columns + " FROM " + tableName + " ORDER BY id", sourceConnection))
            using (DbDataReader reader = query.ExecuteReader())
            {
                while (reader.Read())
                {
                    object[] row = new object[nrOfColumns];
                    reader.GetValues(row);
                    rows.Add(row);
                    if (rows.Count == rowsPerStatement)
                    {
                        InsertRows(tableName, columns, rows, transaction);
                        rows.Clear();
                    }
                }
            }
            if (rows.Count > 0)
            {
                InsertRows(tableName, columns, rows, transaction);
            }
            using (DbCommand identityOff = DbUtils.CreateDbCommand("SET IDENTITY_INSERT " + tableName + " OFF", m_Connection, transaction))
            {
                identityOff.ExecuteNonQuery();
            }
        }

        private void InsertRows(String tableName, String columns, List<object[]> rows, DbTransaction transaction)
        {
            System.Text.StringBuilder sql = new System.Text.StringBuilder();
            sql.Append("INSERT INTO ").Append(tableName).Append(" (").Append(columns).Append(") VALUES ");
            using (DbCommand command = DbUtils.CreateDbCommand(String.Empty, m_Connection, transaction))
            {
                for (int r = 0; r < rows.Count; ++r)
                {
                    sql.Append(r > 0 ? ", (" : "(");
                    for (int c = 0; c < rows[r].Length; ++c)
                    {
                        String name = "@p" + r + "_" + c;
                        sql.Append(c > 0 ? ", " : "").Append(name);
                        DbParameter param = command.CreateParameter();
                        param.ParameterName = name;
                        object value = rows[r][c];
                        if (value == null || value == DBNull.Value)
                        {
                            param.DbType = System.Data.DbType.String;
                            param.Value = DBNull.Value;
                        }
                        else if (value is String)
                        {
                            param.DbType = System.Data.DbType.String;
                            param.Value = value;
                        }
                        else
                        {
                            param.DbType = System.Data.DbType.Int64;
                            param.Value = Convert.ToInt64(value);
                        }
                        command.Parameters.Add(param);
                    }
                    sql.Append(')');
                }
                command.CommandText = sql.ToString();
                command.ExecuteNonQuery();
            }
        }
    }
}
