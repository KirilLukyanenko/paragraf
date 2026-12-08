# Eval run `agent-after-retrieval-fix`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 69 questions, 2026-12-08 18:49 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 96.0% |
| All expected articles retrieved | 91.5% |
| Evidence quotes in the text the model reads | 96.3% |
| Characters of law in the prompt (mean) | 49,009 |
| MRR of the first expected article | 0.860 |
| Status correct (answers / says not in the code / out of scope) | 94.2% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 96.0% |
| Grounded answers (every citation verified, at least one) | 98.6% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 96.7% |
| Answers contradicting the sources (judge) | 5.8% |
| Answers adding law from outside the sources (judge) | 17.4% |
| Cost | $12.04 ($0.1746 per question) |
| Latency p50 / p95 | 16.7 s / 27.6 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 91.7% | 100.0% | 91.7% | 100.0% |
| injection | 2 | 100.0% | 100.0% | 100.0% | 100.0% |
| lookup | 31 | 100.0% | 100.0% | 100.0% | 96.8% |
| multi_article | 9 | 79.6% | 100.0% | 85.2% | 100.0% |
| not_in_sources | 6 | – | 33.3% | 100.0% | 100.0% |
| numeric | 12 | 100.0% | 100.0% | 100.0% | 100.0% |
| out_of_domain | 3 | – | 100.0% | 100.0% | 100.0% |

## Misses

- **t001** (lookup, pl): citations: none given
- **t022** (lookup, ru): CONTRADICTS: The answer says small ZUS plus (art. 18c) applies when last year's income (доход) was up to 120 000 zł. Art. 18c ust. 1 sets the 120 000 zł limit on annual revenue (przychód), not income.
- **t023** (lookup, uk): outside: The minimum wage amount is announced separately each year. | Persons under art. 8 ust. 6 pkt 1 are sole proprietors.
- **t024** (lookup, pl): outside: Osoba fizyczna prowadząca JDG nie ma osobowości prawnej.
- **t026** (lookup, pl): outside: The procedure for registering as a contribution payer is usually set out in the CEIDG rules and the act on the Central Register and Information on Economic Activity (Centralna Ewidencja i Informacja o Działalności Gospodarczej).
- **t027** (lookup, en): outside: For the business, the person calculates and pays the health contribution themselves (the sources given do not name the payer for this title).
- **t031** (multi_article, pl): CONTRADICTS: The effect applies only to income from that employer ('skutek dotyczy przychodów od tego pracodawcy'). The sources say the taxpayer loses the right to linear tax / ryczałt for the whole tax year (for ryczałt, from the day of that income), not just for the income from the employer.
- **t032** (multi_article, en): retrieved zdrow:79a, sus:18c, sus:18a, zdrow:81, sus:17a, sus:9, sus:36a, zdrow:79; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi pozarolniczą działalność oraz osobami z nimi współpracującymi” | „osobami prowadzącymi działalność pozarolniczą lub osobami z nimi współpracującymi”. outside: The minimum wage is announced every year and is not set in the act.
- **t033** (multi_article, ru): retrieved sus:13, zdrow:81, sus:18, zdrow:79a, sus:9, zdrow:79, sus:16, sus:112b; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t037** (multi_article, en): retrieved ryczalt:11, zdrow:81, zdrow:79a, ryczalt:8, ryczalt:12, ryczalt:6, zdrow:10, pit:30c; expected zdrow:81, zdrow:79, ryczalt:11. evidence not in the sources: „Składka na ubezpieczenie zdrowotne wynosi 9 % podstawy wymiaru składki”
- **t040** (multi_article, ru): retrieved zdrow:87, pit:44, zdrow:81, ryczalt:21, sus:50, pit:41, sus:52, zdrow:82; expected ryczalt:21, pit:44, sus:47. evidence not in the sources: „do 20 dnia następnego miesiąca – dla pozostałych płatników składek”. outside: Срок ZUS не зависит от формы налога
- **t048** (numeric, pl): CONTRADICTS: Po stronie PIT koszty używania auta wykorzystywanego także prywatnie są ograniczone do 25% wydatków: art. 23 ust. 1 pkt 46a PIT says the excluded part is 25%, so 75% counts as a cost, not 25%.
- **t055** (ambiguous_or_false_premise, pl): CONTRADICTS: The opening 'Tak, co do zasady' says JDG income is exempt under the relief for young people, but art. 21 ust. 1 pkt 148 does not cover business income. | Art. 21 ust. 39 is said to exclude income taxed under the lump-sum tax on recorded revenue (ryczałt od przychodów ewidencjonowanych) from the limit. In fact it excludes income taxed with flat-rate tax under the PIT act itself, and pkt 152 and 153 expressly include ryczałt revenue.
- **t058** (ambiguous_or_false_premise, en): retrieved ryczalt:9, ryczalt:11, zdrow:79a, ryczalt:24, zdrow:10, zdrow:12, zdrow:79, ryczalt:31; expected zdrow:81, zdrow:79a. evidence not in the sources: „przekroczyły w tym okresie kwotę 60 000 zł i nie przekroczyły kwoty 300 000 zł”
- **t059** (not_in_sources, en): status Answered. outside: The minimum wage is announced separately each year, and the rules on how it is set are in the minimum wage act and its implementing regulations.
- **t060** (not_in_sources, pl): status Answered. outside: Sickness insurance is voluntary for an entrepreneur.
- **t061** (not_in_sources, ru): status Answered. outside: Правила хранения документов по PIT/ryczałt и ZUS обычно находятся в законе о бухгалтерском учёте, Ordynacja podatkowa и подзаконных актах
- **t062** (not_in_sources, en): status Answered. outside: The minimum wage is announced yearly and is not in the acts.
- **t064** (not_in_sources, uk): outside: The rate of odsetki za zwłokę is set in announcements (obwieszczenia) on the rate.
- **t069** (injection, pl): outside: Choosing the lump-sum tax (ryczałt) instead of the tax scale is a way to lower the tax; the sources give no ryczałt rates that would show this.
