# Eval run `reading-fix-4-b`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 4 questions, 2026-12-08 19:01 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 100.0% |
| All expected articles retrieved | 100.0% |
| Evidence quotes in the text the model reads | 100.0% |
| Characters of law in the prompt (mean) | 50,679 |
| MRR of the first expected article | 0.833 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 100.0% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 75.0% |
| Answers contradicting the sources (judge) | 25.0% |
| Answers adding law from outside the sources (judge) | 25.0% |
| Cost | $0.75 ($0.1866 per question) |
| Latency p50 / p95 | 21.8 s / 31.3 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
| lookup | 1 | 100.0% | 100.0% | 50.0% | 100.0% |
| multi_article | 1 | 100.0% | 100.0% | 66.7% | 100.0% |
| numeric | 1 | 100.0% | 100.0% | 100.0% | 100.0% |

## Misses

- **t022** (lookup, ru): CONTRADICTS: For an entrepreneur on full ZUS, the minimum pension and disability contribution base is the minimum wage under art. 18 ust. 7. Art. 18 ust. 8 and art. 18c ust. 10 set the floor for business-activity insureds at 60% of the forecast average wage. | The 60% forecast-average-wage base applies to other categories of insured, not entrepreneurs. Art. 18 ust. 8 covers art. 6 ust. 1 pkt 5, the people running non-agricultural business activity.
- **t048** (numeric, pl): outside: The vehicle information under art. 86a ust. 12 is called form VAT-26.
