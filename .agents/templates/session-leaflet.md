# Session leaflets

Two short chat messages per task session, printed in the conversation language (files stay English). Markdown with headings and bullets, about one screen each; no long prose.

## Opening leaflet (after the one-line status)

### 📋 <Thread> · <stage> · <task>
**Goal:** <one sentence: what is true after this session>

**In this session**
- <step or deliverable>
- <step or deliverable>

**Out of scope:** <what waits for a later task, or "none">
**Needs you:** <decisions, approvals, manual steps, or "nothing up front">

**Go?** <implement sessions only: no work starts before an explicit yes>

## Closing leaflet (at stage end, replaces the plain summary)

### ✅ <Thread> · <stage> · <task> done
**Achieved**
- <outcome, with key file links>

**Checks:** <commands + result; anything not verified says so>
**Deviations / heads-up:** <bullets, or "none">
**Next:** <next step from `state.md`>

**Suggested commit message**
```
<subject: imperative or past tense like `git log`, max 72 chars>

- <what changed and why, 2–5 bullets>
```

<approval question; implement: "Accept? Reply ok, or commit it yourself.">
