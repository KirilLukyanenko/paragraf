# Eval run `reading-fix-4-c`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 4 questions, 2026-12-08 19:02 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 100.0% |
| All expected articles retrieved | 100.0% |
| Evidence quotes in the text the model reads | 75.0% |
| Characters of law in the prompt (mean) | 61,850 |
| MRR of the first expected article | 1.000 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 100.0% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 62.5% |
| Answers contradicting the sources (judge) | 0.0% |
| Answers adding law from outside the sources (judge) | 0.0% |
| Cost | $0.86 ($0.2157 per question) |
| Latency p50 / p95 | 24.3 s / 30.2 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 1 | 100.0% | 100.0% | 0.0% | 100.0% |
| lookup | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
| multi_article | 1 | 100.0% | 100.0% | 66.7% | 100.0% |
| numeric | 1 | 100.0% | 100.0% | 100.0% | 100.0% |

## Misses

- **t055** (ambiguous_or_false_premise, pl): evidence not in the sources: „ze stosunku służbowego, stosunku pracy, pracy nakładczej, spółdzielczego stosunku pracy” | „otrzymane przez podatnika do ukończenia 26. roku życia, do wysokości nieprzekraczającej w roku podatkowym kwoty 85 528 zł”
