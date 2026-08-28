using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using workcat.Models;
using workcat.Repositories;
using workcat.Shares.Connects;
using System.Collections.Generic;
using System.Data;
using System.IO;
using ClosedXML.Excel;
using System.Linq;

namespace workcat.Controllers
{
    [ApiController]
    [Route("api/tong-hop-cat")]
    public class TongHopCatController : ControllerBase
    {
        private readonly TongHopCatRepository _repository;

        public TongHopCatController(
            TongHopCatRepository repository)
        {
            _repository = repository;
        }

        [HttpGet("tong-hop")]
        public IActionResult TongHop(
        DateTime ngayGioFrom,
        DateTime ngayGioTo,
        string solot = null,
        string soday = null,
        string MaCD = null,
        string chungloaiday = null)
        {
            try
            {
                var data = _repository.GetTongHop(
                ngayGioFrom,
                ngayGioTo,
                solot,
                soday,
                MaCD,
                chungloaiday);
                // ====================================================
                // 2. GROUP THEO:
                //
                //    - ngày của ngayGio
                //    - TenMayTinh
                //    - chungloaiday
                //
                //    PHÂN BIỆT HOA / THƯỜNG
                // ====================================================

                var thongKe = data
                    .Where(x =>
                        x.ContainsKey("ngayGio") &&
                        x.ContainsKey("TenMayTinh") &&
                        x.ContainsKey("chungloaiday") &&

                        x["ngayGio"] != null &&
                        x["TenMayTinh"] != null &&
                        x["chungloaiday"] != null &&

                        !string.IsNullOrWhiteSpace(
                            x["chungloaiday"].ToString()))
                    .GroupBy(x => new
                    {
                        Ngay = Convert.ToDateTime(
                            x["ngayGio"]).Date,

                        TenMayTinh = x["TenMayTinh"]
                            ?.ToString()
                            ?.Trim(),

                        ChungLoaiDay = x["chungloaiday"]
                            ?.ToString()
                            ?.Trim()
                    })
                    .Select(g => new
                    {
                        Ngay = g.Key.Ngay,

                        TenMayTinh = g.Key.TenMayTinh,

                        ChungLoaiDay = g.Key.ChungLoaiDay,

                        // Số lần cắt
                        SoLanCat = g.Count(),

                        // Tổng số lượng
                        TongSoLuong = g.Sum(x =>
                        {
                            if (!x.ContainsKey("soluong") ||
                                x["soluong"] == null)
                            {
                                return 0;
                            }

                            int value;

                            if (int.TryParse(
                                x["soluong"].ToString(),
                                out value))
                            {
                                return value;
                            }

                            return 0;
                        })
                    })
                    .OrderBy(x => x.Ngay)
                    .ThenBy(x => x.TenMayTinh)
                    .ThenBy(x => x.ChungLoaiDay)
                    .ToList();

                // ====================================================
                // 3. TẠO EXCEL
                // ====================================================

                using var workbook = new XLWorkbook();

                // ====================================================
                // SHEET 1: TỔNG HỢP
                // ====================================================

                var ws = workbook.Worksheets.Add("TongHop");

                // Tiêu đề
                ws.Cell(1, 1).Value =
                    "THỐNG KÊ CẮT DÂY";

                ws.Range(1, 1, 1, 4).Merge();

                ws.Cell(1, 1).Style.Font.Bold = true;
                ws.Cell(1, 1).Style.Font.FontSize = 16;

                // Thời gian
                ws.Cell(3, 1).Value = "Từ ngày";
                ws.Cell(3, 2).Value = ngayGioFrom;

                ws.Cell(4, 1).Value = "Đến ngày";
                ws.Cell(4, 2).Value = ngayGioTo;

                ws.Cell(3, 2)
                    .Style
                    .DateFormat
                    .Format = "dd/MM/yyyy HH:mm:ss";

                ws.Cell(4, 2)
                    .Style
                    .DateFormat
                    .Format = "dd/MM/yyyy HH:mm:ss";

                // ====================================================
                // TỔNG
                // ====================================================

                int tongSoLanCat =
                    thongKe.Sum(x => x.SoLanCat);

                int tongSoLuong =
                    thongKe.Sum(x => x.TongSoLuong);

                // Số nhóm
                int tongNhom =
                    thongKe.Count;

                // Số chủng loại không phân biệt máy
                int tongChungLoai =
                    thongKe
                        .Select(x => x.ChungLoaiDay)
                        .Distinct(StringComparer.Ordinal)
                        .Count();

                ws.Cell(6, 1).Value =
                    "Tổng nhóm";

                ws.Cell(6, 2).Value =
                    tongNhom;

                ws.Cell(7, 1).Value =
                    "Tổng chủng loại dây";

                ws.Cell(7, 2).Value =
                    tongChungLoai;

                ws.Cell(8, 1).Value =
                    "Tổng lần cắt";

                ws.Cell(8, 2).Value =
                    tongSoLanCat;

                ws.Cell(9, 1).Value =
                    "Tổng số lượng";

                ws.Cell(9, 2).Value =
                    tongSoLuong;

                // ====================================================
                // HEADER BẢNG
                // ====================================================

                int headerRow = 11;

                ws.Cell(headerRow, 1).Value =
                    "Ngày";

                ws.Cell(headerRow, 2).Value =
                    "Tên máy";

                ws.Cell(headerRow, 3).Value =
                    "Chủng loại dây";

                ws.Cell(headerRow, 4).Value =
                    "Số lần cắt";

                ws.Cell(headerRow, 5).Value =
                    "Tổng số lượng";

                ws.Range(
                    headerRow,
                    1,
                    headerRow,
                    5)
                    .Style
                    .Font
                    .Bold = true;

                // ====================================================
                // GHI DỮ LIỆU
                // ====================================================

                int row = headerRow + 1;

                foreach (var item in thongKe)
                {
                    ws.Cell(row, 1).Value =
                        item.Ngay;

                    ws.Cell(row, 2).Value =
                        item.TenMayTinh;

                    ws.Cell(row, 3).Value =
                        item.ChungLoaiDay;

                    ws.Cell(row, 4).Value =
                        item.SoLanCat;

                    ws.Cell(row, 5).Value =
                        item.TongSoLuong;

                    row++;
                }

                // Format ngày
                ws.Column(1)
                    .Style
                    .DateFormat
                    .Format = "dd/MM/yyyy";

                // Auto width
                ws.Columns().AdjustToContents();

                // ====================================================
                // SHEET 2: CHI TIẾT
                // ====================================================

                var wsDetail =
                    workbook.Worksheets.Add("ChiTiet");

                string[] columns =
                {
                    "ngayGio",
                    "kichthuoc",
                    "dauchuot1",
                    "dauchuot2",
                    "soluong",
                    "solot",
                    "soday",
                    "MaCD",
                    "chungloaiday",
                    "DautanxiA",
                    "DautanxiB",
                    "Gom1",
                    "Gom2",
                    "TenMayTinh",
                    "MaNV",
                    "TenNV",
                    "SourceTable"
                };

                // ====================================================
                // HEADER CHI TIẾT
                // ====================================================

                for (int i = 0;
                     i < columns.Length;
                     i++)
                {
                    wsDetail.Cell(
                        1,
                        i + 1).Value = columns[i];
                }

                wsDetail
                    .Range(
                        1,
                        1,
                        1,
                        columns.Length)
                    .Style
                    .Font
                    .Bold = true;

                // ====================================================
                // DATA CHI TIẾT
                // ====================================================

                int detailRow = 2;

                foreach (var item in data)
                {
                    for (int i = 0;
                         i < columns.Length;
                         i++)
                    {
                        string column =
                            columns[i];

                        if (item.ContainsKey(column) &&
                            item[column] != null)
                        {
                            wsDetail.Cell(
                                detailRow,
                                i + 1)
                                .Value =
                                item[column].ToString();
                        }
                    }

                    detailRow++;
                }

                wsDetail.Columns()
                    .AdjustToContents();

                // ====================================================
                // FREEZE HEADER
                // ====================================================

                ws.SheetView.FreezeRows(
                    headerRow);

                wsDetail.SheetView
                    .FreezeRows(1);

                // ====================================================
                // EXPORT FILE
                // ====================================================

                using var stream =
                    new MemoryStream();

                workbook.SaveAs(stream);

                var fileName =
                    $"ThongKeCatDay_{ngayGioFrom:yyyyMMdd}_{ngayGioTo:yyyyMMdd}.xlsx";

                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    status = false,
                    message = ex.Message,
                    data = (object)null
                });
            }
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            try
            {
                int year = DateTime.Now.Year;
                int month = DateTime.Now.Month;

                string folderPath =
                    $@"\\192.168.207.6\JtecData\QUAN LY SAN XUAT\HANG\A1  KE HOACH SAN XUAT\A Năm {year}\Thang {month:00}";

                var files = Directory.GetFiles(folderPath, "*.xlsx");

                if (files.Length == 0)
                {
                    return BadRequest(new
                    {
                        status = false,
                        message = "Không tìm thấy file Excel",
                        data = (object)null
                    });
                }

                string file = files[0];

                var data = ReadExcel(file);
                
                using (var db = new clsKetNoi())
                {
                    int count = db.BulkInsertExcel(data);

                    Console.WriteLine($"Đã insert {count} dòng");
                }
                return Ok(new
                {
                    status = true,
                    message = "OK",
                    data = data.Rows.Count > 0
                    ? data.Rows[0].ItemArray
                    : null
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    status = false,
                    message = ex.Message,
                    data = (object)null
                });
            }
        }

        public DataTable ReadExcel(string filePath)
        {
            var dt = new DataTable();

            // Tự tạo header theo DB
            dt.Columns.Add("masp", typeof(string));
            dt.Columns.Add("lot_cat", typeof(string));
            dt.Columns.Add("lot_cam", typeof(string));
            dt.Columns.Add("lot_laprap", typeof(string));
            dt.Columns.Add("pcs", typeof(int));
            dt.Columns.Add("ma_edp", typeof(string));
            dt.Columns.Add("ngaysx", typeof(DateTime));
            dt.Columns.Add("noisx", typeof(string));
            dt.Columns.Add("note", typeof(string));
            dt.Columns.Add("note2", typeof(string));
            dt.Columns.Add("lx_toa", typeof(DateTime));
            dt.Columns.Add("lx_kh_le", typeof(DateTime));
            dt.Columns.Add("all_pcs", typeof(int));

            using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite
            );

            using var workbook = new XLWorkbook(stream);

            var worksheet = workbook.Worksheet(1);

            // Excel bắt đầu dữ liệu từ dòng 13
            foreach (var row in worksheet.RowsUsed()
                                          .Where(x => x.RowNumber() >= 13))
            {
                var dataRow = dt.NewRow();

                dataRow["masp"] = row.Cell(2).Value.ToString().Trim();
                dataRow["lot_cat"] = row.Cell(4).Value.ToString().Trim();
                dataRow["lot_cam"] = row.Cell(6).Value.ToString().Trim();
                dataRow["lot_laprap"] = row.Cell(8).Value.ToString().Trim();

                if (int.TryParse(row.Cell(10).Value.ToString(), out int pcs))
                    dataRow["pcs"] = pcs;
                else
                    dataRow["pcs"] = DBNull.Value;

                dataRow["ma_edp"] = row.Cell(11).Value.ToString().Trim();

                if (row.Cell(12).TryGetValue<DateTime>(out DateTime ngaysx))
                    dataRow["ngaysx"] = ngaysx;
                else
                    dataRow["ngaysx"] = DBNull.Value;

                dataRow["note"] = row.Cell(13).Value.ToString().Trim();
                dataRow["noisx"] = row.Cell(14).Value.ToString().Trim();
                dataRow["note2"] = row.Cell(15).Value.ToString().Trim();

                if (row.Cell(16).TryGetValue<DateTime>(out DateTime lxToa))
                    dataRow["lx_toa"] = lxToa;
                else
                    dataRow["lx_toa"] = DBNull.Value;

                if (row.Cell(17).TryGetValue<DateTime>(out DateTime lxKhLe))
                    dataRow["lx_kh_le"] = lxKhLe;
                else
                    dataRow["lx_kh_le"] = DBNull.Value;

                if (int.TryParse(row.Cell(21).Value.ToString(), out int allPcs))
                    dataRow["all_pcs"] = allPcs;
                else
                    dataRow["all_pcs"] = DBNull.Value;

                dt.Rows.Add(dataRow);
            }

            return dt;
        }

    }
}