# Competition rules: what applies to us

The National Olympiad in Information Technology (НОИТ), school year 2026-2027. This is a summary in
English, written with AI from `Reglament_NOIT_2026-2027.pdf` (in Bulgarian, not stored here). **The PDF and
https://edusoft.fmi.uni-sofia.bg are what count**; dates can change there.

## Dates

| When | What happens | What we do |
|---|---|---|
| by 12.12.2026 | Municipal round: registration | Register the idea project on the site (in Bulgarian) |
| by 15.12.2026 | School commission checks | Show a printout of the registered summary and answer questions |
| 09.01.2027 | Admitted projects are published | Check that ours is listed |
| from 30.01.2027 | Uploading for the regional round opens | |
| **by 25.02.2027** | **Paper hand-in to the school** | Documentation (appendix 1) and declarations (appendices 2/3 and 4) |
| **by 01.03.2027** | **Upload to edusoft** | Source code, builds, documentation and everything else |
| by 06.03.2027 | Regional defence | Presentation and demonstration |
| 08.05.2027 | National round | IT test (1 hour) and defence (20 minutes) |

## Category

Our age group decides it:
- Grades XI-XII: **Modern systems for visual information** (names game engines, Unity and 2D games).
- Grades VIII-X: **Multimedia applications** (names multimedia games).

## Every project must have

- A finished, standalone product.
- All source code, detailed documentation and a user guide.
- **Means of protecting and securing information.**
- **A GNU GPL version 3 licence.**
- No copyright violations. External text, audio, pictures and animation must be used as their licences allow.
  The category for grades XI-XII asks for special care about where visual assets come from, and rewards
  our own.
- **The AI declaration (appendix 5).**

At most **two students** per project, and one project per student. A project that has already been at a
national round cannot enter again. Missing any required item disqualifies the project.

## AI declaration (appendix 5)

Using AI is allowed if it is described fully. A missing or badly incomplete description, or a false one,
**disqualifies the project**.

- Yes / No for: developing the project; documentation and presentation; AI as part of how the product works.
- **Section A**, one card per tool: name, provider, exact model, how and when it was used, who used it,
  what for, settings and environment.
- **Section B**, one record per task or series of tasks: the task, the exact requests (or a path to the full
  log), the files and context given, the full result, where it is used (file, commit), what we accepted,
  changed or wrote ourselves, how it was checked, and steps to repeat it.
- **Section C**: a list of the attached evidence files. Links cannot replace the files.
- No passwords, keys or unnecessary personal data.
- We must be able to **explain the results** and keep **our own work distinct from the AI's**.

Appendix 4, a separate declaration, has a box saying **"the program code is my own work"**.

## What is handed in

One archive named after the registration number. Unused folders can be left out.

    README.md, LICENSE, CHANGELOG.md
    src/  tests/  assets/
    docs/noit/<number>.pdf
    docs/installation.md, user-guide.pdf, architecture.md, testing.md, security.md,
         online-addresses.md, third-party-resources.md
    presentation/presentation.pptx, presentation.pdf
    demo/demo-video.mp4

The documentation PDF is A4, Times New Roman 12, line spacing 1.5, with screenshots, in these parts:
topic; authors; supervisor; summary (goals, stages and each author's role, difficulties, architecture,
technology choices and sources, how to run and use it, conclusion).

## Scoring (100 points)

| Part | Points | Includes |
|---|---|---|
| General | 20 | Originality, clear goals, completeness |
| Design | 25 | Technology choice, architecture, interface |
| Realisation | 35 | Code quality, stability, error handling, version control, automated tests, own design |
| Presentation and defence | 20 | Testing evidence, user guide, documentation, promotional material, answers |

At the national round the IT test is 50% of the final result and the project the other 50%.

## To ask the supervising teacher

Dimitar confirmed the registration and asked these questions on 2026-12-17. The answers to the two below
are not written down yet.

- May the game itself be in English? Registration must be in Bulgarian; the rules do not say about the product.
- How should appendix 4's "the code is my own work" be filled in when AI wrote code?
