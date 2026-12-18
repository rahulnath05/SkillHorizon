"""Tiny authoring DSL for assessment content files (content/<SKILL_ID>.py).

Each content file calls:
  L(level, know=, do=, indep=, scope=, oos=, mistakes=[...], subs=[(name, description), ...])
  S(level, sub_no, style, stem, [(text, why), ...], k=, d=, ...)   single choice, FIRST option is the correct one
  M(level, sub_no, stem, ok=[(text, why)...], bad=[(text, why)...], k=, d=)   multi-select, partial credit
  R(level, sub_no, stem, [(text, why), ...] in the CORRECT order, k=, d=)   ranking
  J(level, sub_no, style, stem, [(text, why), ...], rubric=[(criterion, pts, full, partial, none)], strong=, weak=, k=, d=)
      choice + short written justification, FIRST option correct, AI-graded with the rubric
Common keyword args: k = family idea (same k at the same level = same family), d = difficulty 0..1,
s = estimated seconds, x = overall explanation, code = snippet, lang = snippet language,
fact=True = answer depends on time-sensitive facts (licensing, retired tools, error codes, renames, versions).
The build script shuffles option order deterministically, so authors always put the answer first.
"""
DESCRIPTORS = {}
QUESTIONS = []

DEFAULT_SECONDS = {1: 45, 2: 60, 3: 90, 4: 100, 5: 120}

def L(level, know, do, indep, scope, oos, mistakes, subs):
    DESCRIPTORS[level] = dict(know=know, do=do, indep=indep, scope=scope, oos=oos,
                              mistakes=list(mistakes), subs=list(subs))

def _q(level, sub, style, fmt, stem, opts, k, d, s=None, x=None, code=None, lang=None, **extra):
    QUESTIONS.append(dict(level=level, sub=sub, style=style, fmt=fmt, stem=stem, opts=opts, k=k, d=d,
                          s=s or DEFAULT_SECONDS[level], x=x, code=code, lang=lang, **extra))

def S(level, sub, style, stem, opts, k, d, **kw):
    o = [dict(text=t, why=w, correct=(i == 0), rank=None) for i, (t, w) in enumerate(opts)]
    _q(level, sub, style, 'single_choice', stem, o, k, d, **kw)

def M(level, sub, stem, ok, bad, k, d, **kw):
    o = [dict(text=t, why=w, correct=True, rank=None) for t, w in ok] + \
        [dict(text=t, why=w, correct=False, rank=None) for t, w in bad]
    _q(level, sub, 'multi_select', 'multi_select', stem, o, k, d, **kw)

def R(level, sub, stem, ordered, k, d, **kw):
    o = [dict(text=t, why=w, correct=False, rank=i + 1) for i, (t, w) in enumerate(ordered)]
    _q(level, sub, 'ranking', 'ranking', stem, o, k, d, **kw)

def J(level, sub, style, stem, opts, rubric, k, d, strong=None, weak=None, **kw):
    o = [dict(text=t, why=w, correct=(i == 0), rank=None) for i, (t, w) in enumerate(opts)]
    kw.setdefault('s', 240)
    _q(level, sub, style, 'choice_with_justification', stem, o, k, d,
       rubric=[dict(criterion=c, pts=p, full=f, partial=pa, none=n) for c, p, f, pa, n in rubric],
       strong=strong, weak=weak, **kw)
