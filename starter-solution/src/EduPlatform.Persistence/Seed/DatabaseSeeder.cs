using Bogus;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Enrollment;
using EduPlatform.Domain.Play;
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
        await SeedPuzzlesAsync(ct);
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

    /// <summary>
    /// DecodeHall DH-1: six global practice drills (admin) and two drills on a course student1 is
    /// enrolled in (instructor). Expected outputs were traced by hand: nothing is executed.
    /// Runs once — skipped when any puzzle exists.
    /// </summary>
    private async Task SeedPuzzlesAsync(CancellationToken ct)
    {
        if (await _db.Puzzles.IgnoreQueryFilters().AnyAsync(ct)) return;

        var admin = await _users.FindByEmailAsync("admin@eduplatform.dev");
        var instructor = await _users.FindByEmailAsync("instructor@eduplatform.dev");
        var student1 = await _users.FindByEmailAsync("student1@eduplatform.dev");
        if (admin is null || instructor is null) return;

        Puzzle Text(Guid author, Guid? course, string title, string lang, string topic, int diff, string code, string expected, string why) =>
            Puzzle.CreateGuessOutput(author, course, title, "What does this print?", code, lang, topic, diff,
                AnswerMode.ExactText, expected, null, why);
        Puzzle Choice(Guid author, Guid? course, string title, string lang, string topic, int diff, string code, string expected, string[] choices, string why) =>
            Puzzle.CreateGuessOutput(author, course, title, "What does this print?", code, lang, topic, diff,
                AnswerMode.Choice, expected, choices, why);

        var puzzles = new List<Puzzle>
        {
            Text(admin.Id, null, "Slicing the evens", "python", "slicing", 2,
                "def f(xs):\n    return [x for x in xs if x % 2 == 0][1:]\n\nprint(f([1, 2, 3, 4, 5, 6]))",
                "[4, 6]",
                "The comprehension keeps [2, 4, 6]; the slice [1:] drops the first element."),
            Text(admin.Id, null, "The bucket that remembers", "python", "default-arguments", 3,
                "def add(item, bucket=[]):\n    bucket.append(item)\n    return bucket\n\nadd(1)\nprint(add(2))",
                "[1, 2]",
                "A default value is evaluated once, when the function is defined. Both calls append to the same list."),
            Choice(admin.Id, null, "Loose equality", "javascript", "type-coercion", 3,
                "console.log([0 == \"\", null == undefined, NaN == NaN].join(\" \"));",
                "true true false",
                new[] { "true true false", "false true false", "true false false", "true true true" },
                "\"\" coerces to 0; null and undefined are loosely equal only to each other; NaN is never equal to anything, itself included."),
            Choice(admin.Id, null, "Counting with NULL", "sql", "null-propagation", 3,
                "SELECT COUNT(*), COUNT(score), SUM(score) + NULL\nFROM (VALUES (10), (NULL), (5)) AS t(score);",
                "3 | 2 | NULL",
                new[] { "3 | 2 | NULL", "3 | 3 | 15", "2 | 2 | 15", "3 | 2 | 15" },
                "COUNT(*) counts rows; COUNT(col) skips NULLs; any arithmetic with NULL is NULL."),
            Text(admin.Id, null, "Late-binding lambdas", "python", "closures", 4,
                "fns = [lambda: i for i in range(3)]\nprint([f() for f in fns])",
                "[2, 2, 2]",
                "Each lambda looks up i when it is called, after the loop has finished with i == 2."),
            Text(admin.Id, null, "Seven halves", "csharp", "integer-division", 2,
                "int a = 7, b = 2;\ndouble c = a / b;\nConsole.WriteLine(c);",
                "3",
                "a / b is integer division (3) before the conversion to double; 3.0 prints as 3."),
        };

        var course = student1 is null ? null : await _db.Enrollments
            .Where(e => e.StudentId == student1.Id && e.Status != EnrollmentStatus.Cancelled)
            .Join(_db.Courses, e => e.CourseId, c => c.Id, (e, c) => c)
            .Where(c => c.InstructorId == instructor.Id)
            .OrderBy(c => c.Title)
            .FirstOrDefaultAsync(ct);
        if (course is not null)
        {
            puzzles.Add(Text(instructor.Id, course.Id, "Summing a range", "python", "loops", 1,
                "total = 0\nfor i in range(1, 5):\n    total += i\nprint(total)",
                "10",
                "range(1, 5) stops before 5: 1 + 2 + 3 + 4."));
            puzzles.Add(Text(instructor.Id, course.Id, "Sorting numbers", "javascript", "sorting", 3,
                "console.log([10, 9, 1, 2].sort().join(\",\"));",
                "1,10,2,9",
                "Without a compare function, sort() compares elements as strings."));
        }

        foreach (var p in puzzles) p.Publish();
        await _db.Puzzles.AddRangeAsync(puzzles, ct);
        await _db.SaveChangesAsync(ct);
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
