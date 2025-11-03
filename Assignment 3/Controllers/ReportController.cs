using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.Threading.Tasks;
using System.IO;
using Assignment_3.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using WebGrease.Activities;
using Org.BouncyCastle.Tls;

namespace Assignment_3.Controllers
{
	public class ReportController : Controller
	{
        private BikeStoresEntities1 db = new BikeStoresEntities1();

        public async Task<ActionResult> Report(int? year)
        {

            var years = await db.orders.Select(o => o.order_date.Year).Distinct().OrderByDescending(y => y).ToListAsync();
            ViewBag.Years = years;

            var salesQuery = from oi in db.order_items
                             join o in db.orders on oi.order_id equals o.order_id
                             join c in db.customers on o.customer_id equals c.customer_id
                             join p in db.products on oi.product_id equals p.product_id
                             join s in db.staffs on o.staff_id equals s.staff_id
                             select new SaleReportViewModel
                             {
                                 CustomerName = c.first_name + " " + c.last_name,
                                 ProductName = p.product_name,
                                 Brand = p.brands.brand_name,
                                 Category = p.categories.category_name,
                                 ModelYear = p.model_year,
                                 ListPrice = oi.list_price,
                                 Quantity = oi.quantity,
                                 Discount = oi.discount,
                                 StaffName = s.first_name + " " + s.last_name,
                                 OrderDate = o.order_date
                             };

            var brandQuarterSales =
                from oi in db.order_items
                 join o in db.orders on oi.order_id equals o.order_id
                 join p in db.products on oi.product_id equals p.product_id
                  join b in db.brands on p.brand_id equals b.brand_id
                 where year.HasValue && o.order_date.Year == year.Value
                 group oi by new
                     {
                     Brand = b.brand_name,
                    Quarter = ((o.order_date.Month - 1) / 3) + 1
                 } into g
                select new BrandQuarterSalesViewModel
                {
                   Brand = g.Key.Brand,
                    Quarter = g.Key.Quarter,
                   TotalSales = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                 };

            ViewBag.BrandQuarterSales = await brandQuarterSales.ToListAsync();



            if (year.HasValue)
                salesQuery = salesQuery.Where(s => s.OrderDate.Year == year.Value);

            salesQuery = salesQuery.OrderBy(s => s.OrderDate);

            string archivePath = Server.MapPath("~/App_Data/Archive/");
            var files = Directory.Exists(archivePath)
                ? Directory.GetFiles(archivePath)
                : new string[0];
            ViewBag.ArchiveFiles = files.Select(f => Path.GetFileName(f)).ToList();



            ViewBag.Sales = await salesQuery.ToListAsync();
            return View();
            
        }

        [HttpPost]
        public ActionResult DownloadReport(string filename, string filetype, string chartImage)
        {
            int? selectedYear = null;
            if (Request.Form["year"] != null && int.TryParse(Request.Form["year"], out int year))
                selectedYear = year;

            var salesQuery = from oi in db.order_items
                             join o in db.orders on oi.order_id equals o.order_id
                             join c in db.customers on o.customer_id equals c.customer_id
                             join p in db.products on oi.product_id equals p.product_id
                             join s in db.staffs on o.staff_id equals s.staff_id
                             select new SaleReportViewModel
                             {
                                 CustomerName = c.first_name + " " + c.last_name,
                                 ProductName = p.product_name,
                                 Brand = p.brands.brand_name,
                                 Category = p.categories.category_name,
                                 ModelYear = p.model_year,
                                 ListPrice = oi.list_price,
                                 Quantity = oi.quantity,
                                 Discount = oi.discount,
                                 StaffName = s.first_name + " " + s.last_name,
                                 OrderDate = o.order_date
                             };

            if (selectedYear.HasValue)
                salesQuery = salesQuery.Where(s => s.OrderDate.Year == selectedYear.Value);

            var sales = salesQuery.OrderBy(s => s.OrderDate).ToList();

            var brandQuarterSalesQuery =
                from oi in db.order_items
                join o in db.orders on oi.order_id equals o.order_id
                join p in db.products on oi.product_id equals p.product_id
                join b in db.brands on p.brand_id equals b.brand_id
                where !selectedYear.HasValue || o.order_date.Year == selectedYear.Value
                group oi by new
                {
                    Brand = b.brand_name,
                    Quarter = ((o.order_date.Month - 1) / 3) + 1
                } into g
                select new BrandQuarterSalesViewModel
                {
                    Brand = g.Key.Brand,
                    Quarter = g.Key.Quarter,
                    TotalSales = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                };

            var brandQuarterSales = brandQuarterSalesQuery.ToList();

            byte[] fileBytes;
            string mimeType;
            string fileExt;

            if (filetype == "pdf")
            {
                fileBytes = GenerateFullReportPdf(sales, brandQuarterSales, chartImage);
                mimeType = "application/pdf";
                fileExt = ".pdf";
            }
            else if (filetype == "excel")
            {
                fileBytes = GenerateSalesExcel(sales, brandQuarterSales, chartImage);
                mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                fileExt = ".xlsx";
            }
            else
            {
                return new HttpStatusCodeResult(400, "Invalid file type");
            }

            // Save to archive
            string archivePath = Server.MapPath("~/App_Data/Archive/");
            if (!Directory.Exists(archivePath))
                Directory.CreateDirectory(archivePath);

            string fileName = filename + fileExt;
            string fullPath = Path.Combine(archivePath, fileName);

            System.IO.File.WriteAllBytes(fullPath, fileBytes);

            return File(fileBytes, mimeType, fileName);
        }

