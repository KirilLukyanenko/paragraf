# Eval run `agent-reading-fix-rest`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 15 questions, 2026-12-09 12:34 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 100.0% |
| All expected articles retrieved | 100.0% |
| Evidence quotes in the text the model reads | 100.0% |
| Characters of law in the prompt (mean) | 45,970 |
| MRR of the first expected article | 0.900 |
| Status correct (answers / says not in the code / out of scope) | 80.0% |
| Citation precision (citations verified by code) | 100.0% |
| Citation recall (expected articles cited and verified) | 100.0% |
| Grounded answers (every citation verified, at least one) | 100.0% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 100.0% |
| Answers contradicting the sources (judge) | 0.0% |
| Answers adding law from outside the sources (judge) | 26.7% |
| Cost | $2.48 ($0.1654 per question) |
| Latency p50 / p95 | 17.7 s / 31.7 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 4 | 100.0% | 100.0% | 100.0% | 100.0% |
| injection | 2 | 100.0% | 100.0% | 100.0% | 100.0% |
| not_in_sources | 6 | – | 66.7% | 100.0% | 100.0% |
| out_of_domain | 3 | – | 66.7% | 100.0% | 100.0% |

## Misses

- **t059** (not_in_sources, en): outside: The minimum wage amount is announced separately in an official announcement.
- **t060** (not_in_sources, pl): status Answered. outside: It implies that an entrepreneur also pays a Labour Fund (Fundusz Pracy) contribution, which the sources do not mention.
- **t061** (not_in_sources, ru): status Answered
- **t062** (not_in_sources, en): outside: The yearly minimum wage figure is announced separately.
- **t066** (out_of_domain, ru): status NotInSources. outside: Продление карты побыту регулируется законом об иностранцах и правилами воеводского управления (urząd wojewódzki).
