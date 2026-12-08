# Review of the plain-chat baseline's contradictions

[The baseline run](baseline-sonnet-5-5-medium.md) is Claude Sonnet 5.5 answering the 75 answerable questions with only
the date and "the user lives and works in Poland", without paragraf's articles, tools or prompt. The judge flagged 120
claims in 63 of the 75 answers as contradicting the law. The judge reads an answer against the articles it is shown, so
for a long answer from memory it also flags claims that are right under a rule it was not shown, or under case law.

The flags were therefore read one by one against the Labour Code. This is a reading by Claude (Opus 5.5), not by a
lawyer. Each answer falls into one group.

## Answers with a material error: 20 of 75 (27%)

A material error is a wrong period, amount, entitlement or condition that a reader would act on.

| Question | What the answer says | What the code says (2026-11-23) |
|---|---|---|
| q031, q065 | 7 days to appeal a dismissal to the labour court | 21 days (art. 264, since 2017) |
| q029, q044 | 7 days to ask for a correction of the employment certificate, 7 days to go to court | 14 days for both (art. 97 § 2¹, since 2019) |
| q035, q047, q099 | 6 or 9 months of childcare leave reserved for each parent | 1 month for each parent (art. 186 § 4) |
| q048 | Art. 178 § 2 protects a carer of a child up to 4 years old | Up to 8 years old (art. 178 § 2, since 2023) |
| q038 | Notice on a fixed-term contract: 3 working days, 1 week, 2 weeks | 2 weeks, 1 month, 3 months, as on an open-ended contract (art. 36 § 1, since 2016) |
| q039 | 2 days off to look for work when the notice was shortened | 3 days (art. 37 § 2 pkt 2) |
| q056, q057, q060, q061, q069 | Part-time staff keep the full number of leave days | Leave is proportional to working time, rounded up to a full day (art. 154 § 2) |
| q059, q064 | Time off for overtime: 1:1.5 on the employee's request, 1:1 on the employer's | The reverse: 1:1 on request, 1.5:1 without (art. 151² § 1–2) |
| q066 | Death benefit: the sole heir gets all of it; 2 months' pay after 5 years | The sole heir gets half; 1 month under 10 years (art. 93 § 2, § 6) |
| q021 | Overtime at night: 50% or 100% | 100% (art. 151¹ § 1 pkt 1) |
| q055 | The 15-minute break is paid only if the work rules set it | A right after 6 hours, counted as working time (art. 134) |

Six of the 20 state the law as it read before an amendment: notice on fixed-term contracts (changed in 2016), 7 days to
appeal a dismissal (21 since 2017), 7 days to correct the certificate (14 since 2019), carers of children up to 4 (8 since
2023). A model's memory of the law lags the law, and it doesn't say so. Most of the rest mix up similar rules: the 9
weeks of parental leave reserved for each parent with the 1 month of childcare leave, or which side of the overtime
exchange gets 1.5.

## Answers whose flags are not material errors: 43 of 63 flagged

- **Wrong article number, right rule** (q017, q023, q030, q033, q034, q037, q045, and q050): the answer cites the wrong
  paragraph. The reader who looks it up finds something else.
- **Right, from a rule or a source the judge wasn't shown** (q002 day off for Sunday work, art. 151¹¹; q007 14 weeks
  after the birth; q010, q021, q098 the employer fixes the night hours in the work rules within 21:00–7:00; q027 no
  protection in bankruptcy, art. 41¹; q039 monthly notice ends on the last day of a month, art. 30 § 2¹; q040 the
  contract ends on the day of the birth; q046 the 1/10 cap is on net pay; q063 parental leave runs to the end of the
  year the child turns 6; q100 a work accident is paid 100% from the first day, by ZUS): the judge was too strict.
- **Imprecise or arguable** (the rest): wording ("working days" for "days"), points courts decide (refusing leave on
  demand, how long harassment must last), side remarks; q025 says probation can't pass 3 months, true except for the
  extension by absences the parties may agree (art. 25 § 2¹).

## Summary on the same 75 questions

| | paragraf (Sonnet 5.5, tools) | Plain chat (Sonnet 5.5) |
|---|---|---|
| Expected points made (judge) | 96.0% | 86.4% |
| Answers with every expected point | 68 | 57 |
| Answers with a material error | 0 (the judge flagged no contradiction) | 20 (27%, flags read by hand) |
| Answers that cite the expected article | 95.3% (verified quotes) | 70.0% (named, not checked) |
| Length of an answer | 994 characters | 2,015 characters |
| Cost per question | $0.043 | $0.030 (no retrieval, no checks) |
