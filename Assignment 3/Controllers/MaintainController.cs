using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.Threading.Tasks;
using System.IO;
using Assignment_3.Models;

namespace Assignment_3.Controllers
{
    public class MaintainController : Controller
    {
        private BikeStoresEntities1 db = new BikeStoresEntities1();
        public async Task<ActionResult> Maintain(int? staffId = null, int? customerId = null, int? productId = null, int staffPage = 1, int customerPage = 1, int brandId = 0, int categoryId = 0)
        {


            staffs selectedStaff = null;
            if (staffId.HasValue)
            {
                selectedStaff = await db.staffs.FindAsync(staffId.Value);
            }

            customers selectedCustomer = null;
            if (customerId.HasValue)
            {
                selectedCustomer = await db.customers.FindAsync(customerId.Value);
            }

            products selectedProduct = null;
            if (productId.HasValue && productId.Value != 0)
            {
                selectedProduct = await db.products.FindAsync(productId.Value);
            }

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
                CustomerPurchases = customerPurchases,
                SelectedStaff = selectedStaff,
                SelectedCustomer = selectedCustomer,
                SelectedProduct = selectedProduct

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
            ViewBag.AllStaffs = await db.staffs.OrderBy(s => s.first_name).ThenBy(s => s.last_name).ToListAsync();
            ViewBag.AllCustomers = await db.customers.OrderBy(c => c.first_name).ThenBy(c => c.last_name).ToListAsync();
            ViewBag.ProductList = await db.products.OrderBy(p => p.product_name).ToListAsync();


            return View(model);
        }


        [HttpPost]
        public async Task<ActionResult> EditStaff(int staff_id, string first_name, string last_name, string email, string phone, byte active, int store_id, int? manager_id)
        {
            var staff = await db.staffs.FindAsync(staff_id);
            if (staff != null)
            {
                staff.first_name = first_name;
                staff.last_name = last_name;
                staff.email = email;
                staff.phone = phone;
                staff.active = active;
                staff.store_id = store_id;
                staff.manager_id = manager_id;
                await db.SaveChangesAsync();
            }
            // Redirect back to Maintain, keeping the selected staff
            return RedirectToAction("Maintain", new { staffId = staff_id });
        }


        [HttpPost]
        public async Task<ActionResult> DeleteStaff(int staff_id)
        {
            var staff = await db.staffs.FindAsync(staff_id);
            if (staff != null)
            {
                db.staffs.Remove(staff);
                await db.SaveChangesAsync();
            }
            // Redirect to Maintain page (no staff selected)
            return RedirectToAction("Maintain");
        }


        [HttpPost]
        public async Task<ActionResult> EditCustomer(
    int customer_id,
    string first_name,
    string last_name,
    string email,
    string phone,
    string street,
    string city,
    string state,
    string zip_code)
        {
            var customer = await db.customers.FindAsync(customer_id);
            if (customer != null)
            {
                customer.first_name = first_name;
                customer.last_name = last_name;
                customer.email = email;
                customer.phone = phone;
                customer.street = street;
                customer.city = city;
                customer.state = state;
                customer.zip_code = zip_code;
                await db.SaveChangesAsync();
            }
            // Redirect back to Maintain, keeping the selected customer
            return RedirectToAction("Maintain", new { customerId = customer_id });
        }

        [HttpPost]
        public async Task<ActionResult> DeleteCustomer(int customer_id)
        {
            var customer = await db.customers.FindAsync(customer_id);
            if (customer != null)
            {
                db.customers.Remove(customer);
                await db.SaveChangesAsync();
            }
            // Redirect to Maintain page (no customer selected)
            return RedirectToAction("Maintain");
        }

        [HttpPost]
        public async Task<ActionResult> EditProduct(
    int product_id,
    string product_name,
    int brand_id,
    int category_id,
    short model_year,
    decimal list_price)
        {
            var product = await db.products.FindAsync(product_id);
            if (product != null)
            {
                product.product_name = product_name;
                product.brand_id = brand_id;
                product.category_id = category_id;
                product.model_year = model_year;
                product.list_price = list_price;
                await db.SaveChangesAsync();
            }
            // Redirect back to Maintain, keeping the selected product
            return RedirectToAction("Maintain", new { productId = product_id });
        }

        [HttpPost]
        public async Task<ActionResult> DeleteProduct(int product_id)
        {
            var product = await db.products.FindAsync(product_id);
            if (product != null)
            {
                db.products.Remove(product);
                await db.SaveChangesAsync();
            }
            // Redirect to Maintain page (no product selected)
            return RedirectToAction("Maintain");
        }

    }
}