# Loading this bank in SkillHorizon

- **DDL:** `src/building-blocks/SkillHorizon.Database/Scripts/Domain/0027_skill_assessment_bank.sql` creates schema `skill_bank` and all 11 tables (adapted FKs for this product).
- **Seeds:** copies under `Scripts/SkillBank/` (from `sql/seed_*.sql` here, each prefixed with `SET search_path TO skill_bank, public;`) load on API/worker startup via `SchemaMigrator.ApplySkillBankSeed` after domain migrations and catalogue seed. DbUp runs these scripts **without** an outer transaction because each seed file uses `BEGIN`/`COMMIT`.
- **Canonical source:** keep editing `content/*.py` and regenerate `sql/` with `generator/build.py`; then refresh `Scripts/SkillBank/` from `sql/`.

Manual load (e.g. after changing only seed files):

```bash
psql "$DOMAIN_URL" -v ON_ERROR_STOP=1 -f src/building-blocks/SkillHorizon.Database/Scripts/Domain/0027_skill_assessment_bank.sql
for f in src/building-blocks/SkillHorizon.Database/Scripts/SkillBank/*.sql; do psql "$DOMAIN_URL" -v ON_ERROR_STOP=1 -f "$f"; done
```