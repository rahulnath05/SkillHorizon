"""Per-skill answer-length cue report (authoring aid).
Usage: python3 generator/cue_report.py [-v] SKILL [SKILL...]
Shows, per skill, how often the correct option is the longest; -v lists those items."""
import sys, os, importlib.util
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import dsl
verbose = '-v' in sys.argv
for sid in [a for a in sys.argv[1:] if a != '-v']:
    dsl.QUESTIONS.clear(); dsl.DESCRIPTORS.clear()
    spec = importlib.util.spec_from_file_location('c_' + sid.replace('-', '_'), os.path.join(HERE, '..', 'content', sid + '.py'))
    spec.loader.exec_module(importlib.util.module_from_spec(spec))
    n = longest = hard = shortest = 0; rows = []
    for q in dsl.QUESTIONS:
        if q['fmt'] not in ('single_choice', 'choice_with_justification'):
            continue
        n += 1
        c = [o['text'] for o in q['opts'] if o['correct']][0]
        dmax = max(len(o['text']) for o in q['opts'] if not o['correct'])
        if len(c) > dmax:
            longest += 1; rows.append((q['level'], round(len(c) / dmax, 2), c))
        if len(c) < min(len(o['text']) for o in q['opts'] if not o['correct']):
            shortest += 1
        if len(c) > 1.5 * dmax:
            hard += 1
    short = [o['why'] for q in dsl.QUESTIONS for o in q['opts'] if len(o['why'].strip()) < 5]
    if short: print(f'  !! {len(short)} explanations under 5 chars: {short}')
    print(f'{sid}: correct longest {longest}/{n} ({100*longest//max(n,1)}%), >1.5x: {hard}, correct shortest {shortest} ({100*shortest//max(n,1)}%)')
    if verbose:
        for lv, ratio, c in rows:
            print(f'   L{lv} {ratio}  {c}')
