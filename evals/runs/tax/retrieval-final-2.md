# Eval run `retrieval-final-2`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, rewrite claude-haiku-5-5, embeddings text-embedding-3-small. 69 questions, 2026-12-08 17:01 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 96.3% |
| All expected articles retrieved | 93.2% |
| Evidence quotes in the text the model reads | 96.6% |
| Characters of law in the prompt (mean) | 50,069 |
| MRR of the first expected article | 0.880 |
| Cost | $0.00 ($0.0000 per question) |
| Latency p50 / p95 | 0.3 s / 0.6 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 100.0% | – | – | – |
| injection | 2 | 100.0% | – | – | – |
| lookup | 31 | 98.4% | – | – | – |
| multi_article | 9 | 81.5% | – | – | – |
| not_in_sources | 6 | – | – | – | – |
| numeric | 12 | 100.0% | – | – | – |
| out_of_domain | 3 | – | – | – | – |

## Misses

- **t026** (lookup, pl): retrieved sus:36, sus:8, sus:6, sus:18c, sus:9, sus:6a, sus:36a, zdrow:79a; expected sus:13, sus:36. evidence not in the sources: „od dnia rozpoczęcia wykonywania działalności do dnia zaprzestania wykonywania tej działalności”
- **t032** (multi_article, en): retrieved zdrow:79a, sus:18c, zdrow:81, sus:16, sus:18a, sus:17a, sus:9, zdrow:80; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi pozarolniczą działalność oraz osobami z nimi współpracującymi” | „osobami prowadzącymi działalność pozarolniczą lub osobami z nimi współpracującymi”
- **t033** (multi_article, ru): retrieved zdrow:81, sus:9, sus:18c, sus:18, zdrow:79a, zdrow:79, sus:6, sus:17a; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t039** (multi_article, pl): retrieved vat:28b, vat:28a, vat:28k, vat:100, vat:96, vat:28f, vat:18d, vat:15a; expected vat:17, vat:28b. evidence not in the sources: „usługodawcą jest podatnik nieposiadający siedziby działalności gospodarczej oraz stałego miejsca prowadzenia działalności gospodarczej na terytorium kraju”
