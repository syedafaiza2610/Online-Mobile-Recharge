using E_project.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace E_project.Controllers
{
    public class HomeController : Controller
    {
        private readonly MyDbContext db;
        public HomeController(MyDbContext context)
        {
            db = context;
        }


        

        // ================= SIGNUP =================
        public IActionResult Signup()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Signup(User u)
        {
            if (!ModelState.IsValid)
                return View(u);

            u.CreatedDate = DateTime.Now;

            db.Users.Add(u);
            db.SaveChanges();

            return RedirectToAction("Login");
        }

        // ================= LOGIN =================
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string MobileNumber, string Password)
        {
            // ? Special Admin Check
            if (MobileNumber == "0000000000" && Password == "admin123")
            {
                HttpContext.Session.SetString("IsAdmin", "true");
                return RedirectToAction("Dashboard", "Home");
            }

            var user = db.Users
                .FirstOrDefault(x => x.MobileNumber == MobileNumber && x.Password == Password);

            if (user != null)
            {
                HttpContext.Session.SetInt32("UserId", user.UserId);
                return RedirectToAction("Index");
            }

            ViewBag.Error = "Invalid Mobile or Password";
            return View();
        }


        // ================= MY ACCOUNT =================
        public IActionResult MyAccount()
        {
            int? id = HttpContext.Session.GetInt32("UserId");

            if (id == null)
                return RedirectToAction("Login");

            var user = db.Users.Find(id);
            return View(user);
        }

        // ================= UPDATE ACCOUNT =================
        [HttpPost]
        public IActionResult UpdateAccount(User u)
        {
            var oldUser = db.Users.Find(u.UserId);

            if (oldUser == null)
                return RedirectToAction("Login");

            oldUser.FullName = u.FullName ?? "";
            oldUser.Email = u.Email ?? "";
            oldUser.DoNotDisturb = u.DoNotDisturb;
            oldUser.CallerTune = u.CallerTune ?? "";

            db.SaveChanges();

            return RedirectToAction("MyAccount");
        }

        // ================= CHANGE PASSWORD =================
        public IActionResult ChangePassword()
        {
            int? id = HttpContext.Session.GetInt32("UserId");
            if (id == null)
                return RedirectToAction("Login");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(string CurrentPassword, string NewPassword, string ConfirmPassword)
        {
            int? id = HttpContext.Session.GetInt32("UserId");
            if (id == null)
                return RedirectToAction("Login");

            if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrEmpty(NewPassword) || string.IsNullOrEmpty(ConfirmPassword))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            if (NewPassword != ConfirmPassword)
            {
                ViewBag.Error = "New password and confirmation password do not match.";
                return View();
            }

            var user = db.Users.Find(id);
            if (user == null)
                return RedirectToAction("Login");

            if (user.Password != CurrentPassword)
            {
                ViewBag.Error = "Incorrect current password.";
                return View();
            }

            user.Password = NewPassword;
            db.SaveChanges();

            TempData["SuccessMessage"] = "Password updated successfully.";
            return RedirectToAction("MyAccount");
        }

        // ================= LOGOUT =================
        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }


        // Admin Dashboard
        public IActionResult Dashboard()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login");
            }

            ViewBag.ActiveTab = HttpContext.Request.Query["tab"].ToString();
            if (string.IsNullOrEmpty(ViewBag.ActiveTab))
            {
                ViewBag.ActiveTab = "overview";
            }

            var model = new DashboardViewModel
            {
                TotalUsers = db.Users.Count(),
                TotalRecharges = db.Transactions.Count(t => t.TransactionType == "Recharge"),
                TotalBills = db.PostPaidBills.Count(),
                TotalFeedbacks = db.Feedbacks.Count(),

                RecentUsers = db.Users
                    .OrderByDescending(u => u.UserId)
                    .Take(5)
                    .Select(u => new User
                    {
                        UserId = u.UserId,
                        FullName = u.FullName ?? "",
                        Email = u.Email ?? "",
                        MobileNumber = u.MobileNumber ?? ""
                    })
                    .ToList(),

                RecentTransactions = db.Transactions
                    .OrderByDescending(t => t.TransactionDate)
                    .Take(5)
                    .Select(t => new Transaction
                    {
                        TransactionId = t.TransactionId,
                        MobileNumber = t.MobileNumber,
                        Amount = t.Amount,
                        TransactionType = t.TransactionType ?? "",
                        TransactionDate = t.TransactionDate
                    })
                    .ToList(),

                RecentContacts = db.ContactUss
                    .OrderByDescending(c => c.ContactId)
                    .Take(5)
                    .Select(c => new ContactUs
                    {
                        ContactId = c.ContactId,
                        Address = c.Address ?? "",
                        PhoneNumber = c.PhoneNumber ?? "",
                        Email = c.Email ?? "",
                        Message = c.Message ?? ""
                    })
                    .ToList()
            };

            // Loading all tables for View
            ViewBag.AllUsers = db.Users.OrderByDescending(u => u.UserId).ToList();
            ViewBag.AllPlans = db.RechargePlans.OrderBy(p => p.Amount).ToList();
            ViewBag.AllTransactions = db.Transactions.Include(t => t.RechargePlan).OrderByDescending(t => t.TransactionDate).ToList();

            ViewBag.AllRecharges = db.Transactions
                .Where(t => t.TransactionType == "Recharge")
                .OrderByDescending(t => t.TransactionDate)
                .ToList();

            ViewBag.AllBills = db.PostPaidBills
                .OrderByDescending(b => b.BillDate)
                .ToList();

            ViewBag.AllFeedbacks = db.Feedbacks
                .OrderByDescending(f => f.FeedbackDate)
                .ToList();

            ViewBag.AllContacts = db.ContactUss
                .OrderByDescending(c => c.ContactId)
                .ToList();

            return View(model);
        }

        // ================= ADMIN CRUD OPERATIONS =================

        // --- Users CRUD ---
        [HttpPost]
        public IActionResult AdminAddUser(User u)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            if (string.IsNullOrEmpty(u.MobileNumber) || u.MobileNumber.Length != 10)
            {
                TempData["Error"] = "Mobile Number must be exactly 10 digits.";
                return RedirectToAction("Dashboard", new { tab = "users" });
            }
            if (string.IsNullOrEmpty(u.Password))
            {
                TempData["Error"] = "Password is required.";
                return RedirectToAction("Dashboard", new { tab = "users" });
            }

            u.CreatedDate = DateTime.Now;
            db.Users.Add(u);
            db.SaveChanges();
            TempData["Success"] = "User added successfully.";
            return RedirectToAction("Dashboard", new { tab = "users" });
        }

        [HttpPost]
        public IActionResult AdminEditUser(User u)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var existing = db.Users.Find(u.UserId);
            if (existing == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction("Dashboard", new { tab = "users" });
            }

            if (string.IsNullOrEmpty(u.MobileNumber) || u.MobileNumber.Length != 10)
            {
                TempData["Error"] = "Mobile Number must be exactly 10 digits.";
                return RedirectToAction("Dashboard", new { tab = "users" });
            }

            existing.MobileNumber = u.MobileNumber;
            if (!string.IsNullOrEmpty(u.Password))
            {
                existing.Password = u.Password;
            }
            existing.FullName = u.FullName ?? "";
            existing.Email = u.Email ?? "";
            existing.DoNotDisturb = u.DoNotDisturb;
            existing.CallerTune = u.CallerTune ?? "";

            db.SaveChanges();
            TempData["Success"] = "User updated successfully.";
            return RedirectToAction("Dashboard", new { tab = "users" });
        }

        [HttpPost]
        public IActionResult AdminDeleteUser(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var u = db.Users.Find(id);
            if (u != null)
            {
                db.Users.Remove(u);
                db.SaveChanges();
                TempData["Success"] = "User deleted successfully.";
            }
            else
            {
                TempData["Error"] = "User not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "users" });
        }

        // --- Recharge Plans CRUD ---
        [HttpPost]
        public IActionResult AdminAddPlan(RechargePlan p)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            if (string.IsNullOrEmpty(p.PlanType) || p.Amount <= 0 || string.IsNullOrEmpty(p.Validity))
            {
                TempData["Error"] = "Please fill in all required fields. Amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "plans" });
            }

            db.RechargePlans.Add(p);
            db.SaveChanges();
            TempData["Success"] = "Recharge Plan added successfully.";
            return RedirectToAction("Dashboard", new { tab = "plans" });
        }

        [HttpPost]
        public IActionResult AdminEditPlan(RechargePlan p)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var existing = db.RechargePlans.Find(p.PlanId);
            if (existing == null)
            {
                TempData["Error"] = "Recharge Plan not found.";
                return RedirectToAction("Dashboard", new { tab = "plans" });
            }

            if (string.IsNullOrEmpty(p.PlanType) || p.Amount <= 0 || string.IsNullOrEmpty(p.Validity))
            {
                TempData["Error"] = "Please fill in all required fields. Amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "plans" });
            }

            existing.PlanType = p.PlanType;
            existing.Amount = p.Amount;
            existing.Description = p.Description ?? "";
            existing.Validity = p.Validity;

            db.SaveChanges();
            TempData["Success"] = "Recharge Plan updated successfully.";
            return RedirectToAction("Dashboard", new { tab = "plans" });
        }

        [HttpPost]
        public IActionResult AdminDeletePlan(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var p = db.RechargePlans.Find(id);
            if (p != null)
            {
                var txs = db.Transactions.Where(t => t.RechargePlanId == id).ToList();
                foreach (var t in txs)
                {
                    t.RechargePlanId = null;
                }
                db.RechargePlans.Remove(p);
                db.SaveChanges();
                TempData["Success"] = "Recharge Plan deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Recharge Plan not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "plans" });
        }

        // --- Transactions CRUD ---
        [HttpPost]
        public IActionResult AdminAddTransaction(Transaction t)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            if (string.IsNullOrEmpty(t.MobileNumber) || t.MobileNumber.Length != 10 || t.Amount <= 0)
            {
                TempData["Error"] = "Mobile must be 10 digits and amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "transactions" });
            }

            t.TransactionDate = t.TransactionDate == default ? DateTime.Now : t.TransactionDate;
            t.ReferenceNumber = string.IsNullOrEmpty(t.ReferenceNumber) ? "TXN" + new Random().Next(100000, 999999) : t.ReferenceNumber;
            t.TransactionType = string.IsNullOrEmpty(t.TransactionType) ? "Recharge" : t.TransactionType;
            t.PaymentStatus = string.IsNullOrEmpty(t.PaymentStatus) ? "Success" : t.PaymentStatus;

            if (t.RechargePlanId == 0) t.RechargePlanId = null;

            db.Transactions.Add(t);
            db.SaveChanges();
            TempData["Success"] = "Transaction recorded successfully.";
            return RedirectToAction("Dashboard", new { tab = "transactions" });
        }

        [HttpPost]
        public IActionResult AdminEditTransaction(Transaction t)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var existing = db.Transactions.Find(t.TransactionId);
            if (existing == null)
            {
                TempData["Error"] = "Transaction not found.";
                return RedirectToAction("Dashboard", new { tab = "transactions" });
            }

            if (string.IsNullOrEmpty(t.MobileNumber) || t.MobileNumber.Length != 10 || t.Amount <= 0)
            {
                TempData["Error"] = "Mobile must be 10 digits and amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "transactions" });
            }

            existing.MobileNumber = t.MobileNumber;
            existing.Amount = t.Amount;
            existing.TransactionType = t.TransactionType ?? "Recharge";
            existing.TransactionDate = t.TransactionDate;
            existing.PaymentStatus = t.PaymentStatus ?? "Success";
            existing.ReferenceNumber = t.ReferenceNumber ?? "TXN" + new Random().Next(100000, 999999);
            existing.RechargePlanId = t.RechargePlanId == 0 ? null : t.RechargePlanId;

            db.SaveChanges();
            TempData["Success"] = "Transaction updated successfully.";
            return RedirectToAction("Dashboard", new { tab = "transactions" });
        }

        [HttpPost]
        public IActionResult AdminDeleteTransaction(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var t = db.Transactions.Find(id);
            if (t != null)
            {
                db.Transactions.Remove(t);
                db.SaveChanges();
                TempData["Success"] = "Transaction deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Transaction not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "transactions" });
        }

        // --- PostPaid Bills CRUD ---
        [HttpPost]
        public IActionResult AdminAddBill(PostPaidBill b)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            if (string.IsNullOrEmpty(b.MobileNumber) || b.MobileNumber.Length != 10 || b.BillAmount <= 0)
            {
                TempData["Error"] = "Mobile must be 10 digits and bill amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "bills" });
            }

            b.BillDate = b.BillDate == default ? DateTime.Now : b.BillDate;
            b.PaymentDate = b.PaymentDate == default ? DateTime.Now : b.PaymentDate;
            b.PaymentMode = string.IsNullOrEmpty(b.PaymentMode) ? "Online" : b.PaymentMode;

            db.PostPaidBills.Add(b);
            db.SaveChanges();
            TempData["Success"] = "Postpaid Bill added successfully.";
            return RedirectToAction("Dashboard", new { tab = "bills" });
        }

        [HttpPost]
        public IActionResult AdminEditBill(PostPaidBill b)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var existing = db.PostPaidBills.Find(b.BillId);
            if (existing == null)
            {
                TempData["Error"] = "Bill not found.";
                return RedirectToAction("Dashboard", new { tab = "bills" });
            }

            if (string.IsNullOrEmpty(b.MobileNumber) || b.MobileNumber.Length != 10 || b.BillAmount <= 0)
            {
                TempData["Error"] = "Mobile must be 10 digits and bill amount must be greater than 0.";
                return RedirectToAction("Dashboard", new { tab = "bills" });
            }

            existing.MobileNumber = b.MobileNumber;
            existing.BillAmount = b.BillAmount;
            existing.BillDate = b.BillDate;
            existing.PaymentMode = b.PaymentMode ?? "Online";
            existing.IsPaid = b.IsPaid;
            existing.PaymentDate = b.PaymentDate;

            db.SaveChanges();
            TempData["Success"] = "Postpaid Bill updated successfully.";
            return RedirectToAction("Dashboard", new { tab = "bills" });
        }

        [HttpPost]
        public IActionResult AdminDeleteBill(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var b = db.PostPaidBills.Find(id);
            if (b != null)
            {
                db.PostPaidBills.Remove(b);
                db.SaveChanges();
                TempData["Success"] = "Postpaid Bill deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Bill not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "bills" });
        }

        // --- Feedbacks CRUD ---
        [HttpPost]
        public IActionResult AdminDeleteFeedback(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var f = db.Feedbacks.Find(id);
            if (f != null)
            {
                db.Feedbacks.Remove(f);
                db.SaveChanges();
                TempData["Success"] = "Feedback deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Feedback not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "feedbacks" });
        }

        // --- Contact Requests CRUD ---
        [HttpPost]
        public IActionResult AdminDeleteContact(int id)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true") return RedirectToAction("Login");

            var c = db.ContactUss.Find(id);
            if (c != null)
            {
                db.ContactUss.Remove(c);
                db.SaveChanges();
                TempData["Success"] = "Contact request deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Contact request not found.";
            }
            return RedirectToAction("Dashboard", new { tab = "contacts" });
        }


        public IActionResult Index()
        {
            return View();
        }


        // GET: /Home/About
        public IActionResult AboutUs()
        {
            return View();
        }
        // GET: SiteMap
        public IActionResult SiteMap()
        {
            return View();
        }

        // GET: Customer Care
        public IActionResult CustomerCare()
        {
            return View();
        }



        // ? RECHARGE PAGE
        public IActionResult OnlineRecharge()
        {
            var plans = db.RechargePlans.ToList();
            return View(plans);
        }

     
        // ? POST: RECHARGE
        [HttpPost]
        public IActionResult Recharge(string MobileNumber, int RechargePlanId, string PaymentMethod)
        {
            // ?? Safety check
            var plan = db.RechargePlans.FirstOrDefault(p => p.PlanId == RechargePlanId);
            if (plan == null)
            {
                return Content("? Plan not found");
            }

            var transaction = new Transaction
            {
                MobileNumber = MobileNumber,
                RechargePlanId = RechargePlanId,
                Amount = plan.Amount,
                TransactionType = "Recharge",
                TransactionDate = DateTime.Now,
                PaymentStatus = "Success",
                ReferenceNumber = "TXN" + new Random().Next(100000, 999999)
            };

            db.Transactions.Add(transaction);
            db.SaveChanges();

            // ? Redirect after success
            return RedirectToAction("Success", new { id = transaction.TransactionId });
        }

        // ? SUCCESS PAGE RECHARGE
        public IActionResult Success(int id)
        {
            var transaction = db.Transactions
                .Include(t => t.RechargePlan)
                .FirstOrDefault(t => t.TransactionId == id);

            if (transaction == null)
            {
                return RedirectToAction("Index");
            }

            return View(transaction);
        }



        // GET: Feedback Form
        public IActionResult Create()
        {
            return View();
        }

        // POST: Save Feedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Feedback feedback)
        {
            if (ModelState.IsValid)
            {
                db.Feedbacks.Add(feedback);
                db.SaveChanges();
                return RedirectToAction("ThankYou");
            }
            return View(feedback);
        }

        // Thank You Page
        public IActionResult ThankYou()
        {
            return View();
        }
        // GET: BillPayment/PostBillPayment
        public IActionResult PostBillPayment()
        {
            return View();
        }

        // POST: BillPayment/PostBillPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostBillPayment(PostPaidBill model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Set payment status
                    model.IsPaid = true;
                    model.PaymentDate = DateTime.Now;

                    // Add the bill to database
                    db.PostPaidBills.Add(model);
                    await db.SaveChangesAsync();

                    // Generate transaction ID based on BillId
                    string transactionId = GenerateTransactionId(model.BillId);

                    // Store data in TempData to pass to success page
                    TempData["BillId"] = model.BillId;
                    TempData["TransactionId"] = transactionId;
                    TempData["MobileNumber"] = model.MobileNumber;
                    TempData["BillAmount"] = model.BillAmount.ToString("F2");
                    TempData["PaymentMode"] = model.PaymentMode;
                    TempData["BillDate"] = model.BillDate.ToString("MMMM dd, yyyy");
                    TempData["PaymentDateTime"] = model.PaymentDate.ToString("MMMM dd, yyyy") + " at " + model.PaymentDate.ToString("hh:mm tt");

                    // Optional: Send confirmation email/SMS here
                    // await SendConfirmationEmail(model);
                    // await SendConfirmationSMS(model);

                    return RedirectToAction("SuccessPayment");
                }
                catch (DbUpdateException dbEx)
                {
                    // Log database exception
                    // _logger.LogError(dbEx, "Database error while saving payment");
                    ModelState.AddModelError("", "Database error occurred. Please try again.");
                    return View(model);
                }
                catch (Exception ex)
                {
                    // Log general exception
                    // _logger.LogError(ex, "Error processing payment");
                    ModelState.AddModelError("", "An error occurred while processing your payment. Please try again.");
                    return View(model);
                }
            }

            return View(model);
        }

        // GET: BillPayment/SuccessPayment
        public IActionResult SuccessPayment()
        {
            // Check if we have transaction data
            if (TempData["BillId"] == null)
            {
                // If no transaction data, redirect back to payment page
                return RedirectToAction("PostBillPayment");
            }

            // Pass data to view via ViewBag
            ViewBag.BillId = TempData["BillId"]?.ToString() ?? "";
            ViewBag.TransactionId = TempData["TransactionId"]?.ToString() ?? "";
            ViewBag.MobileNumber = TempData["MobileNumber"]?.ToString() ?? "";
            ViewBag.BillAmount = TempData["BillAmount"]?.ToString() ?? "0.00";
            ViewBag.PaymentMode = TempData["PaymentMode"]?.ToString() ?? "";
            ViewBag.BillDate = TempData["BillDate"]?.ToString() ?? "";
            ViewBag.PaymentDateTime = TempData["PaymentDateTime"]?.ToString() ?? "";

            return View();
        }

        // GET: BillPayment/PaymentHistory
        public async Task<IActionResult> PaymentHistory()
        {
            var payments = await db.PostPaidBills
                .Where(p => p.IsPaid == true)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View(payments);
        }

        // GET: BillPayment/PaymentDetails/5
        public async Task<IActionResult> PaymentDetails(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var payment = await db.PostPaidBills
                .FirstOrDefaultAsync(m => m.BillId == id);

            if (payment == null)
            {
                return NotFound();
            }

            ViewBag.TransactionId = GenerateTransactionId(payment.BillId);
            return View(payment);
        }

        // Helper method to generate transaction ID
        private string GenerateTransactionId(int billId)
        {
            // Format: TXN-YEAR-BILLID (padded to 6 digits)
            return $"TXN-{DateTime.Now.Year}-{billId:D6}";
        }

        // Optional: Method to send confirmation email
        private async Task SendConfirmationEmail(PostPaidBill bill)
        {
            // Implement email sending logic here
            // Example using a mail service:
            // await _emailService.SendAsync(
            //     to: userEmail,
            //     subject: "Payment Confirmation",
            //     body: $"Your payment of Rs. {bill.BillAmount} has been processed."
            // );
            await Task.CompletedTask;
        }

        // Optional: Method to send confirmation SMS
        private async Task SendConfirmationSMS(PostPaidBill bill)
        {
            // Implement SMS sending logic here
            // Example:
            // await _smsService.SendAsync(
            //     phoneNumber: bill.MobileNumber,
            //     message: $"Payment of Rs. {bill.BillAmount} confirmed. TXN: {GenerateTransactionId(bill.BillId)}"
            // );
            await Task.CompletedTask;
        }

        // API endpoint to check payment status (optional)
        [HttpGet]
        public async Task<IActionResult> CheckPaymentStatus(int billId)
        {
            var payment = await db.PostPaidBills.FindAsync(billId);

            if (payment == null)
            {
                return NotFound();
            }

            return Json(new
            {
                billId = payment.BillId,
                isPaid = payment.IsPaid,
                paymentDate = payment.PaymentDate,
                amount = payment.BillAmount
            });
        }

        // Delete unpaid bills (optional cleanup)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUnpaidBill(int id)
        {
            var bill = await db.PostPaidBills.FindAsync(id);

            if (bill != null && !bill.IsPaid)
            {
                db.PostPaidBills.Remove(bill);
                await db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(PaymentHistory));
        }


        // GET: Contact Page
        public IActionResult ContactUs()
        {
            return View();
        }

        // POST: Submit Form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ContactUs(ContactUs model)
        {
            if (ModelState.IsValid)
            {
                db.ContactUss.Add(model);  // Correct DbSet
                db.SaveChanges();

                return RedirectToAction("SuccessContact");
            }

            return View(model);
        }

        // Success Page
        public IActionResult SuccessContact()
        {
            return View();
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
            public IActionResult Error()
            {
                return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            }
        }
    }


