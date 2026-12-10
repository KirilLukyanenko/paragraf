# Eval run `business-law-new`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 5 questions, 2026-12-10 14:21 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 100.0% |
| All expected articles retrieved | 100.0% |
| Evidence quotes in the text the model reads | 100.0% |
| Characters of law in the prompt (mean) | 29,848 |
| MRR of the first expected article | 0.533 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 100.0% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 90.9% |
| Answers contradicting the sources (judge) | 0.0% |
| Answers adding law from outside the sources (judge) | 40.0% |
| Cost | $0.59 ($0.1178 per question) |
| Latency p50 / p95 | 17.7 s / 20.9 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| lookup | 4 | 100.0% | 100.0% | 87.5% | 100.0% |
| multi_article | 1 | 100.0% | 100.0% | 100.0% | 100.0% |

## Misses

- **t062** (lookup, en): outside: Giving up the relief may be done, for example, to be covered by voluntary sickness insurance.
- **t070** (lookup, ru): outside: A sole proprietorship (JDG) is entered in CEIDG.
