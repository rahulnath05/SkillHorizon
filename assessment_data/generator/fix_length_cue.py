#!/usr/bin/env python3
"""One-off edit helper: shortens correct options (moving the full wording into the explanation)
and lengthens chosen distractors, to remove the 'longest answer is right' cue. Keyed by text prefix."""
import json, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

def scan_literal(s, i):
    # s[i] == '"'; return index after closing quote
    j = i + 1
    while True:
        if s[j] == '\\': j += 2; continue
        if s[j] == '"': return j + 1
        j += 1

def unesc(t): return t.encode('latin-1', 'backslashreplace').decode('unicode_escape') if False else t.replace('\\"', '"').replace('\\\\', '\\')
def esc(t): return t.replace('\\', '\\\\').replace('"', '\\"')

def apply(path, correct, distract):
    s = open(path, encoding='utf-8').read()
    for prefix, new in correct.items():
        key = '("' + esc(prefix)
        n = s.count(key)
        if n != 1: sys.exit(f'{os.path.basename(path)}: prefix found {n}x: {prefix}')
        a = s.index(key) + 1; b = scan_literal(s, a)
        old_text = unesc(s[a + 1:b - 1])
        c = s.index('"', b); d = scan_literal(s, c)
        old_why = unesc(s[c + 1:d - 1])
        rest = old_why[len('Correct: '):] if old_why.startswith('Correct: ') else old_why
        rest = rest[:1].upper() + rest[1:]
        full = old_text.rstrip('.')
        new_why = f'Correct: {full}. {rest}'
        s = s[:a] + '"' + esc(new) + '"' + s[b:c] + '"' + esc(new_why) + '"' + s[d:]
    for prefix, new in distract.items():
        key = '("' + esc(prefix)
        n = s.count(key)
        if n != 1: sys.exit(f'{os.path.basename(path)}: distractor prefix found {n}x: {prefix}')
        a = s.index(key) + 1; b = scan_literal(s, a)
        s = s[:a] + '"' + esc(new) + '"' + s[b:]
    open(path, 'w', encoding='utf-8').write(s)
    print(os.path.basename(path), 'edited', len(correct), 'correct,', len(distract), 'distractors')

if __name__ == '__main__':
    spec = json.load(open(sys.argv[1], encoding='utf-8'))
    for sid, d in spec.items():
        apply(os.path.join(ROOT, 'content', sid + '.py'), d.get('correct', {}), d.get('distract', {}))
