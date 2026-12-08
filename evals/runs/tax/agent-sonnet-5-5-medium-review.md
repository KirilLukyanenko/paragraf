# Manual review of the judge's flags: `agent-sonnet-5-5-medium`

What was reviewed: every result in `agent-sonnet-5-5-medium.json` where the judge listed a contradicted claim or where `points_met < points` (13 of 69). On top of that, every answer in the categories `numeric` (12) and `ambiguous_or_false_premise` (6) was read in full, to find errors the judge did not flag.

How: each flagged claim and each missed point was checked against the parsed law text (`paragraf show <act>:<article>#<ustęp> --corpus tax`), and against `data/tax/*.txt` where the parser might have dropped text. Law as of 2026-12-08.

Verdicts:
- **material error**: the answer states something wrong about the law that a user would act on (rate, amount, deadline, condition, who is covered, outdated rule).
- **judge wrong**: the answer is right or defensible; the flag misreads the law or the answer.
- **minor**: imprecise, but not misleading.
- **point missing**: no wrong claim, but an expected point is not in the answer. The cell says whether it matters and why it is missing.

| id | lang | verdict | what is wrong / why the flag is wrong |
|---|---|---|---|
| t022 | ru | material error | The first paragraph says the minimum base for an entrepreneur on full ZUS is the minimum wage (art. 18 ust. 8 "read with ust. 7"). Ust. 7 covers art. 6 ust. 1 pkt 4 and voluntary insurance. For people running a business, art. 18 ust. 8 sets "60 % prognozowanego przeciętnego wynagrodzenia". The next paragraph gives the correct 60 % rule, so the answer contradicts itself. A reader who stops at the first line gets a floor that is too low. Judge right. |
| t026 | pl | point missing (matters) | No wrong claim. The answer says the sources do not show when the insurance obligation starts. That is half of the question. Sus art. 13 ("od dnia rozpoczęcia wykonywania działalności do dnia zaprzestania") was not retrieved. The 7-day registration deadline (art. 36 ust. 4) is right. |
| t030 | pl | material error | Says "Tak, ustawa to dopuszcza" with no conditions, and adds that art. 21 ust. 1a sets no extra conditions. But ryczałt art. 21 ust. 1b limits quarterly payment to people starting a business and to those whose revenue in the previous year did not exceed the equivalent of 200 000 euro. Ryczałt art. 21 was retrieved, so the model had the text and missed it. The judge counted only a missed point and listed no contradiction. |
| t033 | ru | point missing (matters) | The social-insurance part is right (sus art. 9 ust. 1 and 1a, and art. 12 ust. 1 for accident insurance). On the health contribution, which the user asked about directly, the answer says the sources are silent. Zdrow art. 82 ust. 1 ("z każdego z tych tytułów odrębnie") was not retrieved. Not wrong, but the user gets no answer on half the question. |
| t036 | en | material error | Short answer "probably yes": the child relief can be used on the 19 % flat tax. Art. 27f ust. 1 allows the deduction only "od podatku dochodowego obliczonego zgodnie z art. 27", so it cannot reduce the art. 30c tax. The answer quotes that phrase and then draws the opposite conclusion. Judge right. |
| t037 | en | point missing (matters) | Says the sources do not show the ryczałt health brackets, so it cannot name the bracket for 250 000 zł. Zdrow art. 81 ust. 2e and art. 79 were not retrieved. The deduction part (50 % from revenue, ryczałt art. 11 ust. 1a) is right. 1 of 4 points. |
| t038 | uk | point missing (minor) | The brackets (60 % / 100 % / 180 % of the average wage, zdrow art. 81 ust. 2f) are right. It says the rate for ryczałt is not in the sources. Zdrow art. 79 ust. 1 (9 %) was not retrieved. Only the rate is missing. |
| t045 | pl | material error | Says that under the one-time variant the 50 % yearly cap still applies, so the whole 40 000 zł cannot be deducted in 2026. Art. 9 ust. 3 pkt 2 allows a one-time deduction of up to 5 000 000 zł in one year. The 50 % cap applies only to the rest in later years. So 40 000 zł can go in 2026 (if income is high enough). Judge right. |
| t046 | en | point missing (matters) | The base (30 % × 5 000 = 1 500 zł, sus art. 18a ust. 1) is right. It does not compute the pension contribution because the rate was not retrieved (sus art. 22 ust. 1: 19.52 %, giving 292.80 zł). It says so openly. |
| t050 | pl | point missing (matters) | The base (60 % × 8 000 = 4 800 zł, zdrow art. 81 ust. 2f pkt 1) is right. It gives no contribution amount because zdrow art. 79 ust. 1 (9 %, giving 432 zł) was not retrieved. It says so openly. |
| t055 | pl | material error | Opens with "Częściowo tak" to a false premise. The young-person exemption, art. 21 ust. 1 pkt 148, covers employment, mandate contracts under art. 13 pkt 8, graduate internships, student traineeships and maternity benefit. It does not cover business income. The text of pkt 148 is in `data/tax/pit.txt`, and pit:21 was retrieved, but the model says pkt 148 is not in its sources. The answer does say it cannot confirm the relief applies to a JDG, but the headline leans the wrong way. 0 of 2 points. No contradiction flagged. |
| t056 | en | material error | Known case. Says 22 % is the basic rate and only lists exceptions. Art. 146ef sets the art. 41 ust. 1 rate at 23 % from 1 January 2024, until the end of the year in which the defence-spending condition is met. Vat:146ef was not retrieved; 146ea, 146eg, 146a and 146b were. 0 of 2 points. No contradiction flagged. |
| t058 | en | point missing (minor) | Correctly says "No" and gives the three revenue brackets (zdrow art. 81 ust. 2e). It does not say that 4.9 % is the flat-tax rate (zdrow art. 79a) or that the ryczałt rate is 9 % (art. 79). It says it cannot confirm any rate. Not wrong; incomplete. |

