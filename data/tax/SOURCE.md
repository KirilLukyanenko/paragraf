# Source: Polish tax and social insurance acts (unified texts)

Six acts, each as the **tekst ujednolicony** that the Chancellery of the Sejm keeps: the consolidated text with every
later amendment worked in. It is not an official text (the official ones are the *teksty jednolite* in Dziennik
Ustaw), but it is the one that shows the law as it stands, amendments included. Polish statutes are not subject to
copyright (art. 4 of the Copyright Act).

Downloaded on 2026-12-08 (Prawo przedsiębiorców on 2026-12-10) from the Sejm's ELI API (`https://api.sejm.gov.pl/eli/acts/<eli>/text/U/<file>`) and turned
into text with `pdftotext -enc UTF-8 -layout`. The `.txt` files here are that output, byte for byte.

| File | Act | ELI | Unified text as of | PDF SHA-256 |
|---|---|---|---|---|
| `pit.txt` | Ustawa z dnia 26 lipca 1991 r. o podatku dochodowym od osób fizycznych | DU/1991/350 | 2026-09-16 | `eb6edc2c839c73ba203214a358ad5691ab2681c39921f03e810f10d6f63d7e93` |
| `ryczalt.txt` | Ustawa z dnia 20 listopada 1998 r. o zryczałtowanym podatku dochodowym od niektórych przychodów osiąganych przez osoby fizyczne | DU/1998/930 | 2026-08-26 | `04834174d74a1c50bac1d1cc89887974d1b9570d41d700defede40ae55d4a424` |
| `vat.txt` | Ustawa z dnia 11 marca 2004 r. o podatku od towarów i usług | DU/2004/535 | 2026-11-26 | `1e5802478818b6d735494ad8dda2c59726e6fb638ba4a3dd8f8ac4bd9710c14e` |
| `sus.txt` | Ustawa z dnia 13 października 1998 r. o systemie ubezpieczeń społecznych | DU/1998/887 | 2026-11-24 | `fb32f3b7e387c89b5190e4bc7fff1d498db67b11a63fed80640eb9f404b2f4f1` |
| `pp.txt` | Ustawa z dnia 6 marca 2018 r. – Prawo przedsiębiorców | DU/2018/646 | 2026-11-24 | `3e2d460e7ac501f450fa55e6fd91f1541d59c86fd072a9aa6199a0ba29fe48d7` |
| `zdrow.txt` | Ustawa z dnia 27 sierpnia 2004 r. o świadczeniach opieki zdrowotnej finansowanych ze środków publicznych | DU/2004/2135 | 2026-08-03 | `bbd8951df737ba966210b64ed317b2ba4e246f1e02a4dc7b9f9e1b6bb5335ba5` |

How a unified text marks amendments that were not yet in force on its date: the old words in `[square brackets]`, the
new words in `<angle brackets>`, and a note in the right margin ("Zmiana w ust. 4 w art. 31d wejdzie w życie z dn.
1.10.2026 r."). The parser resolves each pair for one date by the note next to it. Amendments made after a text's own
date are not in it; that is the limit of these sources.

The annexes (*załączniki*: VAT rate lists, forms) are not parsed.
