# Eval run `retrieval-before`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite/k8, rewrite claude-haiku-5-5, embeddings text-embedding-3-small. 69 questions, 2026-12-08 16:43 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 88.4% |
| All expected articles retrieved | 81.4% |
| Evidence quotes in the text the model reads | 86.2% |
| MRR of the first expected article | 0.809 |
| Cost | $0.03 ($0.0004 per question) |
| Latency p50 / p95 | 5.0 s / 7.3 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 58.3% | – | – | – |
| injection | 2 | 100.0% | – | – | – |
| lookup | 31 | 95.2% | – | – | – |
| multi_article | 9 | 74.1% | – | – | – |
| not_in_sources | 6 | – | – | – | – |
| numeric | 12 | 95.8% | – | – | – |
| out_of_domain | 3 | – | – | – | – |

## Misses

- **t021** (lookup, pl): retrieved sus:14, sus:12, sus:9, zdrow:79a, zdrow:82, sus:16, sus:36a, zdrow:81; expected sus:11. evidence not in the sources: „Dobrowolnie ubezpieczeniu chorobowemu podlegają na swój wniosek osoby objęte obowiązkowo ubezpieczeniami emerytalnym i rentowymi”
- **t026** (lookup, pl): retrieved sus:36, sus:6, sus:41, sus:40, sus:43, sus:36a, sus:36c, sus:18c; expected sus:13, sus:36. evidence not in the sources: „od dnia rozpoczęcia wykonywania działalności do dnia zaprzestania wykonywania tej działalności”
- **t030** (lookup, pl): evidence not in the sources: „nie przekroczyły kwoty stanowiącej równowartość 200 000 euro”
- **t032** (multi_article, en): retrieved sus:18a, sus:6, sus:18, sus:18b, zdrow:79, sus:18c, sus:9, sus:6a; expected sus:6, sus:18a, zdrow:66. evidence not in the sources: „osobami prowadzącymi działalność pozarolniczą lub osobami z nimi współpracującymi”
- **t033** (multi_article, ru): retrieved sus:9, sus:6a, sus:16, sus:17a, zdrow:79a, sus:8, zdrow:81, pit:5b; expected sus:9, zdrow:82. evidence not in the sources: „składka na ubezpieczenie zdrowotne opłacana jest z każdego z tych tytułów odrębnie”
- **t034** (multi_article, en): evidence not in the sources: „przed dniem wykonania pierwszej czynności określonej w art. 5 złożyć naczelnikowi urzędu skarbowego zgłoszenie rejestracyjne”
- **t036** (multi_article, en): retrieved pit:27f, pit:27, pit:27g, ryczalt:8, pit:6, pit:5b, pit:7, pit:24; expected pit:27f, pit:30c. evidence not in the sources: „wynosi 19 % podstawy obliczenia podatku”
- **t037** (multi_article, en): retrieved zdrow:81, ryczalt:11, ryczalt:6, ryczalt:21, ryczalt:22, ryczalt:8, ryczalt:12, ryczalt:9; expected zdrow:81, zdrow:79, ryczalt:11. evidence not in the sources: „Składka na ubezpieczenie zdrowotne wynosi 9 % podstawy wymiaru składki”
- **t040** (multi_article, ru): retrieved ryczalt:2, zdrow:81, ryczalt:9, sus:18c, ryczalt:21, ryczalt:6, ryczalt:11, zdrow:79a; expected ryczalt:21, pit:44, sus:47. evidence not in the sources: „wpłaca się w terminie do 20 dnia każdego miesiąca za miesiąc poprzedni” | „do 20 dnia następnego miesiąca – dla pozostałych płatników składek”
- **t044** (numeric, uk): evidence not in the sources: „12 % przychodów ze świadczenia usług”
- **t046** (numeric, en): retrieved sus:18a, sus:18, sus:18c, zdrow:79a, sus:112b, zdrow:81, sus:18b, zdrow:80; expected sus:18a, sus:22. evidence not in the sources: „19,52 % podstawy wymiaru – na ubezpieczenie emerytalne”
- **t053** (ambiguous_or_false_premise, en): retrieved vat:96, vat:43, vat:96b, vat:97, vat:33a, vat:99, vat:163, pit:30p; expected vat:113. evidence not in the sources: „nie przekroczyła w poprzednim ani bieżącym roku podatkowym kwoty 240 000 zł”
- **t056** (ambiguous_or_false_premise, en): retrieved vat:41, vat:85, vat:146ea, vat:146a, vat:42, pit:22, vat:146eg, vat:146g; expected vat:41, vat:146ef
- **t058** (ambiguous_or_false_premise, en): retrieved ryczalt:12, ryczalt:11, ryczalt:21, ryczalt:6, ryczalt:8, ryczalt:9, ryczalt:22, ryczalt:17; expected zdrow:81, zdrow:79a. evidence not in the sources: „przekroczyły w tym okresie kwotę 60 000 zł i nie przekroczyły kwoty 300 000 zł” | „opłacających podatek dochodowy na zasadach określonych w art. 30c”
