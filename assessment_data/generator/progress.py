"""Writes PROGRESS.md for the current build scope (scope.json) from content/*.py and last_validation.json."""
import sys, os, json, csv, collections
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..')
scope = json.load(open(os.path.join(ROOT, 'scope.json')))
done = {f[:-3] for f in os.listdir(os.path.join(ROOT, 'content')) if f.endswith('.py')}
rows = list(csv.DictReader(open(os.path.join(ROOT, '..', 'job_roles_catalog.csv'), encoding='utf-8-sig')))
fam = collections.defaultdict(set); core = collections.defaultdict(set); info = {}
for r in rows:
    if r['skill_id']:
        fam[r['skill_id']].add(r['role_family']); info[r['skill_id']] = (r['skill'], r['technology_area'])
        if r['core_or_secondary'] == 'Core': core[r['skill_id']].add(r['role_family'])
lv = {}
p = os.path.join(ROOT, 'last_validation.json')
if os.path.exists(p): lv = json.load(open(p))
buckets = [k for k in scope if k != 'note']
ids = [s for b in buckets for s in scope[b]]
n_done = sum(1 for s in ids if s in done)
out = ['# Assessment bank build progress', '', scope['note'], '',
       f'Skills in scope with content: **{n_done} / {len(ids)}**  ',
       f"Questions in last validated build: **{lv.get('counts', {}).get('question', '?')}**  ",
       f"Last validation: **{lv.get('result', 'not run')}** ({lv.get('at', '-')} IST, {lv.get('checks', '?')} checks; {lv.get('fact_recheck', '?')} questions flagged needs_fact_recheck)", '']
for b in buckets:
    out += [f'## {b} ({sum(1 for s in scope[b] if s in done)}/{len(scope[b])} written)', '',
            '| Skill | Name | Area | Role families (core) | Status |', '|---|---|---|---|---|']
    for s in scope[b]:
        nm, ar = info.get(s, ('?', '?'))
        out.append(f"| {s} | {nm} | {ar} | {len(fam[s])} ({len(core[s])}) | {'written' if s in done else 'to do'} |")
    out.append('')
out += ['Selection rule for the 37 added skills: within Data (Data engineering & integration, Analytics & BI, Data management & governance), App (Application development & low-code, Programming languages & frameworks) and AI, rank skills by the number of role families in job_roles_catalog.csv that use them, then by Core status; ties at one role family were broken by judgement towards broadly used, foundational skills.', '',
        'The other 255 role skills (skill_worklist.json) are out of scope for now.']
open(os.path.join(ROOT, 'PROGRESS.md'), 'w').write('\n'.join(out) + '\n')
print('\n'.join(out[:8]))
