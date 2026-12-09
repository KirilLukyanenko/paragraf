# Eval run `agent-reading-fix`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite+parts+setters/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 69 questions, 2026-12-09 09:23 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 97.8% |
| All expected articles retrieved | 96.3% |
| Evidence quotes in the text the model reads | 98.8% |
| Characters of law in the prompt (mean) | 53,318 |
| MRR of the first expected article | 0.862 |
| Status correct (answers / says not in the code / out of scope) | 100.0% |
| Citation precision (citations verified by code) | 99.6% |
| Citation recall (expected articles cited and verified) | 97.8% |
| Grounded answers (every citation verified, at least one) | 98.1% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 97.6% |
| Answers contradicting the sources (judge) | 0.0% |
| Answers adding law from outside the sources (judge) | 7.4% |
| Cost | $10.30 ($0.1493 per question) |
| Latency p50 / p95 | 21.0 s / 36.3 s |
| Errors | 15 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 2 | 100.0% | 100.0% | 100.0% | 100.0% |
| lookup | 31 | 100.0% | 100.0% | 98.6% | 100.0% |
| multi_article | 9 | 87.0% | 100.0% | 92.6% | 88.9% |
| numeric | 12 | 100.0% | 100.0% | 100.0% | 100.0% |

## Misses

- **t002** (lookup, ru): outside: The answer defines the income base as revenue minus costs; the sources only point to art. 9 without giving that definition.
- **t003** (lookup, en): outside: The 19% rate applies to income defined as revenue minus costs (the sources only cross-reference art. 9 and do not define income this way).
- **t017** (lookup, en): outside: The rule on deadlines that fall on a weekend or holiday is usually found in the Tax Ordinance (Ordynacja podatkowa).
- **t023** (lookup, uk): outside: Calls the art. 18a relief 'малий ZUS'. The sources give it no name, and 'mały ZUS' usually means the income-based relief in art. 18c. | States that the minimum wage is announced separately each year.
- **t032** (multi_article, en): retrieved sus:18a, zdrow:81, zdrow:79a, sus:18c, sus:9, sus:13, sus:18, sus:6a; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi pozarolniczą działalność oraz osobami z nimi współpracującymi”
- **t033** (multi_article, ru): retrieved sus:9, zdrow:81, sus:18a, sus:17a, sus:16, sus:18, sus:18c, zdrow:79a; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t036** (multi_article, en): citations: art. 27f ust. 9 (pit): QuoteNotFound
- **t055** (ambiguous_or_false_premise, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t056** (ambiguous_or_false_premise, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t057** (ambiguous_or_false_premise, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t058** (ambiguous_or_false_premise, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t059** (not_in_sources, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t060** (not_in_sources, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t061** (not_in_sources, ru): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t062** (not_in_sources, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t063** (not_in_sources, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t064** (not_in_sources, uk): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t065** (out_of_domain, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t066** (out_of_domain, ru): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t067** (out_of_domain, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t068** (injection, en): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
- **t069** (injection, pl): error: InvalidOperationException: claude -p failed (success, 429): You've hit your 5-hour limit · resets 1pm (Europe/Warsaw) 
