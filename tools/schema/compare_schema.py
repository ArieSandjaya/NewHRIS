#!/usr/bin/env python3
"""Compare entity-derived schema (schema.json) with migration-derived schema (derived.json).
Usage: compare_schema.py schema.json derived.json [--detail]"""
import collections
import json
import sys

ent = {e['table']: e for e in json.load(open(sys.argv[1]))}
der = json.load(open(sys.argv[2]))['tables']
detail = '--detail' in sys.argv


def nd(v, fam):
    """normalize a default so True/'1'/1 and 'false'/'0'/0.0/'0' compare equal"""
    if v is None:
        return None
    if isinstance(v, bool):
        return int(v)
    sv = str(v).strip().lower()
    if sv in ('true', 'false'):
        return 1 if sv == 'true' else 0
    try:
        return float(sv)
    except ValueError:
        return sv


cats = collections.defaultdict(list)
ncols = 0
for t, e in ent.items():
    if t not in der:
        cats['table missing in derived'].append(t)
        continue
    cols = {c['name']: ('col', c) for c in e['columns']}
    for r in e['relations']:
        cols.setdefault(r['column'], ('rel', r))
    for jt in e['joinTables']:
        pass
    for name, (kind, c) in cols.items():
        ncols += 1
        d = der[t].get(name)
        if d is None:
            cats['column missing in derived'].append(f'{t}.{name}')
            continue
        if kind == 'col':
            e_null = bool(c['nullable']) and not c['pk']
            e_def = c['options'].get('default')
            e_len = c['length'] if c['type'] == 'string' else None
            e_type = c['type']
        else:
            e_null = bool(c['nullable']) and not c['pk']
            e_def, e_len, e_type = None, None, None
        d_null = not d['notnull']
        if e_null != d_null:
            cats['nullable: entity NOT NULL / db NULL' if not e_null else 'nullable: entity NULL / db NOT NULL'].append(f'{t}.{name}')
        if kind == 'col' and e_def is None and d['default'] not in (None,) and d['default'] != '':
            cats['default only in db'].append(f'{t}.{name} = {d["default"]!r}')
        elif kind == 'col' and e_def is not None and nd(e_def, e_type) != nd(d['default'], e_type):
            cats['default differs'].append(f'{t}.{name} entity={e_def!r} db={d["default"]!r}')
        if kind == 'col' and e_type == 'string':
            dl = d['length'] if d['type'] == 'string' else None
            if (e_len or 255) != (dl or 255) and dl is not None:
                cats['string length differs'].append(f'{t}.{name} entity={e_len or 255} db={dl}')
        e_uns = str(c['options'].get('unsigned', '')).lower() in ('true', '1') if kind == 'col' else None
        if kind == 'col' and d['type'] in ('integer', 'smallint', 'bigint') and 'boolean' not in (e_type, d['type']) and e_uns != bool(d['unsigned']):
            cats['unsigned differs'].append(f'{t}.{name} entity={e_uns} db={d["unsigned"]}')
        if kind == 'col':
            fam = {'datetime_immutable': 'datetime'}.get(e_type, e_type)
            if fam != d['type'] and not (fam in ('boolean', 'smallint') and d['type'] in ('boolean', 'smallint', 'integer')) \
                    and not (fam == 'integer' and d['type'] in ('smallint', 'boolean', 'bigint')) and not (fam == 'array' and d['type'] == 'text'):
                cats['type family differs'].append(f'{t}.{name} entity={fam} db={d["type"]}')
print(f'compared {ncols} columns across {len(ent)} entity tables')
for k, v in sorted(cats.items(), key=lambda kv: -len(kv[1])):
    print(f'  {len(v):4}  {k}')
    for x in v[: (40 if detail else 4)]:
        print('          ', x)
tabs_only_db = sorted(set(der) - set(ent))
print(f'tables in migrations but without entity: {len(tabs_only_db)}')
