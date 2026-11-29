# DecodeHall — Feature Roadmap (after Ch.22)

> Source design: `creative_feature.md`. This file turns it into five phases. Each phase works like a
> chapter: plan → step-by-step implementation → build/test/e2e → **stop**. You test, commit and push,
> then say "continue". Each phase has its own task file: `tasks/dh-01.tasks.md` … `tasks/dh-05.tasks.md`.
>
> "DecodeHall" is the design's placeholder name. In code the area is called **Play**
> (`EduPlatform.Domain/Play`, `Application/Play`, `/play` routes), so a later rename only touches UI text.

## 1. Decisions already made (2026-11-29)

| Decision | Choice |
|----------|--------|
| Order | Ch.22 first, then DH-1 … DH-5. Ch.23–26 come after. |
| Stack | Fit the existing stack: Clean Architecture, CQRS/MediatR, MVC + Razor, SQL Server. **SignalR** for live squad rooms. Timers and lockouts are server timestamps in SQL (no Redis). **No code execution**: instructors author the expected output, checked by normalized exact match or choice. |
| Scope | All five mechanics, phased. |

## 2. How the design maps to this stack

| Design doc (§6) | Here | Why |
|-----------------|------|-----|
| Next.js frontend | Razor views + small vanilla JS modules (like `wizard.js`) | One frontend stack; the tutorial teaches MVC |
| PostgreSQL | SQL Server + EF Core migrations | Existing database |
| Redis live room state + timers | Room state in SQL (`RoomRun`), deadlines as `DateTime` columns checked on every submit; SignalR only *notifies* | One instance is enough for a tutorial. Scale-out needs a Redis SignalR backplane (Ch.25 note). |
| Firecracker sandbox | None. `ExpectedOutput` is authored; "run it" means *reveal the authored output after wagering* | Running untrusted code is a security project of its own |
| Nightly calibration job | `IHostedService` like `CategoryStatsHostedService` (Ch.20) | Pattern already in the codebase |
| YAML room authoring | DH-5: YAML import (YamlDotNet) on top of the form editor from DH-1/DH-3 | Forms first, YAML as a bulk path |

## 3. Phases

| Phase | Mechanics (design §) | What you can do when it's done | Est. |
|-------|----------------------|-------------------------------|------|
| **DH-1** | Confidence Betting (§2.1) + Guess the Output (§2.5), solo | Instructors author output puzzles on their course. Enrolled students wager 1–3 chips, answer, and see points and the revealed output. The header shows total points. | 4–5 h |
| **DH-2** | Bug Hunter (§2.4) + bug taxonomy (§6) | Students click the buggy line, name the bug type, pick the misconception and the fix. Scored 15/10/25/10, with the wager applied to "spot". | 3–4 h |
| **DH-3** | Escape Rooms (§2.3 heists, §4 tiers) | Instructors chain puzzles into a room with a narrative. Wrong answers add noise (lockout + decoy clue). Untimed/Timed/Speedrun modes, Bronze/Silver/Gold badges, rooms unlocked by prerequisites. | 5–6 h |
| **DH-4** | Squads + roles (§2.3, §3) | Instructors form squads of 3–4. Weekly role rotation (Scout/Debugger/Scribe/Captain). A live squad room over SignalR: only the Captain submits, the Debugger can veto, the Scout sees reference notes, the Scribe files the after-action report. Trust meter and silence nudges. | 6–8 h |
| **DH-5** | Scoring & progression (§4), instructor surface (§5), day-in-the-life (§7) | Calibration curve and the five metrics on `/play/me`, an Accuracy + Calibration leaderboard with the "Lucky" badge, a nightly calibration snapshot, and instructor analytics: heatmap, misconceptions, squad health, room-difficulty flags. Also Bug Author at Gold, delta drills, YAML import and a daily streak. | 6–8 h |

Each phase builds on the one before it, so do them in order.

## 4. Patterns (answers Ch.22 §22.5 exercise 3)

| Need | Pattern | Rejected alternative |
|------|---------|----------------------|
| Payout table 1/2/3 chips → +10/−2, +25/−10, +50/−30 | **Value Object** `Wager` + **Strategy** `IPayoutTable` (default table now; per-room tables later) | Constants in the handler: changing the table would mean editing scoring code |
| Checking answers (exact output, choice, ordered sequence) | **Strategy** `IAnswerChecker` per `AnswerMode` | `switch` in the handler (breaks OCP each time a mode is added) |
| Room run lifecycle `InProgress → Escaped / Failed / Abandoned` | **State** on the `RoomRun` aggregate | Boolean flags (`IsDone`, `IsFailed`) allow impossible combinations |
| Badges, points ledger, trust meter react to attempts | **Domain events** + **Observer** handlers (`PuzzleAnsweredEvent`, `RoomEscapedEvent`) | Handler calls badge/ledger services directly (coupling, circular dependencies) |
| Puzzle/room construction with invariants | **Factory Method** (`Puzzle.CreateGuessOutput`, `Room.Create`) | Public setters |
| Leaderboards and the class heatmap | **Read model** refreshed by a hosted service (like `CategoryStat`) + **Specification** | Live `GROUP BY` on every page view |
| Squad roles change weekly | Pure function `RoleRotation.For(week, members)` (no stored state to drift) | A stored role per member, updated by a cron job |
| Live squad room | **Mediator** (commands stay authoritative) + SignalR as a **notification** channel | Hub methods that mutate state directly; that would bypass validation, transactions and audit |

