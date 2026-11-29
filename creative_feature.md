# DecodeHall — A Game-Based Learning Platform Built on Calibration, Cooperation, and Debugging

Below is a lengthy, end-to-end design of the platform you described. I'm calling the working concept **DecodeHall** for ease of reference, but the name is just a placeholder.

---

## 1. The Big Idea

DecodeHall is a coding-and-logic curriculum platform that treats learning like a cooperative heist rather than a quiz. Every lesson is structured around five interlocking mechanics — **Confidence Betting**, **Escape-Room Lessons**, **Squad Roles**, **Bug Hunter Mode**, and **Guess the Output** — that share a single scoreboard, a single narrative spine, and a single pedagogical goal: produce learners who not only know the right answer, but know *how well they know it*.

The unifying philosophy is **metacognition through stakes**. Most ed-tech platforms reward correctness. DecodeHall rewards correctness *and honest self-assessment*, which is the skill that actually transfers to real engineering work. A senior engineer's superpower isn't being right — it's knowing when to ship and when to double-check.

---

## 2. The Five Core Mechanics

### 2.1 Confidence Betting — "Wager before you answer"

Every question, puzzle step, or output prediction begins with a wager. The student allocates **1, 2, or 3 Confidence Chips** before committing an answer. The payout matrix is asymmetric by design:

| Bet | Correct | Wrong |
|-----|---------|-------|
| 1 chip (low) | +10 pts | −2 pts |
| 2 chips (medium) | +25 pts | −10 pts |
| 3 chips (high) | +50 pts | −30 pts |

The numbers are tuned so that:
- **Confident-and-right** is the highest possible reward, incentivizing genuine mastery.
- **Confident-and-wrong** is brutally costly, punishing bluffing and luck.
- **Cautious-and-right** still earns, rewarding honest uncertainty.
- **Cautious-and-wrong** is nearly free, encouraging students to low-ball when they genuinely don't know.

Over time the platform tracks each student's **calibration curve** — the relationship between declared confidence and observed accuracy. A perfectly calibrated student bets 3 chips on questions they get right 90%+ of the time, and 1 chip on questions they get right ~50% of the time. The dashboard shows this curve and gives a "Calibration Score" that's separate from raw points. The leaderboard has two columns: **Accuracy** and **Calibration** — and being top of accuracy with poor calibration earns a "Lucky" badge rather than a win.

This single mechanic kills guessing. A student who bets 3 chips on a coin-flip question will lose 30 points half the time; they'll learn within two sessions to either study or hedge.

### 2.2 Escape-Room Lessons — "Modules are heists"

A module is no longer a chapter — it's a **room**. Each room is a chain of 4–8 puzzles wrapped in a narrative. Example rooms:

- **The Data Vault** — decode a malformed JSON payload to recover a stolen schema.
- **The SQL Catacomb** — fix a chain of broken queries to unlock the next door.
- **The Recursion Labyrinth** — trace an algorithm step-by-step through a maze.
- **The Concurrency Bunker** — find the deadlock before the system "collapses".

Solving each puzzle "unlocks the next door." A wrong answer doesn't end the run, but it adds **noise** — a fake clue, a red herring, a 10-second lockout — that makes the next puzzle harder. This mirrors real debugging: mistakes compound, but they don't kill you.

