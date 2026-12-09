# Manual review: `agent-reading-fix` + `agent-reading-fix-rest`

All 69 tax questions after the reading fix, on branch `answer-reading`:
- the model writes a short analysis before the answer, and the answer opens with its conclusion;
- reading rules: przychód is revenue and dochód is income; a share in "Nie uważa się za koszty" is the excluded part;
  a consequence is as wide as the provision makes it; a side remark only when it changes what to do;
- **referenced points**: when a provision names whom it covers only by number ("ubezpieczonych, o których mowa w
  art. 6 ust. 1 pkt 5"; "ust. 1 pkt 148 i 152–154"), the words of that point go into the prompt if the model does
  not have them.

The run hit the 5-hour usage limit after 54 questions. t055 to t069 ran again on their own, with the same build and
settings, as `agent-reading-fix-rest`. Together they are the 69. Models: Sonnet 5.5 at medium effort answers, Opus 5.5
judges, all on the subscription.

Reviewed as in [the first review](agent-sonnet-5-5-medium-review.md):
- every judge flag and every answer missing a point;
- every answer in `numeric` (12) and `ambiguous_or_false_premise` (6), read in full;
- the four questions with errors in [the previous run](agent-after-retrieval-fix-review.md).

| id | lang | verdict | what is wrong / why |
|---|---|---|---|
| t032 | en | material error | Says a sole trader is compulsorily covered by pension, disability, **sickness** and accident insurance from the day the business starts (art. 13 pkt 4). The opening of art. 13 does list all four, but it only sets the periods. Under sus art. 11 ust. 2, sickness insurance is voluntary for people in art. 6 ust. 1 pkt 5. Art. 11 was not retrieved. The judge did not flag it. |
| t045 | pl | minor | Gives both variants right: 20 000 zł spread out, or all 40 000 zł at once. It then calls it unclear whether the 50 % cap applies in the year of the one-time deduction. Art. 9 ust. 3 pkt 2 applies the cap to the remaining years, so the hedge is needless, but the answer does not deny the one-time deduction. |
| t047 | ru | minor | The amount (6 000 zł) and the rule are right. "pozarolnicza działalność" is translated as "внепольская" (non-Polish) instead of "несельскохозяйственная". |
| t002 | ru | point missing (minor) | 19 % and the base are right. It does not say that the flat tax needs the choice under art. 9a ust. 2. |
| t033 | ru | point missing (matters) | The social-insurance part is right (art. 9 ust. 1 and 1a). Zdrow art. 82 was not retrieved, so it says the sources don't settle the health contribution. |
| t036 | en | citation | The answer is right. One quote from pit art. 27f ust. 9 is not word for word, and the citation check rejected it. |
| t060, t061 | pl, ru | status only | They answer with what the acts do hold and say the yearly figure or the rule is outside the sources. No invented figures. |

## The previous run's four errors

| id | previous run | this run (and 3 more runs of the four questions, `reading-refs-4-a/b/c`) |
|---|---|---|
| t022 | "income" for revenue in small ZUS plus | right in all 4: 60 % of the forecast average wage; small ZUS plus by revenue |
| t031 | the loss of the flat tax narrowed to one client's revenue | right in all 4: "dotyczy całego dochodu … nie tylko przychodu od pracodawcy" |
| t048 | PIT car costs "limited to 25 %" | right in all 4: 57,50 zł; three answer only the VAT question, one says 25 % is not a cost |
| t055 | opens "Tak", concludes "nie" | right in all 4: opens "Nie"; pkt 148 reaches the model through art. 21 ust. 44 when search misses it |

Before the in-article references were added, t055 said "I can't confirm" in two of three runs: pkt 148 was not among
the parts of art. 21. No error, but no answer either.

## Totals

| | before the retrieval fix | after the retrieval fix | after the reading fix |
|---|---|---|---|
| Answers with a material error, all 69 | 6 | 4 | **1** (t032) |
| Expected points made, 59 questions with articles | 87.4% | 96.3% | **97.8%** |
| Answers with every expected point | 47 | 54 | **56** |
| Judge's contradiction flags | 3 | 4 | 0 |

The one error comes from an article that was not retrieved (sus art. 11), and the judge did not catch it.

A caveat: the reading rules were written from the four errors of the previous run, and those four questions now pass.
That is weaker evidence than the other 65. On those 65 the review found one new error, t032, and it comes from an
article that was not retrieved, not from a misreading. In the previous run, t032 said that the sources do not settle
the question.