## 5. Data model sketch (grows phase by phase)

```
Play/
  Puzzle (aggregate)        Id, CourseId?, AuthorId, Kind{GuessOutput, BugHunt, Choice, Sequence},
                            Title, Prompt(md), Code, Language, Topic, Difficulty(1-5),
                            AnswerMode{ExactText, Choice, Sequence}, ExpectedAnswer, Choices[],
                            Explanation(md), Status{Draft, Published}, ParentPuzzleId? (DH-5 delta drills)
    BugSeed (DH-2, owned)   LineNumber, BugTypeCode, MisconceptionOptions[4] + correct index,
                            FixOptions[3] + correct index
    Hint / Decoy (DH-3)     ordered hints, one decoy clue shown when noise > 0
    ScoutNote (DH-4)        reference text only the Scout sees
  PuzzleAttempt             Id, PuzzleId, StudentId, RoomRunId?, Chips(1-3), Answer, IsCorrect,
                            Points, PointsBreakdown(json, DH-2), ServedAt, AnsweredAt
                            UNIQUE (StudentId, PuzzleId) WHERE RoomRunId IS NULL  ← one solo try
  BugType (DH-2, seeded from bug-taxonomy.json, versioned)  Code, Name, Description, Band
  Room (aggregate, DH-3)    Id, CourseId, Title, Narrative(md), Topic, Tier, TimeLimit?,
                            Doors[] (ordered PuzzleIds), PrerequisiteRoomIds[]
  RoomRun (aggregate, DH-3) Id, RoomId, StudentId? | SquadId?, Mode{Untimed,Timed,Speedrun},
                            Status, CurrentDoor, Noise, HintsUsed, LockedUntil?, Deadline?,
                            StartedAt, EndedAt, RowVersion
  Badge (DH-3)              StudentId, Kind{RoomBronze/Silver/Gold, Lucky, BugAuthor…}, RefId, AwardedAt
  Squad (aggregate, DH-4)   Id, CourseId, Name, Members[3-4] (StudentId, Seat), CreatedAt
  SquadEvent (DH-4)         RunId, StudentId, Kind{Proposal, Vote, Veto, ScoutLookup, Lock, Report}, At
  AfterActionReport (DH-4)  RunId, AuthorId, Text(≤ 3 sentences)
  CalibrationSnapshot (DH-5, read model)  StudentId, Topic, Tier1/2/3 n + accuracy, Score, ComputedAt
```

Points are **not stored as a running total**: the total is `SUM(PuzzleAttempt.Points)`, cached per user
(`PlayPoints:{UserId}`, invalidated by the answer commands). One source of truth, nothing to drift.

## 6. Calibration, defined (used from DH-1, surfaced in DH-5)

Each chip level declares a probability: **1 chip = 50 %, 2 chips = 70 %, 3 chips = 90 %**.
`CalibrationCalculator` (a pure domain service, unit-tested) takes the student's last 200 attempts:
- `observed[t]` = accuracy at chip level *t* (only levels with ≥ 5 attempts count)
- `gap` = Σ nₜ·|declaredₜ − observedₜ| / Σ nₜ
- **Calibration Score** = round(100 × (1 − gap / 0.5)), clamped to 0..100. Below 20 attempts, show "not enough data".
- **Over/under-confidence** = sign of Σ nₜ·(declaredₜ − observedₜ). Drives the nudge ("You bet 3 chips on answers you get right 60 % of the time — try 2").

## 7. Open questions (asked at the start of the phase that needs them)

> 1–3 decided 2026-11-29: all three recommended options.

1. **DH-1 — validators.** Pull Ch.23's FluentValidation DI registration forward so the new commands use
   `ValidationBehavior`? This changes how `AddReview` errors appear. *Recommended: yes, as step DH-1.2.*
2. **DH-1 — negative totals.** Floor a student's displayed total at 0, or allow negatives? *Recommended:
   allow negatives in the ledger, show "0" floor only in the header.*
3. **DH-1 — puzzle ownership.** Do puzzles only belong to courses (enrolled students only), or is there
   also a global practice pool? *Recommended: course-owned plus admin-authored global puzzles (`CourseId = null`).*
4. **DH-2 — grading "explain why".** Free text can't be graded without AI. *Recommended: pick the
   misconception from 4 authored options (+25) and the fix from 3 (+10). Free text is optional and
   stored for instructors. Claude-API grading could come later as an opt-in Strategy.*
5. **DH-4 — 3-person squads.** Which role doubles up? *Recommended: the Captain is also the Scribe.*
6. **DH-4 — "persistent silence → remediation room".** Auto-move the student, or flag them to the
   instructor? *Recommended: flag them and suggest a solo room; never auto-remove a student.*
7. **DH-5 — leaderboard privacy.** Show real names to other students? *Recommended: show within a
   course cohort only, with a per-student "show me as anonymous" toggle on the Profile page.*

## 8. Testing approach (each phase)

- **Domain unit tests:** wager payouts, answer normalization, the run state machine, role rotation,
  calibration maths. These are the core of each phase.
- **Handler tests** with NSubstitute, as in Ch.19–21.
- **A scratchpad e2e script per phase** (`e2e_dh1.py` …) that drives the real app, like the chapter
  scripts. DH-4 adds a SignalR check with two student sessions.
- The README "Test checklist" gets one section per phase, with demo accounts and seeded puzzles.
