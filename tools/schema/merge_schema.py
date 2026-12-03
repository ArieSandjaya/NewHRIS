#!/usr/bin/env python3
"""Merge entity-derived schema.json with migration-derived DDL truth -> schema.merged.json (+ audit report).

Policy (the real database is the source of truth, the entities only fill gaps):
  nullable   <- DB (primary-key columns are always NOT NULL)
  length     <- DB for string columns
  type       <- DB family when it differs (e.g. entity 'string' on a TEXT column would truncate data)
  unsigned   <- DB for integer types (FK columns follow the referenced column in gen_mysql)
  default    <- DB; if the DB has none but the entity annotates one, keep the entity's (reported)
Usage: merge_schema.py schema.json derived.json schema.merged.json report.json
"""
import json
import sys

ent = json.load(open(sys.argv[1]))
der = json.load(open(sys.argv[2]))['tables']
report = {'changes': [], 'kept_entity_default': [], 'tables_without_entity': [], 'not_in_db': []}

NO_DEFAULT = ('text', 'blob', 'json', 'array')
EQUIV = {('boolean', 'smallint'), ('smallint', 'boolean'), ('boolean', 'integer'), ('integer', 'boolean'), ('smallint', 'integer'),
         ('integer', 'smallint'), ('array', 'text'), ('datetime_immutable', 'datetime')}


def norm_default(v, fam):
    if v is None:
        return None
    if fam in ('boolean', 'smallint', 'integer', 'bigint'):
        if isinstance(v, bool):
            return int(v)
        s = str(v).strip().lower()
        if s in ('true', 'false'):
            return 1 if s == 'true' else 0
        try:
            return int(float(s))
        except ValueError:
            return None
    if fam in ('decimal', 'float'):
        try:
            return float(str(v))
        except ValueError:
            return None
    if isinstance(v, bool):
        return int(v)
    return v


def note(t, c, what, old, new):
    report['changes'].append({'column': f'{t}.{c}', 'what': what, 'entity': old, 'db': new})


for e in ent:
    t = e['table']
    d = der.get(t)
    if d is None:
        report['not_in_db'].append(t)
        continue
    pk_cols = {c['name'] for c in e['columns'] if c['pk']} | {r['column'] for r in e['relations'] if r['pk']}
    for c in e['columns']:
        db = d.get(c['name'])
        if db is None:
            report['not_in_db'].append(f'{t}.{c["name"]}')
            continue
        real_autoinc = c['autoinc'] and c['type'] in ('integer', 'smallint', 'bigint') and len(pk_cols) == 1
        # type
        ef = 'datetime' if c['type'] == 'datetime_immutable' else c['type']
        if ef != db['type'] and (ef, db['type']) not in EQUIV:
            note(t, c['name'], 'type', c['type'], db['type'])
            c['type'] = db['type']
            if db['type'] == 'decimal':
                c['precision'], c['scale'] = db['precision'], db['scale']
        elif c['type'] == 'float' and db['type'] == 'decimal':
            c['type'] = 'decimal'
        if c['type'] == 'decimal' and db['type'] == 'decimal':
            c['precision'], c['scale'] = db['precision'], db['scale']
        # length
        if c['type'] == 'string' and db['type'] == 'string' and db['length'] and (c['length'] or 255) != db['length']:
            note(t, c['name'], 'length', c['length'] or 255, db['length'])
            c['length'] = db['length']
        elif c['type'] == 'string' and db['type'] == 'string' and db['length'] is None and c['length'] is None:
            pass
        # nullable
        nullable = (not db['notnull']) and c['name'] not in pk_cols
        if bool(c['nullable']) != nullable:
            note(t, c['name'], 'nullable', bool(c['nullable']), nullable)
            c['nullable'] = nullable
        # unsigned
        if c['type'] in ('integer', 'smallint', 'bigint'):
            ent_uns = str(c['options'].get('unsigned', '')).lower() in ('true', '1')
            if ent_uns != bool(db['unsigned']):
                note(t, c['name'], 'unsigned', ent_uns, bool(db['unsigned']))
                if db['unsigned']:
                    c['options']['unsigned'] = 'true'
                else:
                    c['options'].pop('unsigned', None)
        # default
        if c['type'] in NO_DEFAULT or real_autoinc:
            c['options'].pop('default', None)
            continue
        dbd = norm_default(db['default'], c['type'])
        end = norm_default(c['options'].get('default'), c['type'])
        if db['default'] is not None:
            if dbd is not None and dbd != end:
                note(t, c['name'], 'default', c['options'].get('default'), db['default'])
            if dbd is not None:
                c['options']['default'] = str(dbd) if not isinstance(dbd, float) else repr(dbd)
        elif end is not None:
            report['kept_entity_default'].append(f'{t}.{c["name"]} = {c["options"]["default"]}')
    for r in e['relations']:
        db = d.get(r['column'])
        if db is None:
            report['not_in_db'].append(f'{t}.{r["column"]}')
            continue
        nullable = (not db['notnull']) and r['column'] not in pk_cols
        if bool(r['nullable']) != nullable:
            note(t, r['column'], 'nullable (FK)', bool(r['nullable']), nullable)
            r['nullable'] = nullable

ents = {e['table'] for e in ent}
report['tables_without_entity'] = sorted(set(der) - ents)
json.dump(ent, open(sys.argv[3], 'w'), indent=1)
json.dump(report, open(sys.argv[4], 'w'), indent=1)
from collections import Counter
cnt = Counter(c['what'] for c in report['changes'])
print('changes:', dict(cnt), '| kept entity default:', len(report['kept_entity_default']), '| not in db:', len(report['not_in_db']),
      '| tables without entity:', len(report['tables_without_entity']))