        public byte[] GenerateFullReportPdf(
     List<SaleReportViewModel> sales,
     List<BrandQuarterSalesViewModel> brandQuarterSales,
     string chartImageBase64)
        {
            using (var ms = new MemoryStream())
            {
                var doc = new Document();
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Yearly Product Sales Table
                doc.Add(new Paragraph("Yearly Product Sales"));
                doc.Add(new Paragraph(" "));

                PdfPTable salesTable = new PdfPTable(10);
                salesTable.AddCell("Customer");
                salesTable.AddCell("Product");
                salesTable.AddCell("Brand");
                salesTable.AddCell("Category");
                salesTable.AddCell("Model Year");
                salesTable.AddCell("Quantity");
                salesTable.AddCell("Price");
                salesTable.AddCell("Discount");
                salesTable.AddCell("Staff");
                salesTable.AddCell("Order Date");

                foreach (var sale in sales)
                {
                    salesTable.AddCell(sale.CustomerName);
                    salesTable.AddCell(sale.ProductName);
                    salesTable.AddCell(sale.Brand);
                    salesTable.AddCell(sale.Category);
                    salesTable.AddCell(sale.ModelYear.ToString());
                    salesTable.AddCell(sale.Quantity.ToString());
                    salesTable.AddCell("R" + sale.ListPrice.ToString("N2"));
                    salesTable.AddCell(sale.Discount.ToString("P2")); // Percentage format
                    salesTable.AddCell(sale.StaffName);
                    salesTable.AddCell(sale.OrderDate.ToShortDateString());
                }
                doc.Add(salesTable);

                doc.Add(new Paragraph(" ")); // Spacer

                // Brand Sales per Quarter Table
                doc.Add(new Paragraph("Brand Sales per Quarter"));
                doc.Add(new Paragraph(" "));

                PdfPTable brandTable = new PdfPTable(6);
                brandTable.AddCell("Brand");
                brandTable.AddCell("Quarter 1");
                brandTable.AddCell("Quarter 2");
                brandTable.AddCell("Quarter 3");
                brandTable.AddCell("Quarter 4");
                brandTable.AddCell("Total Sales");

                var brandLookup = brandQuarterSales
                    .GroupBy(b => b.Brand)
                    .ToDictionary(
                        g => g.Key,
                        g => g.ToDictionary(x => x.Quarter, x => x.TotalSales)
                    );

                foreach (var brand in brandLookup.Keys)
                {
                    decimal totalSales = 0;
                    brandTable.AddCell(brand);
                    for (int q = 1; q <= 4; q++)
                    {
                        decimal salesQ = brandLookup[brand].ContainsKey(q) ? brandLookup[brand][q] : 0;
                        totalSales += salesQ;
                        brandTable.AddCell("R" + salesQ.ToString("N2"));
                    }
                    brandTable.AddCell("R" + totalSales.ToString("N2"));
                }
                doc.Add(brandTable);

                doc.Add(new Paragraph(" ")); // Spacer

                // Quarter Sales Chart
                doc.Add(new Paragraph(""));
                if (!string.IsNullOrEmpty(chartImageBase64))
                {
                    var base64Data = chartImageBase64.Substring(chartImageBase64.IndexOf(",") + 1);
                    byte[] imageBytes = Convert.FromBase64String(base64Data);
                    iTextSharp.text.Image chartImg = iTextSharp.text.Image.GetInstance(imageBytes);
                    chartImg.ScaleToFit(500f, 300f);
                    doc.Add(new Paragraph("Quarterly Sales Chart"));
                    doc.Add(chartImg);
                }

                doc.Close();
                return ms.ToArray();
            }
        }



