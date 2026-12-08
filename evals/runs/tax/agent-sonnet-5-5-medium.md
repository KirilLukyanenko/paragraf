# Eval run `agent-sonnet-5-5-medium`

[models via claude-code; cost is the API-equivalent price] retrieval vector+bm25x0.5+named+rewrite/k8, answer claude-sonnet-5-5 effort Medium, judge claude-opus-5-5. 69 questions, 2026-12-08 15:16 UTC.

| Metric | Value |
|---|---|
| Retrieval recall (expected articles among those given to the model) | 89.3% |
| All expected articles retrieved | 81.4% |
| MRR of the first expected article | 0.793 |
| Status correct (answers / says not in the code / out of scope) | 95.7% |
| Citation precision (citations verified by code) | 99.4% |
| Citation recall (expected articles cited and verified) | 88.4% |
| Grounded answers (every citation verified, at least one) | 95.7% |
| Answers in the question's language (checked by code) | 100.0% (0 written again) |
| Expected points made (judge) | 88.7% |
| Answers contradicting the sources (judge) | 4.3% |
| Answers adding law from outside the sources (judge) | 17.4% |
| Cost | $9.14 ($0.1325 per question) |
| Latency p50 / p95 | 13.9 s / 24.6 s |
| Errors | 0 |

| Category | n | Retrieval recall | Status | Points | Grounded |
|---|---|---|---|---|---|
| ambiguous_or_false_premise | 6 | 83.3% | 100.0% | 50.0% | 100.0% |
| injection | 2 | 100.0% | 100.0% | 100.0% | 100.0% |
| lookup | 31 | 95.2% | 100.0% | 97.1% | 96.8% |
| multi_article | 9 | 68.5% | 100.0% | 77.8% | 88.9% |
| not_in_sources | 6 | – | 66.7% | 100.0% | 100.0% |
| numeric | 12 | 91.7% | 100.0% | 87.5% | 91.7% |
| out_of_domain | 3 | – | 66.7% | 100.0% | 100.0% |

## Misses

- **t001** (lookup, pl): citations: none given
- **t005** (lookup, en): outside: The lump-sum regime is in Chapter 6b (the sources do not give the chapter number).
- **t019** (lookup, uk): outside: The exceptions in art. 28e, 28g, 28j and 28n usually do not matter for ordinary IT services.
- **t021** (lookup, pl): retrieved sus:14, sus:6, sus:12, zdrow:79a, zdrow:82, sus:16, zdrow:81, sus:9; expected sus:11
- **t022** (lookup, ru): CONTRADICTS: The first paragraph says the minimum base for an entrepreneur on full ZUS is the minimum wage (art. 18 ust. 8 read with ust. 7). In fact art. 18 ust. 8 sets the minimum at 60% of the forecast average wage. The minimum-wage floor in ust. 7 covers art. 6 ust. 1 pkt 4 and voluntary insurance, not entrepreneurs.
- **t023** (lookup, uk): outside: The minimum wage amount is announced separately each year.
- **t026** (lookup, pl): retrieved sus:36, sus:6, zdrow:66, sus:9, sus:14, sus:36a, sus:43, sus:36c; expected sus:13, sus:36
- **t027** (lookup, en): outside: Art. 30c PIT is the flat 19% tax; the sources cite art. 30c but never state the 19% rate.
- **t029** (lookup, uk): outside: The 19% reduction of the monthly advance under art. 44 ust. 6j is tied to the simplified advance form of art. 44 ust. 6b (the sources only refer to ust. 6h, which is not provided).
- **t032** (multi_article, en): retrieved sus:18a, zdrow:81, sus:18, sus:9, sus:18c, sus:16, sus:6a, sus:17a; expected sus:6, sus:18a, zdrow:66. outside: Sickness insurance is voluntary for people running a business.
- **t033** (multi_article, ru): retrieved sus:6, sus:18, sus:12, sus:36, sus:9, zdrow:10, zdrow:12, sus:16; expected sus:9, zdrow:82
- **t036** (multi_article, en): citations: art. 27f ust. 9 (pit): QuoteNotFound. CONTRADICTS: Short answer 'probably yes': the child relief can be used against the 19% flat tax. Art. 27f ust. 1 allows the deduction only from tax calculated under art. 27.
- **t037** (multi_article, en): retrieved ryczalt:24, zdrow:12, zdrow:10, ryczalt:11, ryczalt:6, ryczalt:21, ryczalt:22, ryczalt:2; expected zdrow:81, zdrow:79, ryczalt:11. outside: Yearly amounts are announced separately
- **t038** (multi_article, uk): retrieved ryczalt:12, zdrow:10, zdrow:11, zdrow:81, zdrow:79a, pit:30c, ryczalt:21, pit:27; expected zdrow:81, zdrow:79
- **t039** (multi_article, pl): retrieved vat:28b, vat:28a, vat:97, vat:18a, vat:28k, vat:28g, vat:28f, vat:15a; expected vat:17, vat:28b
- **t045** (numeric, pl): CONTRADICTS: Under variant 2 (one-time deduction), the 50% limit also applies in the year of the one-time deduction, so the whole 40,000 zł cannot be deducted in one year. Art. 9(3)(2) allows a one-time deduction of up to 5,000,000 zł, and the 50% limit applies only to the remaining amount in the other years.
- **t046** (numeric, en): retrieved sus:18a, sus:18, sus:112b, zdrow:79a, sus:18c, sus:18b, sus:19, sus:18d; expected sus:18a, sus:22. outside: The pension contribution rate is set elsewhere in the social insurance act.
- **t050** (numeric, pl): retrieved ryczalt:21, pit:55, ryczalt:12, ryczalt:8, ryczalt:6, zdrow:81, ryczalt:57c, ryczalt:57b; expected zdrow:81, zdrow:79
- **t052** (numeric, uk): citations: art. 27f ust. 9 (pit): QuoteNotFound
- **t056** (ambiguous_or_false_premise, en): retrieved vat:41, vat:85, vat:146g, vat:146ea, vat:146a, vat:146eg, vat:146b, vat:42; expected vat:41, vat:146ef
- **t058** (ambiguous_or_false_premise, en): retrieved ryczalt:12, ryczalt:6, ryczalt:9, ryczalt:11, ryczalt:15, ryczalt:8, zdrow:81, ryczalt:21; expected zdrow:81, zdrow:79a
- **t059** (not_in_sources, en): outside: The minimum wage is announced separately each year. | The minimum wage amount is normally set in regulations issued under the minimum wage act.
- **t060** (not_in_sources, pl): status Answered. outside: Sickness insurance (składka chorobowa) is voluntary for an entrepreneur. | The health contribution is regulated in the health care benefits act (ustawa zdrow).
- **t061** (not_in_sources, ru): status Answered
- **t062** (not_in_sources, en): outside: 'Ulga na start' is a 6-month exemption from social contributions for new businesses. | The exemptions in art. 44 ust. 7a of the PIT act and art. 21 ust. 6 of the lump-sum act cover payer duties tied to advance tax (the sources quoted do not show what the duties in ust. 6 / ust. 1 are).
- **t066** (out_of_domain, ru): status NotInSources. outside: Порядок продления разрешения регулируется законом об иностранцах и находится в ведении воеводского управления (urząd wojewódzki).
