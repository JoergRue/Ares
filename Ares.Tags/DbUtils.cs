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
using System.Text;
using System.Data.Common;

using Microsoft.Data.Sqlite;

namespace Ares.Tags
{

    /// <summary>
    /// Wraps a command so that parameters without a value (or with a null value) are
    /// bound as SQL NULL, as System.Data.SQLite did. Microsoft.Data.Sqlite throws
    /// "Must add values for the following parameters" instead.
    /// </summary>
    sealed class NullTolerantCommand : DbCommand
    {
        private readonly DbCommand m_Inner;

        public NullTolerantCommand(DbCommand inner)
        {
            m_Inner = inner;
        }

        private static readonly System.Text.RegularExpressions.Regex s_ParameterRegex =
            new System.Text.RegularExpressions.Regex(@"[@:$][A-Za-z_][A-Za-z0-9_]*");

        /// <summary>
        /// Also matches parameter names case-insensitively against the SQL text, as
        /// System.Data.SQLite did; SQLite itself is case-sensitive.
        /// </summary>
        private void FixNullParameters()
        {
            HashSet<String> sqlNames = null;
            foreach (DbParameter param in m_Inner.Parameters)
            {
                if (param.Value == null)
                    param.Value = DBNull.Value;
                if (sqlNames == null)
                {
                    sqlNames = new HashSet<String>();
                    foreach (System.Text.RegularExpressions.Match match in s_ParameterRegex.Matches(m_Inner.CommandText ?? String.Empty))
                        sqlNames.Add(match.Value);
                }
                if (!sqlNames.Contains(param.ParameterName))
                {
                    foreach (String sqlName in sqlNames)
                    {
                        if (String.Equals(sqlName, param.ParameterName, StringComparison.OrdinalIgnoreCase))
                        {
                            param.ParameterName = sqlName;
                            break;
                        }
                    }
                }
            }
        }

        public override string CommandText { get { return m_Inner.CommandText; } set { m_Inner.CommandText = value; } }
        public override int CommandTimeout { get { return m_Inner.CommandTimeout; } set { m_Inner.CommandTimeout = value; } }
        public override System.Data.CommandType CommandType { get { return m_Inner.CommandType; } set { m_Inner.CommandType = value; } }
        public override bool DesignTimeVisible { get { return m_Inner.DesignTimeVisible; } set { m_Inner.DesignTimeVisible = value; } }
        public override System.Data.UpdateRowSource UpdatedRowSource { get { return m_Inner.UpdatedRowSource; } set { m_Inner.UpdatedRowSource = value; } }
        protected override DbConnection DbConnection { get { return m_Inner.Connection; } set { m_Inner.Connection = value; } }
        protected override DbParameterCollection DbParameterCollection { get { return m_Inner.Parameters; } }
        protected override DbTransaction DbTransaction { get { return m_Inner.Transaction; } set { m_Inner.Transaction = value; } }

        public override void Cancel() { m_Inner.Cancel(); }
        public override void Prepare() { m_Inner.Prepare(); }
        protected override DbParameter CreateDbParameter() { return m_Inner.CreateParameter(); }

        public override int ExecuteNonQuery()
        {
            FixNullParameters();
            return m_Inner.ExecuteNonQuery();
        }

        public override object ExecuteScalar()
        {
            FixNullParameters();
            return m_Inner.ExecuteScalar();
        }

        protected override DbDataReader ExecuteDbDataReader(System.Data.CommandBehavior behavior)
        {
            FixNullParameters();
            return m_Inner.ExecuteReader(behavior);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                m_Inner.Dispose();
            base.Dispose(disposing);
        }
    }

    static class DbUtils
    {
        // Microsoft.Data.Sqlite requires every command executed during a transaction to
        // reference it; System.Data.SQLite enlisted commands automatically. The active
        // transaction of each connection is tracked here and attached to new commands.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DbConnection, DbTransaction> s_Transactions =
            new System.Runtime.CompilerServices.ConditionalWeakTable<DbConnection, DbTransaction>();

        public static DbTransaction BeginTrackedTransaction(this DbConnection connection)
        {
            DbTransaction transaction = connection.BeginTransaction();
            s_Transactions.AddOrUpdate(connection, transaction);
            return transaction;
        }

        private static DbTransaction GetActiveTransaction(DbConnection connection)
        {
            DbTransaction transaction;
            if (s_Transactions.TryGetValue(connection, out transaction) && transaction.Connection != null)
                return transaction;
            return null;
        }

        public static DbCommand CreateDbCommand(String commandString, DbConnection connection)
        {
            var command = new NullTolerantCommand(connection.CreateCommand());
            command.Transaction = GetActiveTransaction(connection);
            command.CommandText = commandString;
            command.CommandType = System.Data.CommandType.Text;
            return command;
        }

        public static DbCommand CreateDbCommand(String commandString, DbConnection connection, DbTransaction transaction)
        {
            var command = new NullTolerantCommand(connection.CreateCommand());
            command.Transaction = transaction ?? GetActiveTransaction(connection);
            command.CommandText = commandString;
            command.CommandType = System.Data.CommandType.Text;
            return command;
        }

        public static DbParameter AddParameter(this DbCommand command, String name, System.Data.DbType paramType)
        {
            var param = command.CreateParameter();
            param.ParameterName = name;
            param.DbType = paramType;
            command.Parameters.Add(param);
            return param;
        }

        public static DbParameter AddParameterWithValue(this DbCommand command, String name, Int64 value)
        {
            var param = command.CreateParameter();
            param.ParameterName = name;
            param.DbType = System.Data.DbType.Int64;
            param.Value = value;
            command.Parameters.Add(param);
            return param;
        }

        public static DbParameter AddParameterWithValue(this DbCommand command, String name, String value)
        {
            var param = command.CreateParameter();
            param.ParameterName = name;
            param.DbType = System.Data.DbType.String;
            param.Value = value;
            command.Parameters.Add(param);
            return param;
        }

        public static DbParameter AddParameterWithValue(this DbCommand command, String name, System.DBNull value)
        {
            var param = command.CreateParameter();
            param.ParameterName = name;
            param.DbType = System.Data.DbType.Object;
            param.Value = value;
            command.Parameters.Add(param);
            return param;
        }

        public static String GetStringOrEmpty(this DbDataReader reader, int columnIndex)
        {
            return reader.IsDBNull(columnIndex) ? String.Empty : reader.GetString(columnIndex);
        }

        public static Int64 LastInsertRowId(this DbConnection connection)
        {
            using (DbCommand command = CreateDbCommand("select last_insert_rowid()", connection))
            {
                return (Int64)command.ExecuteScalar();
            }
        }
    }

}