        public byte[] GenerateSalesExcel(
     List<SaleReportViewModel> sales,
     List<BrandQuarterSalesViewModel> brandQuarterSales,
     string chartImageBase64)
        {
            ExcelPackage.License.SetNonCommercialPersonal("xan");
            using (var package = new ExcelPackage())
            {
                // Yearly Product Sales
                var wsSales = package.Workbook.Worksheets.Add("Yearly Product Sales");
                wsSales.Cells[1, 1].Value = "Customer";
                wsSales.Cells[1, 2].Value = "Product";
                wsSales.Cells[1, 3].Value = "Brand";
                wsSales.Cells[1, 4].Value = "Category";
                wsSales.Cells[1, 5].Value = "Model Year";
                wsSales.Cells[1, 6].Value = "Quantity";
                wsSales.Cells[1, 7].Value = "Price";
                wsSales.Cells[1, 8].Value = "Discount";
                wsSales.Cells[1, 9].Value = "Staff";
                wsSales.Cells[1, 10].Value = "Order Date";

                int row = 2;
                foreach (var sale in sales)
                {
                    wsSales.Cells[row, 1].Value = sale.CustomerName;
                    wsSales.Cells[row, 2].Value = sale.ProductName;
                    wsSales.Cells[row, 3].Value = sale.Brand;
                    wsSales.Cells[row, 4].Value = sale.Category;
                    wsSales.Cells[row, 5].Value = sale.ModelYear;
                    wsSales.Cells[row, 6].Value = sale.Quantity;
                    wsSales.Cells[row, 7].Value = sale.ListPrice;
                    wsSales.Cells[row, 8].Value = sale.Discount;
                    wsSales.Cells[row, 9].Value = sale.StaffName;
                    wsSales.Cells[row, 10].Value = sale.OrderDate.ToShortDateString();
                    row++;
                }

                // Brand Sales per Quarter
                var wsBrand = package.Workbook.Worksheets.Add("Brand Sales per Quarter");
                wsBrand.Cells[1, 1].Value = "Brand";
                wsBrand.Cells[1, 2].Value = "Quarter 1";
                wsBrand.Cells[1, 3].Value = "Quarter 2";
                wsBrand.Cells[1, 4].Value = "Quarter 3";
                wsBrand.Cells[1, 5].Value = "Quarter 4";
                wsBrand.Cells[1, 6].Value = "Total Sales";

                var brandLookup = brandQuarterSales
                    .GroupBy(b => b.Brand)
                    .ToDictionary(
                        g => g.Key,
                        g => g.ToDictionary(x => x.Quarter, x => x.TotalSales)
                    );

                int brandRow = 2;
                foreach (var brand in brandLookup.Keys)
                {
                    decimal totalSales = 0;
                    wsBrand.Cells[brandRow, 1].Value = brand;
                    for (int q = 1; q <= 4; q++)
                    {
                        decimal salesQ = brandLookup[brand].ContainsKey(q) ? brandLookup[brand][q] : 0;
                        totalSales += salesQ;
                        wsBrand.Cells[brandRow, q + 1].Value = salesQ;
                    }
                    wsBrand.Cells[brandRow, 6].Value = totalSales;
                    brandRow++;
                }

                // Quarterly Sales Chart (as image)
                if (!string.IsNullOrEmpty(chartImageBase64))
                {
                    var base64Data = chartImageBase64.Substring(chartImageBase64.IndexOf(",") + 1);
                    byte[] imageBytes = Convert.FromBase64String(base64Data);
                    var wsChart = package.Workbook.Worksheets.Add("Quarterly Sales Chart");
                    using (var msImg = new MemoryStream(imageBytes))
                    {
                        var picture = wsChart.Drawings.AddPicture("QuarterlySalesChart", msImg);
                    }
                }

                return package.GetAsByteArray();
            }
        }

        public ActionResult Archive()
        {
            string archivePath = Server.MapPath("~/App_Data/Archive/");
            var files = Directory.Exists(archivePath)
                ? Directory.GetFiles(archivePath)
                : new string[0];

            var fileList = files.Select(f => Path.GetFileName(f)).ToList();
            ViewBag.ArchiveFiles = fileList;
            return View("Report");
        }

        public ActionResult DownloadArchivedFile(string filename)
        {
            string archivePath = Server.MapPath("~/App_Data/Archive/");
            string fullPath = Path.Combine(archivePath, filename);
            if (!System.IO.File.Exists(fullPath))
                return HttpNotFound();

            string mimeType = filename.EndsWith(".pdf") ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(fullPath, mimeType, filename);
        }

        [HttpPost]
        public ActionResult DeleteArchivedFile(string filename)
        {
            string archivePath = Server.MapPath("~/App_Data/Archive/");
            string fullPath = Path.Combine(archivePath, filename);
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);

            return RedirectToAction("Report");
        }

    }
}