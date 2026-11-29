using Bogus;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Enrollment;
using EduPlatform.Infrastructure.Identity;
using EduPlatform.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduPlatform.Persistence.Seed;

public class DatabaseSeeder
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<ApplicationRole> _roles;

    public DatabaseSeeder(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        RoleManager<ApplicationRole> roles)
    {
        _db = db;
        _users = users;
        _roles = roles;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await _db.Database.MigrateAsync(ct);
        await SeedCategoriesAsync(ct);
        await SeedInstructorAsync(ct);
        await SeedCoursesAsync(ct);
        await _db.SaveChangesAsync(ct);
        await SeedDemoActivityAsync(ct);
    }

    /// <summary>
    /// Ch.20 §20.8: demo students, ~60 enrollments spread over the last 4 weeks (so the admin
    /// enrollments chart has bars) and one course waiting for admin review.
    /// Runs once — skipped when the demo students already exist.
    /// </summary>
    private async Task SeedDemoActivityAsync(CancellationToken ct)
    {
        if (await _users.FindByEmailAsync("student1@eduplatform.dev") is not null) return;

        await EnsureRoleAsync("Student", "Learner", ct);
        var faker = new Faker { Random = new Randomizer(2026) };

        var students = new List<ApplicationUser>();
        for (var i = 1; i <= 8; i++)
        {
            var student = new ApplicationUser
            {
                UserName = $"student{i}@eduplatform.dev",
                Email = $"student{i}@eduplatform.dev",
                FullName = faker.Name.FullName(),
                EmailConfirmed = true,
            };
            EnsureIdentitySuccess(await _users.CreateAsync(student, "Student123!"), "create demo student");
            EnsureIdentitySuccess(await _users.AddToRoleAsync(student, "Student"), "assign Student role");
            students.Add(student);
        }

        var courses = await _db.Courses.Where(c => c.Status == CourseStatus.Published).ToListAsync(ct);
        var enrollments = new List<(Enrollment Enrollment, int DaysAgo)>();
        foreach (var student in students)
        {
            foreach (var course in faker.PickRandom(courses, Math.Min(8, courses.Count)))
            {
                var enrollment = Enrollment.Enroll(course.Id, student.Id);
                enrollment.ClearDomainEvents(); // seed data: no handlers should fire
                course.IncrementEnrollment();
                enrollments.Add((enrollment, faker.Random.Int(0, 27)));
            }
        }
        await _db.Enrollments.AddRangeAsync(enrollments.Select(e => e.Enrollment), ct);

        // One submitted course so the admin "Pending approvals" flow can be tried immediately.
        var instructor = await _users.FindByEmailAsync("instructor@eduplatform.dev");
        var category = await _db.Categories.OrderBy(c => c.DisplayOrder).FirstAsync(ct);
        var pending = Course.Create(
            new CourseSlug("domain-driven-design-in-practice"),
            "Domain-Driven Design in Practice",
            "Aggregates, value objects and bounded contexts, applied to a real LMS.",
            new Money(59m, "USD"),
            category.Id,
            instructor!.Id);
        pending.AddLesson("Why DDD?", 0, "# Why DDD?");
        pending.AddLesson("Aggregates", 1, "# Aggregates");
        pending.SubmitForReview();
        await _db.Courses.AddAsync(pending, ct);

        await _db.SaveChangesAsync(ct);

        // Enroll() stamps "now"; backdate so the 30-day chart shows a spread.
        foreach (var (enrollment, daysAgo) in enrollments)
        {
            var when = DateTime.UtcNow.AddDays(-daysAgo);
            await _db.Enrollments.Where(e => e.Id == enrollment.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.EnrolledAtUtc, when), ct);
        }
    }

    private async Task SeedCategoriesAsync(CancellationToken ct)
    {
        if (await _db.Categories.AnyAsync(ct)) return;

        var categories = new[]
        {
            Category.Create("IT & Software", "it-software", "#F8BBD0", 1),
            Category.Create("Media Training", "media-training", "#FFE0B2", 2),
            Category.Create("Business", "business", "#D1C4E9", 3),
            Category.Create("Interior", "interior", "#C8E6C9", 4),
        };

        await _db.Categories.AddRangeAsync(categories, ct);
    }

    private async Task SeedInstructorAsync(CancellationToken ct)
    {
        await EnsureRoleAsync("Instructor", "Course instructor", ct);
        await EnsureRoleAsync("Admin", "Platform administrator", ct);

        var instructor = await _users.FindByEmailAsync("instructor@eduplatform.dev");
        if (instructor is null)
        {
            instructor = new ApplicationUser
            {
                UserName = "instructor@eduplatform.dev",
                Email = "instructor@eduplatform.dev",
                FullName = "Annette Black",
                EmailConfirmed = true,
                FriendsCount = 274,
                ActivityMinutesThisWeek = 210,
            };
            var createInstructor = await _users.CreateAsync(instructor, "Instructor123!");
            EnsureIdentitySuccess(createInstructor, "create instructor");
        }
        if (!await _users.IsInRoleAsync(instructor, "Instructor"))
        {
            var assignInstructorRole = await _users.AddToRoleAsync(instructor, "Instructor");
            EnsureIdentitySuccess(assignInstructorRole, "assign Instructor role");
        }

        var admin = await _users.FindByEmailAsync("admin@eduplatform.dev");
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = "admin@eduplatform.dev",
                Email = "admin@eduplatform.dev",
                FullName = "Adam Admin",
                EmailConfirmed = true,
            };
            var createAdmin = await _users.CreateAsync(admin, "Admin123!");
            EnsureIdentitySuccess(createAdmin, "create admin");
        }
        if (!await _users.IsInRoleAsync(admin, "Admin"))
        {
            var assignAdminRole = await _users.AddToRoleAsync(admin, "Admin");
            EnsureIdentitySuccess(assignAdminRole, "assign Admin role");
        }
    }

    private async Task EnsureRoleAsync(string roleName, string description, CancellationToken ct)
    {
        if (await _roles.RoleExistsAsync(roleName)) return;

        var result = await _roles.CreateAsync(new ApplicationRole
        {
            Name = roleName,
            Description = description,
        });
        EnsureIdentitySuccess(result, $"create {roleName} role");
    }

    private static void EnsureIdentitySuccess(IdentityResult result, string operation)
    {
        if (result.Succeeded) return;

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Failed to {operation}: {errors}");
    }

    private async Task SeedCoursesAsync(CancellationToken ct)
    {
        if (await _db.Courses.IgnoreQueryFilters().AnyAsync(ct)) return;

        var instructor = await _db.Users.FirstAsync(u => u.Email == "instructor@eduplatform.dev", ct);
        var categories = await _db.Categories.ToDictionaryAsync(c => c.Slug, ct);

        var courseFaker = new Faker<Course>()
            .CustomInstantiator(f =>
            {
                var categorySlug = f.PickRandom("it-software", "media-training", "business", "interior");
                var title = f.Commerce.ProductName();
                var slug = string.Join('-',
                    title.ToLowerInvariant()
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(word => word.Trim('?', '!', '.', ',')));
                var course = Course.Create(
                    slug: new CourseSlug(slug),
                    title: title,
                    description: f.Lorem.Sentence(20),
                    price: new Money(f.Random.Decimal(19.99m, 199.99m), "USD"),
                    categoryId: categories[categorySlug].Id,
                    instructorId: instructor.Id);
                course.AddLesson(
                    f.Commerce.ProductName(),
                    0,
                    f.Lorem.Paragraph());
                course.Publish();
                return course;
            });

        var courses = courseFaker.Generate(40);
        await _db.Courses.AddRangeAsync(courses, ct);
    }
}
