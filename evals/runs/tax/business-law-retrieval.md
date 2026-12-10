# Eval run `business-law-retrieval`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, rewrite claude-haiku-5-5, embeddings text-embedding-3-small. 73 questions, 2026-12-10 14:23 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 95.1% |
| All expected articles retrieved | 93.8% |
| Evidence quotes in the text the model reads | 95.8% |
| Characters of law in the prompt (mean) | 53,497 |
| MRR of the first expected article | 0.865 |
| Cost | $0.05 ($0.0007 per question) |
| Latency p50 / p95 | 7.3 s / 10.8 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 100.0% | – | – | – |
| injection | 2 | 100.0% | – | – | – |
| lookup | 35 | 94.3% | – | – | – |
| multi_article | 10 | 88.3% | – | – | – |
| not_in_sources | 5 | – | – | – | – |
| numeric | 12 | 100.0% | – | – | – |
| out_of_domain | 3 | – | – | – | – |

## Misses

- **t021** (lookup, pl): retrieved sus:20, zdrow:81, zdrow:79a, zdrow:82, sus:18c, sus:22, sus:112, sus:14; expected sus:11. evidence not in the sources: „Dobrowolnie ubezpieczeniu chorobowemu podlegają na swój wniosek osoby objęte obowiązkowo ubezpieczeniami emerytalnym i rentowymi”
- **t032** (multi_article, en): retrieved sus:18a, zdrow:79a, zdrow:79, zdrow:80, zdrow:81, sus:18c, sus:112b, sus:16; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi pozarolniczą działalność oraz osobami z nimi współpracującymi”
- **t033** (multi_article, ru): retrieved sus:13, sus:9, zdrow:81, sus:6, sus:16, zdrow:79a, zdrow:79, sus:8; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t062** (lookup, en): retrieved sus:18c, sus:36a, ryczalt:21, pit:44, sus:9, sus:16, sus:6a, zdrow:79; expected pp:18. evidence not in the sources: „nie podlega obowiązkowym ubezpieczeniom społecznym przez okres 6 miesięcy od dnia podjęcia działalności gospodarczej” | „po raz pierwszy albo podejmuje ją ponownie po upływie co najmniej 60 miesięcy”
