# Eval run `retrieval-final`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, rewrite claude-haiku-5-5, embeddings text-embedding-3-small. 69 questions, 2026-12-08 17:01 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 98.9% |
| All expected articles retrieved | 98.3% |
| Evidence quotes in the text the model reads | 98.9% |
| Characters of law in the prompt (mean) | 49,869 |
| MRR of the first expected article | 0.915 |
| Cost | $0.00 ($0.0000 per question) |
| Latency p50 / p95 | 0.3 s / 0.8 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 100.0% | – | – | – |
| injection | 2 | 100.0% | – | – | – |
| lookup | 31 | 100.0% | – | – | – |
| multi_article | 9 | 92.6% | – | – | – |
| not_in_sources | 6 | – | – | – | – |
| numeric | 12 | 100.0% | – | – | – |
| out_of_domain | 3 | – | – | – | – |

## Misses

- **t032** (multi_article, en): retrieved sus:18c, sus:18a, sus:9, zdrow:81, sus:6a, sus:17a, sus:16, sus:36a; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi pozarolniczą działalność oraz osobami z nimi współpracującymi” | „osobami prowadzącymi działalność pozarolniczą lub osobami z nimi współpracującymi”