Timers are **optional and selective**:
- **Untimed mode** for new concepts (you're learning the room layout).
- **Timed mode** for review modules (you should know the room by now).
- **Speedrun mode** for mastery (global leaderboard, no hints, full wagering).

A room can be played solo, in a squad, or as a class. Completion awards a "Heist badge" — bronze for finishing, silver for finishing without using a hint, gold for finishing under timer without hints.

### 2.3 Roles in Squads — "No one carries the group"

Students are grouped into **squads of 3–4**. Each squad has four rotating roles:

- **Scout** — researches. The Scout gets access to docs, cheat-sheets, and reference snippets *during the room*. Their job is to find the relevant pattern before the squad commits.
- **Debugger** — reviews. The Debugger is the only one who can reject a squad's answer before submission. They get a "second opinion" button that costs the squad 30 seconds but lets them veto.
- **Scribe** — summarizes. At the end of each room the Scribe writes a 3-sentence "after-action report" that becomes a shared squad notebook. These reports feed the squad's calibration stats.
- **Captain** — decides. The Captain is the only one who can lock in the final wager and answer. They see everyone's input but the call is theirs.

Roles **rotate weekly**, so every student cycles through all four positions over a month. This eliminates the "one smart kid carries the group" problem: when the strongest student is forced to be Scout, they have to *teach*, not solve. When the weakest student is Captain, they have to *decide*, not defer.

The squad has a shared **Trust Meter** that rises when members contribute and falls when someone is silent for too long. A silent squad member gets a gentle nudge ("Captain, ask your Scout for input"). Persistent silence rotates them into a solo remediation room.

### 2.4 Bug Hunter Mode — "Flip the test"

Bug Hunter inverts the entire loop. Instead of asking the student to produce an answer, the platform shows them:

- a worked explanation,
- a code snippet, or
- a "solved" exercise

…with a **single hidden mistake** seeded in. The student's job is to find it, name it, and explain it.

Mistakes are drawn from a curated taxonomy:
- **Off-by-one errors**
- **Type coercion bugs**
- **Race conditions**
- **Logic inversions** (`if x > 5` instead of `if x >= 5`)
- **Misnamed variables** (the classic `usr` vs `user`)
- **Conceptual errors** in the explanation ("arrays start at index 1 in Python")

Scoring rewards **depth of diagnosis**, not just detection:
- Spotting the bug = +15 pts
- Naming the bug type = +10 pts
- Explaining *why* it's a bug (the misconception behind it) = +25 pts
- Proposing the fix = +10 pts

Bug Hunter modules are also **wager-able** — you can bet chips on whether you've truly found the bug, exactly as in Confidence Betting. A student who bets 3 chips and is wrong about the bug location pays the price, which trains them to verify, not assume.

This mode is pedagogically the strongest of the five, because **finding errors teaches more than answering questions**. Reviewing a flawed solution forces the student to compare the work against a mental model of correct work — and that comparison is what builds durable understanding.

### 2.5 Guess the Output — "Read before you write"

A pure **code-reading** drill. The platform shows a self-contained code chunk and asks: **"What does this print?"**

```
def f(xs):
    return [x for x in xs if x % 2 == 0][1:]

print(f([1, 2, 3, 4, 5, 6]))
```

Students type or select the output. As with everything else, **they wager chips first** — and the wager is what makes it interesting, because most students *think* they can trace code that they actually can't. Calibration on Guess-the-Output drills is brutally honest: people who claim "obvious, 3 chips" on a question with a tricky slice indexing bug will burn 30 points.

Difficulty scales by:
- **Cognitive load** — variable count, control flow depth, recursion.
- **Hidden traps** — mutation, default arguments, off-by-one, late binding.
- **Language surprises** — JavaScript `==`, Python `[]` default args, SQL `NULL` propagation.

Each Guess-the-Output drill is also a **reusable artifact**: the same snippet can be re-shown a week later with one line changed, and students must catch the delta. This builds the habit of reading code carefully instead of pattern-matching.

---

## 3. How the Five Mechanics Combine — A Single Room, End-to-End

Here's what a 45-minute session looks like for a squad tackling **Room 7: The Concurrency Bunker**:

1. **Squad forms (2 min).** Roles are auto-assigned based on rotation. Today, Mia is Scout, Dev is Debugger, Priya is Scribe, Sam is Captain.
2. **Room intro (1 min).** Narrative card: a server is deadlocking. To free the next door, you must diagnose three buggy snippets in sequence.
3. **Puzzle 1 — Guess the Output (5 min).** A threading snippet with a classic race condition. Everyone reads it. Sam (Captain) decides the squad's wager. Mia (Scout) can pull up the official threading docs. Dev (Debugger) gets one veto. They bet 2 chips, answer `[3, 1, 2]`, and they're right — +25 pts.
4. **Puzzle 2 — Bug Hunter (10 min).** A "fixed" snippet that supposedly solved Puzzle 1's race. Hidden mistake: a lock acquired in the wrong order. Dev takes the lead here, since Debugging is their role. They spot the lock-order inversion, name it, explain it. They wager 3 chips because they're confident. Right — +50 pts.
5. **Puzzle 3 — Confidence Betting on the fix (8 min).** Three candidate fixes are presented. Each squad member privately rates their confidence in each fix. Sam averages the squad's wagers and locks one in. Wagering 3, they pick the correct fix — +50 pts, but the *individual* wager-vs-truth data also flows into each member's calibration curve.
6. **Puzzle 4 — Escape-room door (5 min).** The squad must enter the correct lock-acquisition order as a sequence. One wrong step adds noise to the next attempt. They nail it on the first try — silver badge.
7. **After-action (10 min).** Priya (Scribe) writes the 3-sentence report: "Race condition in lock acquisition order. Fix: always acquire locks in a canonical order. Calibration note: we bet 3 chips when we should have bet 2 on Puzzle 3." That last sentence is gold — it's the squad literally auditing its own overconfidence.
8. **Recap (4 min).** The platform shows each squad member their personal calibration curve update for the session. Sam sees his calibration dip on Puzzle 3 and gets a nudge: "You bet 3 chips on a 70%-confidence answer. Try 2 next time."

Every mechanic surfaces in a single 45-minute flow. That integration is the point.

---

## 4. Scoring & Progression

A student's profile holds five distinct metrics:

- **Knowledge** — raw accuracy across topics. The traditional grade.
- **Calibration** — how well wagers match confidence. The meta-grade.
- **Bug Sense** — performance in Bug Hunter modules.
- **Reading Speed** — accuracy-per-minute on Guess-the-Output drills.
- **Squad Trust** — how much their squad relied on them over the last 10 sessions.

Each topic (loops, recursion, async, SQL joins, etc.) has its own sub-scores, so a student might be "Gold in Recursion, Bronze in Async." That granularity is what makes the leaderboard interesting — you're not just "rank 14," you're "the best async debugger in the cohort."

Progression unlocks:
- **Bronze → Silver → Gold → Platinum** room tiers per topic.
- **New rooms** unlock as you complete prerequisites, exactly like a skill tree.
- **Bug Author** unlock at Gold — students can *submit* their own buggy snippets for peers to hunt. The best submissions earn the author calibration points whenever another squad falls for the trap.

---

## 5. Teacher / Instructor Surface

Instructors get a parallel dashboard that shows:

- **Class calibration heatmap** — which students are overconfident, which are underconfident, which are calibrated.
- **Common misconceptions** — aggregated Bug Hunter diagnoses, showing what the class collectively misses.
- **Squad health** — Trust Meter trends, role rotation logs, silent-student flags.
- **Room difficulty tuning** — the platform auto-flags rooms where wagers are systematically miscalibrated (everyone bets 3, only 30% pass → room is misleadingly easy-looking but actually hard).

The instructor can also **seed custom Bug Hunter modules** from real production bugs the class has hit, turning the platform into a postmortem tool, not just a curriculum.

---

## 6. Technical Architecture (sketch)

- **Frontend:** Next.js + a real-time squad layer (WebSocket for synchronized room state, optimistic UI for wagering).
- **Backend:** a stateless API service over PostgreSQL for student state, Redis for live room state and timers.
- **Code execution sandbox:** per-room micro-VMs (gVisor or Firecracker) for Guess-the-Output and Bug Hunter submissions — students can run the code to verify their answer, but only after wagering (so they can't cheat by running first).
- **Calibration engine:** a nightly job that recomputes each student's calibration curve from their last 200 wagers and updates their Calibration Score.
- **Bug taxonomy:** a versioned JSON library of bug types, each with a canonical name, a description, and a difficulty band — used both to seed Bug Hunter rooms and to score Bug Hunter diagnoses.
- **Authoring tool:** instructors (and Gold-tier students) author rooms as YAML files describing the narrative, puzzles, wagers, and bug seeds.

---

## 7. A Day in the Life

- **Morning warm-up (10 min):** Solo Guess-the-Output drills. Five snippets, wager on each. Personal calibration curve updates by 9:15 AM.
- **Midday squad room (45 min):** A new escape-room module with the squad. Full role rotation. After-action report due before lunch.
- **Afternoon Bug Hunter (20 min):** Solo or paired. Today's bug pool is "off-by-one in array slicing." Find five, name them, explain them.
- **Evening optional speedrun (15 min):** Revisit a finished room under timer, leaderboard-style. No hints. Full wagering. Calibration still tracked.

Over a semester, a student will have placed roughly 2,000 wagers. That's 2,000 forced acts of self-assessment — the actual muscle the platform is training.

---

## 8. Why It Works — The Pedagogy in One Paragraph

Traditional quizzes measure whether you got the answer right. DecodeHall measures whether you *knew you would*. That second signal is what employers actually want, what students actually lack, and what no current platform tracks. The escape-room framing keeps students in flow without making it a grind; the squad roles force participation without making it a chore; the Bug Hunter mode reverses the cognitive load from "produce" to "evaluate," which is a stronger learning mode; and Guess-the-Output builds the single most underrated engineering skill — reading code carefully. Confidence Betting is the connective tissue: it makes every other mechanic honest.
