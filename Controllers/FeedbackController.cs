using E_project.Models;
using Microsoft.AspNetCore.Mvc;

public class FeedbackController : Controller
{
    private readonly MyDbContext _context;

    public FeedbackController(MyDbContext context)
    {
        _context = context;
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
            _context.Feedbacks.Add(feedback);
            _context.SaveChanges();
            return RedirectToAction("ThankYou");
        }
        return View(feedback);
    }

    // Thank You Page
    public IActionResult ThankYou()
    {
        return View();
    }

    // Admin View (Optional)
    public IActionResult Index()
    {
        var feedbackList = _context.Feedbacks.ToList();
        return View(feedbackList);
    }
}
