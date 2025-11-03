using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Assignment_3.Models
{
	public class StaffCustomerProductViewModel
	{
        public IEnumerable<staffs> Staffs { get; set; }
        public IEnumerable<customers> Customers { get; set; }
        public IEnumerable<products> Products { get; set; }

        public int StaffPageNumber { get; set; }
        public int StaffTotalPages { get; set; }
        public Dictionary<int, List<string>> StaffSales { get; set; } // staff_id -> list of product names

        public int CustomerPageNumber { get; set; }
        public int CustomerTotalPages { get; set; }
        public Dictionary<int, List<string>> CustomerPurchases { get; set; } // customer_id -> list of product names
        public staffs SelectedStaff { get; set; }
        public customers SelectedCustomer { get; set; }
        public products SelectedProduct { get; set; }





    }

    public class SaleReportViewModel
    {
        public string CustomerName { get; set; }
        public string ProductName { get; set; }
        public string Brand { get; set; }
        public string Category { get; set; }
        public short ModelYear { get; set; }
        public decimal ListPrice { get; set; }
        public int Quantity { get; set; }
        public decimal Discount { get; set; }
        public string StaffName { get; set; }
        public DateTime OrderDate { get; set; }
    }

    public class BrandQuarterSalesViewModel
    {
        public string Brand { get; set; }
        public int Quarter { get; set; }
        public decimal TotalSales { get; set; }
    }
}