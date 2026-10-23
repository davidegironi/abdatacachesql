#region License
// Copyright (c) 2017 AvioBrain
//                    Davide Gironi
//
// Please refer to LICENSE file for licensing information.
#endregion

using System;
using System.Data;
#if NETFRAMEWORK
using System.Data.SqlClient;
#else
using Microsoft.Data.SqlClient;
#endif
using System.Linq;

namespace AB.DataCache.SQL
{
    public class ABDataCacheSQL
    {
        /// <summary>
        /// private SqlConnection used by the instance
        /// </summary>
        private SqlConnection _sqlConnection = new SqlConnection();

        /// <summary>
        /// Max key length
        /// </summary>
        public const int KeyLengthMax = 256;

        /// <summary>
        /// Check max value lenght
        /// </summary>
        public static bool CheckValueLengthMax = false;

        /// <summary>
        /// Max value length
        /// </summary>
        public const int ValueLengthMax = 4096;

        /// <summary>
        /// Default Expires
        /// </summary>
        public static Nullable<DateTime> DefaultExpires = null;

        /// <summary>
        /// Expires
        /// </summary>
        public Nullable<DateTime> Expires { get; set; }

        /// <summary>
        /// Item resource
        /// </summary>
        public class Item
        {
            public int Id { get; set; }
            public string Key { get; set; }
            public string Value { get; set; }
            public DateTime Datetime { get; set; }
            public Nullable<DateTime> Expires { get; set; }
        }