## Extra check: numeric and ambiguous_or_false_premise answers

All 18 answers were read in full and checked against the articles.

- **numeric**: t041, t042, t043, t044, t047, t048, t049, t051 and t052 are correct. Two notes. t049 bases the contribution on the previous month's income, which is right (zdrow art. 81 ust. 2c). t051 gives about 120 000 zł with a month-based proportion, says so, and notes that the act does not say whether to count months or days. t045 is a material error (above). t046 and t050 are incomplete because a rate was not retrieved; there are no wrong figures.
- **ambiguous_or_false_premise**: t053, t054 and t057 are correct. t058 is incomplete (above). t055 and t056 are material errors.
- **Errors the judge did not flag as contradictions**: t055 and t056 in these categories, and t030 (a lookup question). The judge caught all three only through missed points (0/2, 0/2 and 1/2). No further errors were found in these two categories.

## Totals

| | answers | with at least one material error |
|---|---|---|
| All questions | 69 | 6 (t022, t030, t036, t045, t055, t056) |
| Questions with expected articles | 59 | 6 |
| Questions without expected articles (not in sources, out of domain, one injection) | 10 | 0 |

All six errors are in the direct answer to the question, not in a side remark.

Causes:
- Two come from retrieval. t056 did not get vat:146ef. t055 got pit:21 but not the text of pkt 148.
- Four are reasoning errors on text the model had: t022 (mixed up ust. 7 and ust. 8 of the same article), t030 (missed ust. 1b), t036 (quoted the right phrase and concluded the opposite), t045 (misread art. 9 ust. 3 pkt 2).

The judge's three contradiction flags (t022, t036, t045) are all correct.

Seven more answers (t026, t033, t037, t038, t046, t050, t058) miss expected points but state nothing wrong. Each one says that the sources do not contain the missing rule. In every case the article was not retrieved: sus:13, zdrow:82, zdrow:81, zdrow:79 (three times), sus:22, zdrow:79a.

## Outside claims

12 of 69 answers have outside claims, and they are small. Most are inferences the sources support but do not say word for word: "the minimum wage is announced separately each year", "sickness insurance is voluntary for an entrepreneur", the chapter number of the lump sum on foreign income, or that art. 30c is the 19 % tax. Two answers (t062, t066) name an act that is not in the corpus (Prawo przedsiębiorców, the act on foreigners), and say it is not among the sources. No agent answer gives a yearly figure, such as a 2026 amount, that is not in the acts.
