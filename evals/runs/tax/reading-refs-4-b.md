# Eval run `reading-refs-4-b`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 4 questions, 2026-12-09 09:15 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 100.0% |
| All expected articles retrieved | 100.0% |
| Evidence quotes in the text the model reads | 100.0% |
| Characters of law in the prompt (mean) | 59,540 |
| MRR of the first expected article | 1.000 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 100.0% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 100.0% |
| Answers contradicting the sources (judge) | 0.0% |
| Answers adding law from outside the sources (judge) | 0.0% |
| Cost | $0.83 ($0.2065 per question) |
| Latency p50 / p95 | 20.7 s / 24.9 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
| lookup | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
| multi_article | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
| numeric | 1 | 100.0% | 100.0% | 100.0% | 100.0% |
