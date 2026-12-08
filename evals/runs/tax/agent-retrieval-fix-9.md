# Eval run `agent-retrieval-fix-9`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 9 questions, 2026-12-08 17:06 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 83.3% |
| All expected articles retrieved | 66.7% |
| Evidence quotes in the text the model reads | 85.2% |
| Characters of law in the prompt (mean) | 48,198 |
| MRR of the first expected article | 0.707 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 83.3% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 82.6% |
| Answers contradicting the sources (judge) | 22.2% |
| Answers adding law from outside the sources (judge) | 11.1% |
| Cost | $1.60 ($0.1774 per question) |
| Latency p50 / p95 | 18.6 s / 35.1 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 3 | 83.3% | 100.0% | 50.0% | 100.0% |
| lookup | 1 | 50.0% | 100.0% | 100.0% | 100.0% |
| multi_article | 3 | 83.3% | 100.0% | 90.9% | 100.0% |
| numeric | 2 | 100.0% | 100.0% | 100.0% | 100.0% |

## Misses

- **t026** (lookup, pl): retrieved sus:9, sus:6a, sus:13, sus:8, zdrow:81, sus:18c, sus:43, sus:36b; expected sus:13, sus:36. evidence not in the sources: „w terminie 7 dni od daty powstania obowiązku ubezpieczenia”
- **t033** (multi_article, ru): retrieved sus:9, sus:18a, zdrow:81, sus:18c, sus:17a, zdrow:80, zdrow:79a, sus:16; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t046** (numeric, en): outside: The minimum wage is announced each year.
- **t055** (ambiguous_or_false_premise, pl): CONTRADICTS: The opening 'Tak, co do zasady' and the claim that the exemption for taxpayers under 26 covers business income (citing pkt 148 and 153 together) contradict art. 21 ust. 1 pkt 148, which does not list business activity.
- **t056** (ambiguous_or_false_premise, en): CONTRADICTS: The answer says applying the higher temporary rates would need a separate announcement. Under art. 146ef the 23%/8% rates apply from 1 January 2024 by law; the announcement in ust. 2 only marks when that period ends.
- **t058** (ambiguous_or_false_premise, en): retrieved ryczalt:12, ryczalt:24, ryczalt:11, zdrow:10, zdrow:81, ryczalt:6, zdrow:79, pit:44; expected zdrow:81, zdrow:79a. evidence not in the sources: „opłacających podatek dochodowy na zasadach określonych w art. 30c”
