using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using workcat.Shares.Connects;

namespace workcat.Repositories
{
    public class TongHopCatRepository
    {
        /// <summary>
        /// Tổng hợp dữ liệu từ:
        /// 1. STOCKMANAGEMENT.dbo.THANHTICHCAT_ALL
        /// 2. STOCKMANAGEMENT.dbo.DAPSYS2018_TEST
        /// 3. SmartManagement.dbo.Control_ProgramStamping_Status
        ///
        /// Điều kiện:
        /// - ngayGioFrom
        /// - ngayGioTo
        /// - solot
        /// - soday
        /// - MaCD
        /// - chungloaiday
        /// </summary>
        public List<Dictionary<string, object>> GetTongHop(
            DateTime ngayGioFrom,
            DateTime ngayGioTo,
            string solot = null,
            string soday = null,
            string MaCD = null,
            string chungloaiday = null)
        {
            var result = new List<Dictionary<string, object>>();

            // =====================================================
            // 1. STOCKMANAGEMENT
            //    THANHTICHCAT_ALL
            //    DAPSYS2018_TEST
            // =====================================================

            using (var db = new StockDataAccess())
            {
                string sql = @"
                    SELECT
                        [ngayGio],
                        [kichthuoc],
                        [dauchuot1],
                        [dauchuot2],
                        [soluong],
                        [solot],
                        [soday],
                        [MaCD],
                        [chungloaiday],
                        [DautanxiA],
                        [DautanxiB],
                        [Gom1],
                        [Gom2],
                        [Trangthai] AS [TenMayTinh],
                        [MaNV]      AS [MaNV],
                        [TenNV]     AS [TenNV],
                        'THANHTICHCAT_ALL' AS [SourceTable]
                    FROM [dbo].[THANHTICHCAT_ALL]
                    WHERE [ngayGio] >= @ngayGioFrom
                      AND [ngayGio] <  @ngayGioTo
                      AND Trangthai LIKE '%MT-CA%'
                      AND (
                          @solot IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([solot] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @solot + ','
                          ) > 0
                      )

                      AND (
                          @soday IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([soday] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @soday + ','
                          ) > 0
                      )

                      AND (
                          @MaCD IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([MaCD] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @MaCD + ','
                          ) > 0
                      )

                      AND (
                          @chungloaiday IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([chungloaiday] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @chungloaiday + ','
                          ) > 0
                      )

                    UNION ALL

                    SELECT
                        [ngayGio],
                        [kichthuoc],
                        [dauchuot1],
                        [dauchuot2],
                        [soluong],
                        [solot],
                        [soday],
                        [MaCD],
                        [chungloaiday],
                        [DautanxiA],
                        [DautanxiB],
                        [Gom1],
                        [Gom2],
                        [TenMayTinh]    AS [TenMayTinh],
                        [MaNV]          AS [MaNV],
                        [Trangthai]     AS [TenNV],
                        'DAPSYS2018_TEST' AS [SourceTable]
                    FROM [dbo].[DAPSYS2018_TEST]
                    WHERE [ngayGio] >= @ngayGioFrom
                      AND [ngayGio] <  @ngayGioTo
                      AND TenMayTinh LIKE '%MT-TD%' AND DauTanshiDD != '2D'
                      AND (
                          @solot IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([solot] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @solot + ','
                          ) > 0
                      )

                      AND (
                          @soday IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([soday] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @soday + ','
                          ) > 0
                      )

                      AND (
                          @MaCD IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([MaCD] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @MaCD + ','
                          ) > 0
                      )

                      AND (
                          @chungloaiday IS NULL
                          OR CHARINDEX(
                              ',' + LTRIM(RTRIM(
                                  CAST([chungloaiday] AS NVARCHAR(200))
                              )) + ',',
                              ',' + @chungloaiday + ','
                          ) > 0
                      )

                    ORDER BY [ngayGio];
                ";

                using (var connection = new SqlConnection(StockDataAccess.ConnectionString))
                {
                    connection.Open();

                    using (var command =
                           new SqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 1800;

                        command.Parameters.AddWithValue(
                            "@ngayGioFrom",
                            ngayGioFrom);

                        command.Parameters.AddWithValue(
                            "@ngayGioTo",
                            ngayGioTo);

                        command.Parameters.AddWithValue(
                            "@solot",
                            string.IsNullOrWhiteSpace(solot)
                                ? (object)DBNull.Value
                                : solot);

                        command.Parameters.AddWithValue(
                            "@soday",
                            string.IsNullOrWhiteSpace(soday)
                                ? (object)DBNull.Value
                                : soday);

                        command.Parameters.AddWithValue(
                            "@MaCD",
                            string.IsNullOrWhiteSpace(MaCD)
                                ? (object)DBNull.Value
                                : MaCD);

                        command.Parameters.AddWithValue(
                            "@chungloaiday",
                            string.IsNullOrWhiteSpace(chungloaiday)
                                ? (object)DBNull.Value
                                : chungloaiday);

                        using (var reader =
                               command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                result.Add(ReadRow(reader));
                            }
                        }
                    }
                }
            }


            // =====================================================
            // 2. SMARTMANAGEMENT
            //    Control_ProgramCalculatorCut_Status
            // =====================================================

