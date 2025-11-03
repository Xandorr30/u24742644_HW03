using Assignment_3.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.WebPages;
using System.Data.Entity;
using System.Threading.Tasks;
using System.IO;

namespace Assignment_3.Controllers
{
    public class HomeController : Controller
    {

        private BikeStoresEntities1 db = new BikeStoresEntities1();
        public async Task<ActionResult> Index(int staffPage = 1, int customerPage = 1, int brandId = 0, int categoryId = 0)
        {

        int pageSize = 1; 
            int customerPageSize = 1;

            // Fetch paged staff asynchronously

            var staffs = db.staffs
                .Include(s => s.stores)
                .OrderBy(s => s.staff_id);
            var pagedStaffs = await staffs.Skip((staffPage - 1) * pageSize).Take(pageSize).ToListAsync();


            // Fetch sales for each staff asynchronously
            var staffSales = new Dictionary<int, List<string>>();
            foreach (var staff in pagedStaffs)
            {
                var soldItems = await db.orders
                    .Where(o => o.staff_id == staff.staff_id)
                    .SelectMany(o => o.order_items)
                    .Select(oi => oi.products.product_name)
                    .Distinct()
                    .ToListAsync();

                staffSales[staff.staff_id] = soldItems;
            }

            int totalStaff = await staffs.CountAsync();
            int totalPages = (int)Math.Ceiling((double)totalStaff / pageSize);


            var customers = db.customers.OrderBy(c => c.customer_id);
            var pagedCustomers = await customers.Skip((customerPage - 1) * customerPageSize).Take(customerPageSize).ToListAsync();

            // Build purchases dictionary
            var customerPurchases = new Dictionary<int, List<string>>();
            foreach (var customer in pagedCustomers)
            {
                var purchasedItems = await db.orders
                    .Where(o => o.customer_id == customer.customer_id)
                    .SelectMany(o => o.order_items)
                    .Select(oi => oi.products.product_name)
                    .Distinct()
                    .ToListAsync();

                customerPurchases[customer.customer_id] = purchasedItems;
            }

            int totalCustomer = await customers.CountAsync();
            int customerTotalPages = (int)Math.Ceiling((double)totalCustomer / customerPageSize);

            IQueryable<products> productsQuery = db.products.Include(p => p.brands).Include(p => p.categories);

            if (brandId > 0)
                productsQuery = productsQuery.Where(p => p.brand_id == brandId);

            if (categoryId > 0)
                productsQuery = productsQuery.Where(p => p.category_id == categoryId);

            var products = await productsQuery.ToListAsync();

            var imageFolder = Server.MapPath("~/Content/Images/");
            var brandImages = new Dictionary<string, string>();

            foreach (var brand in db.brands)
            {
                var prefix = brand.brand_name;
                // Find all images that start with the brand name
                var files = Directory.GetFiles(imageFolder, prefix + "*.jpeg")
                    .ToList();

                if (files.Any())
                {
                    // Pick one randomly
                    var random = new Random();
                    var chosenFile = files[random.Next(files.Count)];
                    brandImages[brand.brand_name] = Path.GetFileName(chosenFile);
                }
            }

            var model = new StaffCustomerProductViewModel
            {
                Staffs = pagedStaffs,
                Customers = pagedCustomers,
                Products = products,
                StaffPageNumber = staffPage,
                StaffTotalPages = totalPages,
                StaffSales = staffSales,
                CustomerPageNumber = customerPage,
                CustomerTotalPages = customerTotalPages,
                CustomerPurchases = customerPurchases

            };

            ViewBag.StoreList = await db.stores.OrderBy(s => s.store_name).ToListAsync();
            ViewBag.StreetList = await db.customers.Select(c => c.street).Distinct().ToListAsync();
            ViewBag.CityList = await db.customers.Select(c => c.city).Distinct().ToListAsync();
            ViewBag.StateList = await db.customers.Select(c => c.state).Distinct().ToListAsync();
            ViewBag.BrandList = await db.brands.ToListAsync();
            ViewBag.CategoryList = await db.categories.ToListAsync();
            ViewBag.BrandList = await db.brands.OrderBy(b => b.brand_name).ToListAsync();
            ViewBag.CategoryList = await db.categories.OrderBy(c => c.category_name).ToListAsync();
            ViewBag.BrandImages = brandImages;


            return View(model);
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }

        



        public ActionResult Product()
        {
            return View();
        }
    }
}