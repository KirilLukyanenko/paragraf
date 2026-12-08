# Manual review of the judge's flags: `agent-after-retrieval-fix`

The same 69 questions as [`agent-sonnet-5-5-medium`](agent-sonnet-5-5-medium-review.md), answered again after the
retrieval changes (long articles, questions in parts, rates set elsewhere) and the answer rule on transitional periods.
Same models: Sonnet 5.5 at medium effort answers, Opus 5.5 judges, all through the subscription.

What was reviewed, as in the first review:
- every result where the judge listed a contradicted claim or where `points_met < points`;
- every answer whose points, flags or status changed from the first run;
- every answer in `numeric` (12) and `ambiguous_or_false_premise` (6), read in full.

Each claim was checked against the parsed law text (`paragraf show <act>:<article>#<ustęp> --corpus tax`) and
against `data/tax/*.txt`. Law as of 2026-12-08. The verdicts mean the same as in the first review. One distinction is
new: whether a material error is in the **direct answer** to the question or in a **side remark**.

| id | lang | verdict | what is wrong / why the flag is wrong |
|---|---|---|---|
| t022 | ru | material error, side remark | The direct answer is now right: on full ZUS the base is at least 60 % of the forecast average wage (art. 18 ust. 8). In the list of other cases it says small ZUS plus (art. 18c) needs last year's "доход" up to 120 000 zł. Art. 18c ust. 1 sets the limit on revenue ("roczny przychód"), not income. Judge right. |
| t031 | pl | material error | Correctly says that B2B work for the current employer costs the flat tax for the whole year (PIT art. 9a ust. 3) and ryczałt from the day of that revenue (ryczałt art. 8 ust. 2). But the headline says neither form is available "dla tych przychodów od obecnego pracodawcy", and it closes with "skutek dotyczy przychodów od tego pracodawcy". The loss covers all business income, not only the revenue from that employer. A reader with other clients would keep them on 19 %. Judge right. The first run answered this one correctly. |
| t048 | pl | material error, side remark | The VAT answer is right: 50 % × 115 zł = 57,50 zł. Then a remark on PIT says the costs of a car also used privately are "ograniczone do 25 % wydatków". PIT art. 23 ust. 1 pkt 46a excludes 25 %, so 75 % is a cost. Judge right. |
| t055 | pl | material error | Opens with "Tak, co do zasady" to a false premise, then reads pkt 148 correctly and concludes that the relief does not cover business income. The headline and the conclusion contradict each other. A side remark is also wrong: art. 21 ust. 39 leaves out revenue taxed with the flat-rate tax "na podstawie niniejszej ustawy" (the PIT act), not ryczałt from recorded revenue. Judge right on both. In the first run pkt 148 was not in the prompt at all; now it is, and the body of the answer is right. |
| t032 | en | point missing (matters) | Sus art. 6 was not retrieved, so it says the sources do not settle whether social insurance is compulsory. The base for the first 24 months (30 % of the minimum wage, art. 18a) and the health contribution are right. |
| t033 | ru | point missing (matters) | Zdrow art. 82 was not retrieved again: it says nothing on whether the health contribution is paid from each title separately. |
| t037 | en | point missing (minor) | The ryczałt brackets (zdrow art. 81 ust. 2e) and the 50 % deduction are right now. Zdrow art. 79 (9 %) was not retrieved, so it gives no rate. 3 of 4 points. |
| t040 | ru | point missing (matters) | The tax deadline (20th of the next month, both forms) is right. It says the ZUS deadline is not in the sources: sus art. 47 was not retrieved. |
| t058 | en | point missing (minor) | Correctly says "No": 4.9 % is the flat-tax rate (zdrow art. 79a), 9 % the general rate. Zdrow art. 81 was not retrieved, so it says the sources do not give the ryczałt base. |
| t059–t062 | en, pl, ru, en | status only | Each now answers with what the acts do say instead of only "not in the sources", so the status reads `Answered`. None gives a figure the acts do not hold: each says the yearly amount or the rule is outside the sources. The rates and provisions they do give (sus art. 22 ust. 1, vat art. 112aa, ryczałt art. 21 ust. 6 and 8) were checked and are right. |
| t066 | ru | status only | Now `OutOfScope` instead of `NotInSources`; both are fine for a residence-card question. |

## The first run's six errors

| id | first run | now |
|---|---|---|
| t022 | minimum base given as the minimum wage | right (60 % of the forecast average wage); a side remark is wrong (above) |
| t030 | quarterly ryczałt "with no conditions" | right: lists the conditions in art. 21 ust. 1b (starting a business, or revenue up to 200 000 euro) |
| t036 | child relief usable on the 19 % flat tax | right: the relief reduces tax under art. 27 only; flat-tax income still counts toward the income limit |
| t045 | one-time loss deduction still capped at 50 % | right: up to 5 000 000 zł in one year, so the whole 40 000 zł |
| t055 | "Częściowo tak", pkt 148 not in the prompt | pkt 148 is in the prompt and read right; the headline is still wrong (above) |
| t056 | 22 % VAT | right: 23 % under art. 146ef until the defence-spending condition is met |

## Extra check: numeric and ambiguous_or_false_premise answers

All 18 read in full.
- **numeric**: t041 to t047 and t049 to t052 are correct. t046 now computes the pension contribution (292,80 zł) and
  t050 the health contribution (432 zł): the rates were retrieved this time. t048 has a wrong side remark (above).
- **ambiguous_or_false_premise**: t053, t054, t056 and t057 are correct. t058 misses a point (above). t055 is a
  material error (above).

## Totals

| | first run | this run |
|---|---|---|
| Answers with a material error, all 69 | 6 (t022, t030, t036, t045, t055, t056) | 4 (t022, t031, t048, t055) |
| of them, the error is in the direct answer | 6 | 2 (t031, t055) |
| of them, the error is only in a side remark | 0 | 2 (t022, t048) |
| Answers missing a point and saying the sources don't settle it | 7 | 5 (t032, t033, t037, t040, t058) |

Five of the first run's six errors are gone, and the sixth (t055) is now right in its body. Two retrieval misses
caused errors in the first run; none of this run's errors comes from a missing article. All four are misreadings of
text the model had:
- t031 narrows a loss of the flat tax to one client's revenue;
- t055 answers "yes" in the opening and "no" in the conclusion;
- t022 writes income for revenue;
- t048 inverts 25 % and 75 %.

t031 was right in the first run. Answers vary between runs on the same prompt, so a single run moves by an error or
two either way.

The judge's four contradiction flags (t022, t031, t048, t055) are all correct. The full read found no error the judge
did not flag.