            using (var connection = new SqlConnection( SmartDataAccess.ConnectionString))
            {
                connection.Open();

                string sql = @"
                SELECT
                    [TimeInput]       AS [ngayGio],
                    [SizeCable]       AS [kichthuoc],
                    NULL              AS [dauchuot1],
                    NULL              AS [dauchuot2],
                    [Qty]             AS [soluong],
                    [NumberLot]       AS [solot],
                    [NumberCable]     AS [soday],
                    [CodeProduct]     AS [MaCD],
                    [TypeCable]       AS [chungloaiday],
                    [TanshiA]         AS [DautanxiA],
                    [TanshiB]         AS [DautanxiB],
                    NULL              AS [Gom1],
                    NULL              AS [Gom2],
                    [Machine]         AS [TenMayTinh],
                    NULL              AS [MaNV],
                    NULL              AS [TenNV],
                    'Control_ProgramCalculatorCut_Status'  AS [SourceTable]
                FROM [dbo].[Control_ProgramCalculatorCut_Status]
                WHERE [TimeInput] >= @ngayGioFrom
                AND [TimeInput] <  @ngayGioTo
                AND (
                    @solot IS NULL
                    OR CHARINDEX(
                        ',' + LTRIM(RTRIM(
                            CAST([NumberLot] AS NVARCHAR(200))
                        )) + ',',
                        ',' + @solot + ','
                    ) > 0
                )

                AND (
                    @soday IS NULL
                    OR CHARINDEX(
                        ',' + LTRIM(RTRIM(
                            CAST([NumberCable] AS NVARCHAR(200))
                        )) + ',',
                        ',' + @soday + ','
                    ) > 0
                )

                AND (
                    @MaCD IS NULL
                    OR CHARINDEX(
                        ',' + LTRIM(RTRIM(
                            CAST([CodeProduct] AS NVARCHAR(200))
                        )) + ',',
                        ',' + @MaCD + ','
                    ) > 0
                )

                AND (
                    @chungloaiday IS NULL
                    OR CHARINDEX(
                        ',' + LTRIM(RTRIM(
                            CAST([TypeCable] AS NVARCHAR(200))
                        )) + ',',
                        ',' + @chungloaiday + ','
                    ) > 0
                )

                ORDER BY [TimeInput];
            ";
                using (var command =
                       new SqlCommand(sql, connection))
                {
                    command.CommandTimeout = 1800;

                    command.Parameters.AddWithValue(
                        "@ngayGioFrom",
                        ngayGioFrom);

                    command.Parameters.AddWithValue(
                        "@ngayGioTo",
                        ngayGioTo);

                    command.Parameters.AddWithValue(
                        "@solot",
                        string.IsNullOrWhiteSpace(solot)
                            ? (object)DBNull.Value
                            : solot);

                    command.Parameters.AddWithValue(
                        "@soday",
                        string.IsNullOrWhiteSpace(soday)
                            ? (object)DBNull.Value
                            : soday);

                    command.Parameters.AddWithValue(
                        "@MaCD",
                        string.IsNullOrWhiteSpace(MaCD)
                            ? (object)DBNull.Value
                            : MaCD);

                    command.Parameters.AddWithValue(
                        "@chungloaiday",
                        string.IsNullOrWhiteSpace(chungloaiday)
                            ? (object)DBNull.Value
                            : chungloaiday);

                    using (var reader =
                           command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(ReadRow(reader));
                        }
                    }
                }
            }

            // =====================================================
            // 3. SORT TOÀN BỘ SAU KHI GỘP
            // =====================================================

            result.Sort((x, y) =>
            {
                DateTime dx = x["ngayGio"] == null
                    ? DateTime.MinValue
                    : Convert.ToDateTime(x["ngayGio"]);

                DateTime dy = y["ngayGio"] == null
                    ? DateTime.MinValue
                    : Convert.ToDateTime(y["ngayGio"]);

                return dx.CompareTo(dy);
            });

            return result;
        }


        // =====================================================
        // ĐỌC 1 ROW VÀ CHUẨN HÓA
        // =====================================================

        private Dictionary<string, object> ReadRow(
            SqlDataReader reader)
        {
            return new Dictionary<string, object>
            {
                ["ngayGio"] = GetValue(reader, "ngayGio"),
                ["kichthuoc"] = GetValue(reader, "kichthuoc"),
                ["dauchuot1"] = GetValue(reader, "dauchuot1"),
                ["dauchuot2"] = GetValue(reader, "dauchuot2"),
                ["soluong"] = GetValue(reader, "soluong"),
                ["solot"] = GetValue(reader, "solot"),
                ["soday"] = GetValue(reader, "soday"),
                ["MaCD"] = GetValue(reader, "MaCD"),
                ["chungloaiday"] = GetValue(reader, "chungloaiday"),
                ["DautanxiA"] = GetValue(reader, "DautanxiA"),
                ["DautanxiB"] = GetValue(reader, "DautanxiB"),
                ["Gom1"] = GetValue(reader, "Gom1"),
                ["Gom2"] = GetValue(reader, "Gom2"),
                ["TenMayTinh"] = GetValue(reader, "TenMayTinh"),
                ["MaNV"] = GetValue(reader, "MaNV"),
                ["TenNV"] = GetValue(reader, "TenNV"),
                ["SourceTable"] = GetValue(reader, "SourceTable")
            };
        }


        private object GetValue(
            SqlDataReader reader,
            string columnName)
        {
            int index = reader.GetOrdinal(columnName);

            if (reader.IsDBNull(index))
                return null;

            return reader.GetValue(index);
        }
    }
}