# Patterns map — Ch.22 claims checked against this codebase

> Companion to `chapters/22-design-patterns-catalog.md`. Every row was checked by searching the
> source (2026-11-29, after Ch.21). Paths are relative to `starter-solution/src/`.
> ✅ = used as the chapter describes · ⚠️ = present but differs · ❌ = not in the code

## 1. §22.1 table, verified

| Pattern | Status | Where it actually lives | Note |
|---------|--------|-------------------------|------|
| Adapter | ❌ | `EduPlatform.Application/Common/Interfaces/IPaymentService.cs` | Interface only; no Stripe implementation, nothing calls it. Enrollment is free. |
| Aggregate | ✅ | `EduPlatform.Domain/Courses/Course.cs` (`AddLesson`, `UpdateLesson`, `RemoveLesson`) | Lessons only change through `Course`. |
| Command (CQRS) | ✅ | `EduPlatform.Application/Enrollment/Commands/EnrollCourse/*` and every `*Command.cs` | |
| Decorator | ✅ | `EduPlatform.Application/Common/Behaviors/*` | Logging → Validation → Caching → Transaction → AdminAudit → UnhandledException. `ValidationBehavior` is wired but **no validators are registered in DI**, so it never runs (fix planned for Ch.23). |
| Domain Event | ✅ | `EduPlatform.Domain/Courses/Events/CourseEvents.cs`, `EduPlatform.Domain/Reviews/Events/ReviewEvents.cs` | Dispatched in `EduPlatform.Persistence/Repositories/UnitOfWork.cs` after `SaveChanges`. |
| Factory Method | ✅ | `Course.Create(...)`, `Enrollment.Enroll(...)`, `Review.Create(...)` | Constructors are private. |
| Mediator | ✅ | MediatR — every controller injects `IMediator` only | |
| Observer (via events) | ✅ | `EduPlatform.Application/Reviews/EventHandlers/ReviewAddedEventHandler.cs`, `Enrollment/EventHandlers/StudentEnrolledEventHandler.cs` | |
| Repository | ✅ | `EduPlatform.Application/Common/Interfaces.cs` → `EduPlatform.Persistence/Repositories/Repository.cs` | |
| Singleton | ✅ | `EduPlatform.Web/Program.cs` — `AddSingleton<ICacheService, …>` | |
| Specification | ⚠️ | `EduPlatform.Application/*/Specifications/*` | Pattern is used everywhere, but the two specs the chapter names (`PopularCourseCardsSpec`, `CoursesByCategorySpec`) are **dead code**. The home page uses `PopularCourseCardsByCategorySpec` / `PopularCoursesSpec`. |
| State | ✅ | `EduPlatform.Domain/Enrollment/Enrollment.cs` (`EnrollmentStatus`), `Course.cs` (`Draft → PendingReview → Published → Archived`, Ch.20) | |
| Strategy | ⚠️ | `ICacheService` → `EduPlatform.Infrastructure/Caching/MemoryCacheService.cs` / `SqlServerDistributedCacheService.cs`, picked by config in `Program.cs` | The table names `IWeeklyActivityService`, which now has one implementation. The cache is the real Strategy. |
| Unit of Work | ✅ | `EduPlatform.Persistence/Repositories/UnitOfWork.cs`, driven by `TransactionBehavior` | |
| Value Object | ✅ | `EduPlatform.Domain/Courses/CourseSlug.cs`, `Common/Money.cs`, `Reviews/RatingScore.cs` | |

**Extra patterns the chapter doesn't list:**
- **Read model / materialized view:** `CategoryStat` plus `CategoryStatsRefresher` (Ch.20).
- **Template method via attribute:** `[Cached(Key="…:{UserId}")]` templates (Ch.21).
- **Marker interface:** `IAdminCommand` (Ch.20).

## 2. Interfaces in `Application/Common/Interfaces*` (exercise part 1)

| Interface | Pattern | Alternative | When you'd switch |
|-----------|---------|-------------|-------------------|
| `IReadRepository<T>` / `IRepository<T>` | Repository + ISP split | `DbSet<T>` in handlers | Small internal tool with no unit tests |
| `IUnitOfWork` | Unit of Work | `DbContext.SaveChangesAsync` in each handler | One save per request, no domain events |
| `ICacheService` | Strategy (+ Singleton lifetime) | `IMemoryCache` directly | Never needing a distributed cache |
| `ICurrentUserService` | Adapter over `HttpContext.User` | `IHttpContextAccessor` in handlers | Never — handlers would depend on ASP.NET |
| `IPaymentService` | Adapter (declared only) | Delete it until payments exist (YAGNI) | Now — it has no implementation |
| `IUserLookupService` | Adapter over `UserManager` | Join `AspNetUsers` in specs | When Identity lives in the same DbContext and you accept the coupling |
| `IWeeklyActivityService` | Strategy (one implementation) | Handler upserts `WeeklyActivity` itself | If no second implementation ever appears |

## 3. SOLID: one example and one candidate violation each (exercise part 2 candidates)

| Principle | Follows it | Candidate violation (pick one for `notes.md`) |
|-----------|-----------|----------------------------------------------|
| SRP | `CourseConfiguration` changes only for schema reasons | `UnitOfWork.SaveChangesAsync` saves, translates concurrency errors **and** dispatches events: three reasons to change. Fix: an EF `SaveChangesInterceptor` for dispatch. |
| OCP | New cache provider = new class + one DI line | `CachingBehavior.TryBuildKey` hard-codes the `{UserId}` placeholder; a `{TenantId}` would need an edit. Fix: `ICacheKeyPlaceholder` strategies. |
| LSP | `Repository<T>` and NSubstitute fakes both satisfy `IRepository<T>` | `IPaymentService` has no implementation; any substitute would have to invent the contract. |
| ISP | `IReadRepository<T>` keeps query handlers from writing | `IRepository<T>.GetByIdAsync` cannot include children, so handlers mix it with specs. |
| DIP | Handlers depend on `IRepository<T>` | `Persistence/Admin/AdminQueryHandlers.cs` uses `ApplicationDbContext` directly. This is a **deliberate** violation (raw SQL reporting, Ch.20), not an accident. |

## 4. Next feature (exercise part 3)

The next feature is **DecodeHall** (`creative_feature.md`). The patterns it will use, and the alternatives
rejected, are in `tasks/decodehall-roadmap.md` §4.