        /// <summary>
        /// constructor
        /// </summary>
        public ABDataCacheSQL()
        {
            Expires = DefaultExpires;
        }

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="sqlConnection"></param>
        public ABDataCacheSQL(SqlConnection sqlConnection)
            : this()
        {
            _sqlConnection = sqlConnection;
        }

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="sqlConnectionString"></param>
        public ABDataCacheSQL(string sqlConnectionString)
            : this()
        {
            _sqlConnection.ConnectionString = sqlConnectionString;
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <param name="upsertExpires"></param>
        /// <returns></returns>
        private static bool Upsert(SqlConnection sqlConnection, string key, string value, DateTime datetime, Nullable<DateTime> expires, bool upsertExpires)
        {
            bool ret = false;

            //validate input
            if (String.IsNullOrEmpty(key))
                return ret;
            if (key.Length > KeyLengthMax)
                return ret;
            if (!String.IsNullOrEmpty(value))
            {
                if (CheckValueLengthMax && value.Length > ValueLengthMax)
                    return ret;
            }

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            if (upsertExpires)
            {
                sql_cm1.CommandText = @"
IF NOT EXISTS (SELECT datacaches_id FROM cac_datacaches WHERE datacaches_key = @datacaches_key)
INSERT INTO cac_datacaches(datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires)
VALUES(@datacaches_key, @datacaches_value, @datacaches_datetime, @datacaches_expires)
ELSE
UPDATE cac_datacaches
SET datacaches_value = @datacaches_value, datacaches_datetime = @datacaches_datetime, datacaches_expires = @datacaches_expires
WHERE datacaches_key = @datacaches_key
";
            }
            else
            {
                sql_cm1.CommandText = @"
IF NOT EXISTS (SELECT datacaches_id FROM cac_datacaches WHERE datacaches_key = @datacaches_key)
INSERT INTO cac_datacaches(datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires)
VALUES(@datacaches_key, @datacaches_value, @datacaches_datetime, @datacaches_expires)
ELSE
UPDATE cac_datacaches
SET datacaches_value = @datacaches_value, datacaches_datetime = @datacaches_datetime
WHERE datacaches_key = @datacaches_key
";
            }
            sql_cm1.Parameters.Add("@datacaches_key", SqlDbType.VarChar).Value = key;
            sql_cm1.Parameters.Add("@datacaches_value", SqlDbType.Text).Value = value;
            sql_cm1.Parameters.Add("@datacaches_datetime", SqlDbType.DateTime).Value = datetime;
            if (expires == null)
                sql_cm1.Parameters.AddWithValue("@datacaches_expires", DBNull.Value);
            else
                sql_cm1.Parameters.Add("@datacaches_expires", SqlDbType.DateTime).Value = expires;
            sql_cm1.ExecuteNonQuery();

            ret = true;

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <param name="upsertExpires"></param>
        /// <returns></returns>
        private static bool TryUpsert(SqlConnection sqlConnection, string key, string value, DateTime datetime, Nullable<DateTime> expires, bool upsertExpires)
        {
            bool ret = false;

            try
            {
                ret = Upsert(sqlConnection, key, value, datetime, expires, upsertExpires);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool Upsert(SqlConnection sqlConnection, string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            return Upsert(sqlConnection, key, value, datetime, expires, true);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool TryUpsert(SqlConnection sqlConnection, string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            return TryUpsert(sqlConnection, key, value, datetime, expires, true);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool Upsert(bool istry, SqlConnection sqlConnection, string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            if (istry)
                return TryUpsert(sqlConnection, key, value, datetime, expires);
            else
                return Upsert(sqlConnection, key, value, datetime, expires);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public static bool Upsert(SqlConnection sqlConnection, string key, string value, DateTime datetime)
        {
            return Upsert(sqlConnection, key, value, datetime, DefaultExpires, false);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public static bool TryUpsert(SqlConnection sqlConnection, string key, string value, DateTime datetime)
        {
            return TryUpsert(sqlConnection, key, value, datetime, DefaultExpires, false);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public static bool Upsert(bool istry, SqlConnection sqlConnection, string key, string value, DateTime datetime)
        {
            if (istry)
                return TryUpsert(sqlConnection, key, value, datetime, DefaultExpires, false);
            else
                return Upsert(sqlConnection, key, value, datetime, DefaultExpires, false);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public bool Upsert(string key, string value, DateTime datetime)
        {
            return Upsert(this._sqlConnection, key, value, datetime, Expires, false);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public bool TryUpsert(string key, string value, DateTime datetime)
        {
            return TryUpsert(this._sqlConnection, key, value, datetime, Expires, false);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public bool Upsert(bool istry, string key, string value, DateTime datetime)
        {
            if (istry)
                return TryUpsert(key, value, datetime);
            else
                return Upsert(key, value, datetime);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool Upsert(string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            return Upsert(this._sqlConnection, key, value, datetime, expires, true);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool TryUpsert(string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            return TryUpsert(this._sqlConnection, key, value, datetime, expires, true);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="datetime"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool Upsert(bool istry, string key, string value, DateTime datetime, Nullable<DateTime> expires)
        {
            if (istry)
                return TryUpsert(key, value, datetime, expires);
            else
                return Upsert(key, value, datetime, expires);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool Upsert(SqlConnection sqlConnection, string key, string value, Nullable<DateTime> expires)
        {
            return Upsert(sqlConnection, key, value, DateTime.UtcNow, expires, true);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool TryUpsert(SqlConnection sqlConnection, string key, string value, Nullable<DateTime> expires)
        {
            return TryUpsert(sqlConnection, key, value, DateTime.UtcNow, expires, true);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public static bool Upsert(bool istry, SqlConnection sqlConnection, string key, string value, Nullable<DateTime> expires)
        {
            if (istry)
                return TryUpsert(sqlConnection, key, value, expires);
            else
                return Upsert(sqlConnection, key, value, expires);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static bool Upsert(SqlConnection sqlConnection, string key, string value)
        {
            return Upsert(sqlConnection, key, value, DateTime.UtcNow, DefaultExpires, false);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static bool TryUpsert(SqlConnection sqlConnection, string key, string value)
        {
            return TryUpsert(sqlConnection, key, value, DateTime.UtcNow, DefaultExpires, false);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static bool Upsert(bool istry, SqlConnection sqlConnection, string key, string value)
        {
            if (istry)
                return TryUpsert(sqlConnection, key, value);
            else
                return Upsert(sqlConnection, key, value);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool Upsert(string key, string value)
        {
            return Upsert(this._sqlConnection, key, value, DateTime.UtcNow, Expires, false);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool TryUpsert(string key, string value)
        {
            return TryUpsert(this._sqlConnection, key, value, DateTime.UtcNow, Expires, false);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool Upsert(bool istry, string key, string value)
        {
            if (istry)
                return TryUpsert(key, value);
            else
                return Upsert(key, value);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool Upsert(string key, string value, Nullable<DateTime> expires)
        {
            return Upsert(this._sqlConnection, key, value, DateTime.UtcNow, expires, true);
        }

        /// <summary>
        /// Upsert a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool TryUpsert(string key, string value, Nullable<DateTime> expires)
        {
            return TryUpsert(this._sqlConnection, key, value, DateTime.UtcNow, expires, true);
        }

        /// <summary>
        /// Upsert a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="expires"></param>
        /// <returns></returns>
        public bool Upsert(bool istry, string key, string value, Nullable<DateTime> expires)
        {
            if (istry)
                return TryUpsert(key, value, expires);
            else
                return Upsert(key, value, expires);
        }

        /// <summary>
        /// Get values found from key and value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="likesearch"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        private static Item[] GetMany(SqlConnection sqlConnection, string key, string valuelike, bool likesearch, Nullable<bool> orderasc, ref bool isfound)
        {
            Item[] ret = new Item[] { };
            isfound = false;

            //validate input
            if (String.IsNullOrEmpty(key))
                return ret;
            if (!likesearch)
            {
                if (key.Length > KeyLengthMax)
                    return ret;
            }

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;
            SqlDataReader sql_rd1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            if (likesearch)
            {
                if (String.IsNullOrEmpty(valuelike))
                {
                    sql_cm1.CommandText = @"
SELECT datacaches_id, datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires FROM cac_datacaches WHERE datacaches_key LIKE @datacaches_key" +
    (orderasc != null ? ((bool)orderasc ? " ORDER BY datacaches_datetime ASC" : " ORDER BY datacaches_datetime DESC") : null);
                }
                else
                {
                    sql_cm1.CommandText = @"
SELECT datacaches_id, datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires FROM cac_datacaches WHERE datacaches_key LIKE @datacaches_key AND datacaches_value LIKE @datacaches_value" +
(orderasc != null ? ((bool)orderasc ? " ORDER BY datacaches_datetime ASC" : " ORDER BY datacaches_datetime DESC") : null);
                    sql_cm1.Parameters.Add("@datacaches_value", SqlDbType.VarChar).Value = valuelike;
                }
            }
            else
            {
                if (String.IsNullOrEmpty(valuelike))
                {
                    sql_cm1.CommandText = @"
SELECT TOP 1 datacaches_id, datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires FROM cac_datacaches WHERE datacaches_key = @datacaches_key" +
(orderasc != null ? ((bool)orderasc ? " ORDER BY datacaches_datetime ASC" : " ORDER BY datacaches_datetime DESC") : null);
                }
                else
                {
                    sql_cm1.CommandText = @"
SELECT TOP 1 datacaches_id, datacaches_key, datacaches_value, datacaches_datetime, datacaches_expires FROM cac_datacaches WHERE datacaches_key = @datacaches_key AND datacaches_value LIKE @datacaches_value" +
(orderasc != null ? ((bool)orderasc ? " ORDER BY datacaches_datetime ASC" : " ORDER BY datacaches_datetime DESC") : null);
                    sql_cm1.Parameters.Add("@datacaches_value", SqlDbType.VarChar).Value = valuelike;
                }
            }
            sql_cm1.Parameters.Add("@datacaches_key", SqlDbType.VarChar).Value = key;
            sql_rd1 = sql_cm1.ExecuteReader();
            if (likesearch)
            {
                while (sql_rd1.Read())
                {
                    ret = ret.Concat(new Item[] {
                            new Item()
                            {
                                Id = sql_rd1.GetInt32(0),
                                Key = sql_rd1.GetString(1),
                                Value = sql_rd1.GetString(2),
                                Datetime = sql_rd1.GetDateTime(3),
                                Expires = (!sql_rd1.IsDBNull(4) ? sql_rd1.GetDateTime(4) : (Nullable<DateTime>)null)
                            }
                        }).ToArray();
                    isfound = true;
                }
            }
            else
            {
                if (sql_rd1.Read())
                {
                    ret = ret.Concat(new Item[] {
                            new Item()
                            {
                                Id = sql_rd1.GetInt32(0),
                                Key = sql_rd1.GetString(1),
                                Value = sql_rd1.GetString(2),
                                Datetime = sql_rd1.GetDateTime(3),
                                Expires = (!sql_rd1.IsDBNull(4) ? sql_rd1.GetDateTime(4) : (Nullable<DateTime>)null)
                            }
                        }).ToArray();
                    isfound = true;
                }
            }

            sql_rd1.Close();

            sql_rd1.Dispose();
            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="likesearch"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        private static Item[] GetMany(SqlConnection sqlConnection, string key, bool likesearch, Nullable<bool> orderasc, ref bool isfound)
        {
            return GetMany(sqlConnection, key, null, likesearch, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key and value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="likesearch"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        private static Item[] TryGetMany(SqlConnection sqlConnection, string key, string valuelike, bool likesearch, Nullable<bool> orderasc, ref bool isfound)
        {
            Item[] ret = new Item[] { };
            isfound = false;

            try
            {
                ret = GetMany(sqlConnection, key, valuelike, likesearch, orderasc, ref isfound);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="likesearch"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        private static Item[] TryGetMany(SqlConnection sqlConnection, string key, bool likesearch, Nullable<bool> orderasc, ref bool isfound)
        {
            return GetMany(sqlConnection, key, null, likesearch, orderasc, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string Get(SqlConnection sqlConnection, string key, ref bool isfound)
        {
            Item[] values = GetMany(sqlConnection, key, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string Get(SqlConnection sqlConnection, string key, string valuelike, ref bool isfound)
        {
            Item[] values = GetMany(sqlConnection, key, valuelike, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string TryGet(SqlConnection sqlConnection, string key, ref bool isfound)
        {
            Item[] values = TryGetMany(sqlConnection, key, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string TryGet(SqlConnection sqlConnection, string key, string valuelike, ref bool isfound)
        {
            Item[] values = TryGetMany(sqlConnection, key, valuelike, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string Get(bool istry, SqlConnection sqlConnection, string key, ref bool isfound)
        {
            if (istry)
                return TryGet(sqlConnection, key, ref isfound);
            else
                return Get(sqlConnection, key, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static string Get(bool istry, SqlConnection sqlConnection, string key, string valuelike, ref bool isfound)
        {
            if (istry)
                return TryGet(sqlConnection, key, valuelike, ref isfound);
            else
                return Get(sqlConnection, key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static string Get(SqlConnection sqlConnection, string key)
        {
            bool isfound = false;
            Item[] values = GetMany(sqlConnection, key, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static string Get(SqlConnection sqlConnection, string key, string valuelike)
        {
            bool isfound = false;
            Item[] values = GetMany(sqlConnection, key, valuelike, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static string TryGet(SqlConnection sqlConnection, string key)
        {
            bool isfound = false;
            Item[] values = TryGetMany(sqlConnection, key, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static string TryGet(SqlConnection sqlConnection, string key, string valuelike)
        {
            bool isfound = false;
            Item[] values = TryGetMany(sqlConnection, key, valuelike, false, null, ref isfound);
            return (isfound && values.Length > 0 ? values[0].Value : null);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static string Get(bool istry, SqlConnection sqlConnection, string key)
        {
            if (istry)
                return TryGet(sqlConnection, key);
            else
                return Get(sqlConnection, key);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static string Get(bool istry, SqlConnection sqlConnection, string key, string valuelike)
        {
            if (istry)
                return TryGet(sqlConnection, key, valuelike);
            else
                return Get(sqlConnection, key, valuelike);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string Get(string key, ref bool isfound)
        {
            return Get(this._sqlConnection, key, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string Get(string key, string valuelike, ref bool isfound)
        {
            return Get(this._sqlConnection, key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string TryGet(string key, ref bool isfound)
        {
            return TryGet(this._sqlConnection, key, ref isfound);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string TryGet(string key, string valuelike, ref bool isfound)
        {
            return TryGet(this._sqlConnection, key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string Get(bool istry, string key, ref bool isfound)
        {
            if (istry)
                return TryGet(key, ref isfound);
            else
                return Get(key, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public string Get(bool istry, string key, string valuelike, ref bool isfound)
        {
            if (istry)
                return TryGet(key, valuelike, ref isfound);
            else
                return Get(key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public string Get(string key)
        {
            bool isfound = false;
            return Get(this._sqlConnection, key, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public string Get(string key, string valuelike)
        {
            bool isfound = false;
            return Get(this._sqlConnection, key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public string TryGet(string key)
        {
            bool isfound = false;
            return TryGet(this._sqlConnection, key, ref isfound);
        }

        /// <summary>
        /// Get a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public string TryGet(string key, string valuelike)
        {
            bool isfound = false;
            return TryGet(this._sqlConnection, key, valuelike, ref isfound);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public string Get(bool istry, string key)
        {
            if (istry)
                return TryGet(key);
            else
                return Get(key);
        }

        /// <summary>
        /// Get a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public string Get(bool istry, string key, string valuelike)
        {
            if (istry)
                return TryGet(key, valuelike);
            else
                return Get(key, valuelike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike, bool orderasc, ref bool isfound)
        {
            return GetMany(sqlConnection, keylike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            return GetMany(sqlConnection, keylike, valuelike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike, bool orderasc, ref bool isfound)
        {
            return TryGetMany(sqlConnection, keylike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            return TryGetMany(sqlConnection, keylike, valuelike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike, bool orderasc, ref bool isfound)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike, orderasc, ref isfound);
            else
                return GetLike(sqlConnection, keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike, valuelike, orderasc, ref isfound);
            else
                return GetLike(sqlConnection, keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, bool orderasc, string keylike)
        {
            bool isfound = false;
            return GetMany(sqlConnection, keylike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, bool orderasc, string keylike, string valuelike)
        {
            bool isfound = false;
            return GetMany(sqlConnection, keylike, valuelike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, bool orderasc, string keylike)
        {
            bool isfound = false;
            return TryGetMany(sqlConnection, keylike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, bool orderasc, string keylike, string valuelike)
        {
            bool isfound = false;
            return TryGetMany(sqlConnection, keylike, valuelike, true, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, bool orderasc, string keylike)
        {
            if (istry)
                return TryGetLike(sqlConnection, orderasc, keylike);
            else
                return GetLike(sqlConnection, orderasc, keylike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="orderasc"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, bool orderasc, string keylike, string valuelike)
        {
            if (istry)
                return TryGetLike(sqlConnection, orderasc, keylike, valuelike);
            else
                return GetLike(sqlConnection, orderasc, keylike, valuelike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, bool orderasc, ref bool isfound)
        {
            return GetLike(this._sqlConnection, keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            return GetLike(this._sqlConnection, keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, bool orderasc, ref bool isfound)
        {
            return TryGetLike(this._sqlConnection, keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            return TryGetLike(this._sqlConnection, keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, bool orderasc, ref bool isfound)
        {
            if (istry)
                return TryGetLike(keylike, orderasc, ref isfound);
            else
                return GetLike(keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, string valuelike, bool orderasc, ref bool isfound)
        {
            if (istry)
                return TryGetLike(keylike, valuelike, orderasc, ref isfound);
            else
                return GetLike(keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, bool orderasc)
        {
            bool isfound = false;
            return GetLike(this._sqlConnection, keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, string valuelike, bool orderasc)
        {
            bool isfound = false;
            return GetLike(this._sqlConnection, keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, bool orderasc)
        {
            bool isfound = false;
            return TryGetLike(this._sqlConnection, keylike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, string valuelike, bool orderasc)
        {
            bool isfound = false;
            return TryGetLike(this._sqlConnection, keylike, valuelike, orderasc, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, bool orderasc)
        {
            if (istry)
                return TryGetLike(keylike, orderasc);
            else
                return GetLike(keylike, orderasc);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="orderasc"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, string valuelike, bool orderasc)
        {
            if (istry)
                return TryGetLike(keylike, valuelike, orderasc);
            else
                return GetLike(keylike, valuelike, orderasc);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike, ref bool isfound)
        {
            return GetMany(sqlConnection, keylike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike, string valuelike, ref bool isfound)
        {
            return GetMany(sqlConnection, keylike, valuelike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike, ref bool isfound)
        {
            return TryGetMany(sqlConnection, keylike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike, string valuelike, ref bool isfound)
        {
            return TryGetMany(sqlConnection, keylike, valuelike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike, ref bool isfound)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike, ref isfound);
            else
                return GetLike(sqlConnection, keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike, string valuelike, ref bool isfound)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike, valuelike, ref isfound);
            else
                return GetLike(sqlConnection, keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike)
        {
            bool isfound = false;
            return GetMany(sqlConnection, keylike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] GetLike(SqlConnection sqlConnection, string keylike, string valuelike)
        {
            bool isfound = false;
            return GetMany(sqlConnection, keylike, valuelike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike)
        {
            bool isfound = false;
            return TryGetMany(sqlConnection, keylike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] TryGetLike(SqlConnection sqlConnection, string keylike, string valuelike)
        {
            bool isfound = false;
            return TryGetMany(sqlConnection, keylike, valuelike, true, null, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike);
            else
                return GetLike(sqlConnection, keylike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public static Item[] GetLike(bool istry, SqlConnection sqlConnection, string keylike, string valuelike)
        {
            if (istry)
                return TryGetLike(sqlConnection, keylike, valuelike);
            else
                return GetLike(sqlConnection, keylike, valuelike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, ref bool isfound)
        {
            return GetLike(this._sqlConnection, keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, string valuelike, ref bool isfound)
        {
            return GetLike(this._sqlConnection, keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, ref bool isfound)
        {
            return TryGetLike(this._sqlConnection, keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, string valuelike, ref bool isfound)
        {
            return TryGetLike(this._sqlConnection, keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, ref bool isfound)
        {
            if (istry)
                return TryGetLike(keylike, ref isfound);
            else
                return GetLike(keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <param name="isfound"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, string valuelike, ref bool isfound)
        {
            if (istry)
                return TryGetLike(keylike, valuelike, ref isfound);
            else
                return GetLike(keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike)
        {
            bool isfound = false;
            return GetLike(this._sqlConnection, keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public Item[] GetLike(string keylike, string valuelike)
        {
            bool isfound = false;
            return GetLike(this._sqlConnection, keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike)
        {
            bool isfound = false;
            return TryGetLike(this._sqlConnection, keylike, ref isfound);
        }

        /// <summary>
        /// Get values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public Item[] TryGetLike(string keylike, string valuelike)
        {
            bool isfound = false;
            return TryGetLike(this._sqlConnection, keylike, valuelike, ref isfound);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike)
        {
            if (istry)
                return TryGetLike(keylike);
            else
                return GetLike(keylike);
        }

        /// <summary>
        /// Get values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <param name="valuelike"></param>
        /// <returns></returns>
        public Item[] GetLike(bool istry, string keylike, string valuelike)
        {
            if (istry)
                return TryGetLike(keylike, valuelike);
            else
                return GetLike(keylike, valuelike);
        }

        /// <summary>
        /// Remove values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="likesearch"></param>
        /// <returns></returns>
        private static bool RemoveMany(SqlConnection sqlConnection, string key, bool likesearch)
        {
            bool ret = false;

            //validate input
            if (String.IsNullOrEmpty(key))
                return ret;
            if (!likesearch)
            {
                if (key.Length > KeyLengthMax)
                    return ret;
            }

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            if (likesearch)
            {
                sql_cm1.CommandText = @"
DELETE FROM cac_datacaches WHERE datacaches_key LIKE @datacaches_key";
            }
            else
            {
                sql_cm1.CommandText = @"
DELETE FROM cac_datacaches WHERE datacaches_key = @datacaches_key";
            }
            sql_cm1.Parameters.Add("@datacaches_key", SqlDbType.VarChar).Value = key;
            sql_cm1.ExecuteNonQuery();
            ret = true;

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Remove values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <param name="likesearch"></param>
        /// <returns></returns>
        private static bool TryRemoveMany(SqlConnection sqlConnection, string key, bool likesearch)
        {
            bool ret = false;

            try
            {
                ret = RemoveMany(sqlConnection, key, likesearch);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Remove a key value
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static bool Remove(SqlConnection sqlConnection, string key)
        {
            return RemoveMany(sqlConnection, key, false);
        }

        /// <summary>
        /// Remove a key value, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static bool TryRemove(SqlConnection sqlConnection, string key)
        {
            return TryRemoveMany(sqlConnection, key, false);
        }

        /// <summary>
        /// Remove a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public static bool Remove(bool istry, SqlConnection sqlConnection, string key)
        {
            if (istry)
                return TryRemove(sqlConnection, key);
            else
                return Remove(sqlConnection, key);
        }

        /// <summary>
        /// Remove a key value
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool Remove(string key)
        {
            return Remove(this._sqlConnection, key);
        }

        /// <summary>
        /// Remove a key value, catch all exceptions
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool TryRemove(string key)
        {
            return TryRemove(this._sqlConnection, key);
        }

        /// <summary>
        /// Remove a key value
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool Remove(bool istry, string key)
        {
            if (istry)
                return TryRemove(key);
            else
                return Remove(key);
        }

        /// <summary>
        /// Remove values found from key
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static bool RemoveLike(SqlConnection sqlConnection, string keylike)
        {
            return RemoveMany(sqlConnection, keylike, true);
        }

        /// <summary>
        /// Remove values found from key, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static bool TryRemoveLike(SqlConnection sqlConnection, string keylike)
        {
            return TryRemoveMany(sqlConnection, keylike, true);
        }

        /// <summary>
        /// Remove values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public static bool RemoveLike(bool istry, SqlConnection sqlConnection, string keylike)
        {
            if (istry)
                return TryRemoveLike(sqlConnection, keylike);
            else
                return RemoveLike(sqlConnection, keylike);
        }

        /// <summary>
        /// Remove values found from key
        /// </summary>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public bool RemoveLike(string keylike)
        {
            return RemoveLike(this._sqlConnection, keylike);
        }

        /// <summary>
        /// Remove values found from key, catch all exceptions
        /// </summary>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public bool TryRemoveLike(string keylike)
        {
            return TryRemoveLike(this._sqlConnection, keylike);
        }

        /// <summary>
        /// Remove values found from key
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="keylike"></param>
        /// <returns></returns>
        public bool RemoveLike(bool istry, string keylike)
        {
            if (istry)
                return TryRemoveLike(keylike);
            else
                return RemoveLike(keylike);
        }

        /// <summary>
        /// Remove values found from ids
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static bool Remove(SqlConnection sqlConnection, int[] ids)
        {
            bool ret = false;

            //validate input
            if (ids == null || ids.Count() == 0)
                return ret;

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            sql_cm1.CommandText = @"
DELETE FROM cac_datacaches WHERE datacaches_id IN (" + String.Join(",", ids) + ")";
            sql_cm1.ExecuteNonQuery();
            ret = true;

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Remove values found from ids, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static bool TryRemove(SqlConnection sqlConnection, int[] ids)
        {
            bool ret = false;

            try
            {
                ret = Remove(sqlConnection, ids);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Remove values found from ids
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static bool Remove(bool istry, SqlConnection sqlConnection, int[] ids)
        {
            if (istry)
                return TryRemove(sqlConnection, ids);
            else
                return Remove(sqlConnection, ids);
        }

        /// <summary>
        /// Remove values found from ids
        /// </summary>
        /// <param name="ids"></param>
        /// <returns></returns>
        public bool Remove(int[] ids)
        {
            return Remove(this._sqlConnection, ids);
        }

        /// <summary>
        /// Remove values found from ids, catch all exceptions
        /// </summary>
        /// <param name="ids"></param>
        /// <returns></returns>
        public bool TryRemove(int[] ids)
        {
            return TryRemove(this._sqlConnection, ids);
        }

        /// <summary>
        /// Remove values found from ids
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public bool Remove(bool istry, int[] ids)
        {
            if (istry)
                return TryRemove(ids);
            else
                return Remove(ids);
        }

        /// <summary>
        /// Remove values found from id
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public static bool Remove(SqlConnection sqlConnection, int id)
        {
            return Remove(sqlConnection, new int[] { id });
        }

        /// <summary>
        /// Remove values found from id, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public static bool TryRemove(SqlConnection sqlConnection, int id)
        {
            return TryRemove(sqlConnection, new int[] { id });
        }

        /// <summary>
        /// Remove values found from id
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public static bool Remove(bool istry, SqlConnection sqlConnection, int id)
        {
            if (istry)
                return TryRemove(sqlConnection, id);
            else
                return Remove(sqlConnection, id);
        }

        /// <summary>
        /// Remove values found from id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bool Remove(int id)
        {
            return Remove(this._sqlConnection, new int[] { id });
        }

        /// <summary>
        /// Remove values found from id, catch all exceptions
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bool TryRemove(int id)
        {
            return TryRemove(this._sqlConnection, new int[] { id });
        }

        /// <summary>
        /// Remove values found from id
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public bool Remove(bool istry, int id)
        {
            if (istry)
                return TryRemove(id);
            else
                return Remove(id);
        }

        /// <summary>
        /// Remove expired records
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool Purge(SqlConnection sqlConnection)
        {
            bool ret = false;

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            sql_cm1.CommandText = @"
DELETE FROM cac_datacaches WHERE datacaches_expires IS NOT NULL AND datacaches_expires < GETDATE()";
            sql_cm1.ExecuteNonQuery();

            ret = true;

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Remove expired records, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool TryPurge(SqlConnection sqlConnection)
        {
            bool ret = false;

            try
            {
                ret = Purge(sqlConnection);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Remove expired records
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool Purge(bool istry, SqlConnection sqlConnection)
        {
            if (istry)
                return TryPurge(sqlConnection);
            else
                return Purge(sqlConnection);
        }

        /// <summary>
        /// Remove expired records
        /// </summary>
        /// <returns></returns>
        public bool Purge()
        {
            return Purge(this._sqlConnection);
        }

        /// <summary>
        /// Remove expired records, catch all exceptions
        /// </summary>
        /// <returns></returns>
        public bool TryPurge()
        {
            return TryPurge(this._sqlConnection);
        }

        /// <summary>
        /// Remove expired records
        /// </summary>
        /// <param name="istry"></param>
        /// <returns></returns>
        public bool Purge(bool istry)
        {
            if (istry)
                return TryPurge();
            else
                return Purge();
        }

        /// <summary>
        /// Remove all cache records
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool Truncate(SqlConnection sqlConnection)
        {
            bool ret = false;

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            sql_cm1.CommandText = @"
DELETE FROM cac_datacaches";
            sql_cm1.ExecuteNonQuery();

            ret = true;

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Remove all cache records, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool TryTruncate(SqlConnection sqlConnection)
        {
            bool ret = false;

            try
            {
                ret = Truncate(sqlConnection);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Remove all cache records
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static bool Truncate(bool istry, SqlConnection sqlConnection)
        {
            if (istry)
                return TryTruncate(sqlConnection);
            else
                return Truncate(sqlConnection);
        }

        /// <summary>
        /// Remove all cache records
        /// </summary>
        /// <returns></returns>
        public bool Truncate()
        {
            return Truncate(this._sqlConnection);
        }

        /// <summary>
        /// Remove all cache records, catch all exceptions
        /// </summary>
        /// <returns></returns>
        public bool TryTruncate()
        {
            return TryTruncate(this._sqlConnection);
        }

        /// <summary>
        /// Remove all cache records
        /// </summary>
        /// <param name="istry"></param>
        /// <returns></returns>
        public bool Truncate(bool istry)
        {
            if (istry)
                return TryTruncate();
            else
                return Truncate();
        }

        /// <summary>
        /// Count records
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static long Count(SqlConnection sqlConnection)
        {
            long ret = -1;

            if (!OpenSQLConnection(sqlConnection))
                return ret;

            SqlCommand sql_cm1 = null;
            SqlDataReader sql_rd1 = null;

            sql_cm1 = new SqlCommand();
            sql_cm1.Connection = sqlConnection;
            sql_cm1.CommandType = CommandType.Text;
            sql_cm1.CommandText = @"
SELECT COUNT_BIG(*) FROM cac_datacaches";
            sql_cm1.ExecuteNonQuery();
            sql_rd1 = sql_cm1.ExecuteReader();

            if (sql_rd1.Read())
            {
                ret = sql_rd1.GetInt64(0);
            }

            sql_rd1.Close();

            sql_rd1.Dispose();

            sql_cm1.Dispose();

            return ret;
        }

        /// <summary>
        /// Count records, catch all exceptions
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static long TryCount(SqlConnection sqlConnection)
        {
            long ret = -1;

            try
            {
                ret = Count(sqlConnection);
            }
            catch
            {
                if (IsSQLConnectionOpen(sqlConnection))
                    CloseSQLConnection(sqlConnection);
            }

            return ret;
        }

        /// <summary>
        /// Count records
        /// </summary>
        /// <param name="istry"></param>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        public static long Count(bool istry, SqlConnection sqlConnection)
        {
            if (istry)
                return TryCount(sqlConnection);
            else
                return Count(sqlConnection);
        }

        /// <summary>
        /// Count records
        /// </summary>
        /// <returns></returns>
        public long Count()
        {
            return Count(this._sqlConnection);
        }

        /// <summary>
        /// Count records, catch all exceptions
        /// </summary>
        /// <returns></returns>
        public long TryCount()
        {
            return TryCount(this._sqlConnection);
        }

        /// <summary>
        /// Count records
        /// </summary>
        /// <param name="istry"></param>
        /// <returns></returns>
        public long Count(bool istry)
        {
            if (istry)
                return TryCount();
            else
                return Count();
        }

        /// <summary>
        /// Open an SqlConnection
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        private static bool OpenSQLConnection(SqlConnection sqlConnection)
        {
            bool ret = false;

            try
            {
                if (sqlConnection != null)
                {
                    if (sqlConnection.State == ConnectionState.Closed || sqlConnection.State == ConnectionState.Broken)
                        sqlConnection.Open();

                    if (sqlConnection.State == ConnectionState.Open)
                    {
                        return true;
                    }
                }
            }
            catch { }

            return ret;
        }

        /// <summary>
        /// Check if SqlConnection is open
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        private static bool IsSQLConnectionOpen(SqlConnection sqlConnection)
        {
            bool ret = false;

            try
            {
                if (sqlConnection != null)
                {
                    if (sqlConnection.State == ConnectionState.Open)
                    {
                        return true;
                    }
                }
            }
            catch { }

            return ret;
        }

        /// <summary>
        /// Check if SqlConnection is open
        /// </summary>
        /// <param name="sqlConnection"></param>
        /// <returns></returns>
        private static bool CloseSQLConnection(SqlConnection sqlConnection)
        {
            bool ret = false;

            try
            {
                if (sqlConnection != null)
                {
                    sqlConnection.Close();
                }
            }
            catch { }

            return ret;
        }

    }
}
