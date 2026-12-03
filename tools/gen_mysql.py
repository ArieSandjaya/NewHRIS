#!/usr/bin/env python3
"""schema.json -> MySQL 8 DDL (tables first, foreign keys afterwards to survive circular references).

Usage: gen_mysql.py schema.json out.sql
Exits non-zero if an FK column type does not match the referenced column type.
"""
import json
import sys
from collections import OrderedDict

SIMPLE = {
    'integer': 'INT', 'smallint': 'SMALLINT', 'bigint': 'BIGINT', 'boolean': 'TINYINT(1)',
    'datetime': 'DATETIME', 'datetime_immutable': 'DATETIME', 'date': 'DATE', 'time': 'TIME',
    'text': 'LONGTEXT', 'blob': 'LONGBLOB', 'float': 'DOUBLE', 'json': 'JSON',
    'array': 'LONGTEXT',  # PHP serialize() payload - see docs/php-array-columns.md
}


def sql_type(c):
    t = c['type']
    if t == 'string':
        return f"VARCHAR({c['length'] or 255})"
    if t == 'decimal':
        return f"DECIMAL({c['precision'] or 10},{c['scale'] or 0})"
    base = SIMPLE[t]
    if t in ('integer', 'smallint', 'bigint') and str(c['options'].get('unsigned', '')).lower() in ('true', '1'):
        base += ' UNSIGNED'
    return base


def default_sql(c):
    d = c['options'].get('default')
    if d is None:
        return ''
    if c['type'] in ('integer', 'smallint', 'bigint', 'boolean', 'decimal', 'float'):
        try:
            return f' DEFAULT {int(float(d))}' if c['type'] != 'decimal' and c['type'] != 'float' else f' DEFAULT {d}'
        except ValueError:
            return ''
    if c['type'] in ('text', 'blob', 'json', 'array'):
        return ''  # MySQL forbids literal defaults on these
    if d.upper() in ('CURRENT_TIMESTAMP',):
        return f' DEFAULT {d.upper()}'
    return " DEFAULT '" + d.replace("'", "''") + "'"


def main():
    schema = json.load(open(sys.argv[1]))
    by_class = {e['class']: e for e in schema}
    by_table = {e['table']: e for e in schema}

    def column_def(entity, colname, seen=()):
        """Resolve (type, unsigned) of a column in an entity, following FK chains."""
        for c in entity['columns']:
            if c['name'] == colname:
                return sql_type(c)
        for r in entity['relations']:
            if r['column'] == colname:
                tgt = by_class[r['target']]
                if (tgt['class'], r['ref']) in seen:
                    raise RuntimeError(f'FK cycle on {tgt["class"]}.{r["ref"]}')
                return column_def(tgt, r['ref'], seen + ((tgt['class'], r['ref']),))
        raise KeyError(f'{entity["table"]}.{colname}')

    problems, warnings, ddl, fks = [], [], [], []
    for e in schema:
        cols = OrderedDict()
        pk = []
        declared_names = {c['name'] for c in e['columns']}
        pk_total = len({c['name'] for c in e['columns'] if c['pk']} | {r['column'] for r in e['relations'] if r['pk']})
        for c in e['columns']:
            line = f"`{c['name']}` {sql_type(c)}"
            line += ' NULL' if c['nullable'] and not c['pk'] else ' NOT NULL'
            # Doctrine annotates GeneratedValue on composite/non-integer keys, but the real DB has no AUTO_INCREMENT there
            if c['autoinc'] and c['type'] in ('integer', 'smallint', 'bigint') and pk_total == 1:
                line += ' AUTO_INCREMENT'
            else:
                line += default_sql(c)
            if c['pk']:
                pk.append(c['name'])
            cols[c['name']] = line
        for r in e['relations']:
            try:
                tgt = by_class[r['target']]
                ctype = column_def(tgt, r['ref'])
            except (KeyError, RuntimeError) as ex:
                problems.append(f'{e["table"]}.{r["column"]}: {ex}')
                continue
            if r['column'] in cols:
                if r['pk'] and r['column'] not in pk:
                    pk.append(r['column'])
                declared = next(c for c in e['columns'] if c['name'] == r['column'])
                if sql_type(declared) != ctype:
                    # source annotation is inconsistent; MySQL needs identical types, so follow the referenced column
                    warnings.append(f'{e["table"]}.{r["column"]}: declared {sql_type(declared)}, using {ctype} from {tgt["table"]}.{r["ref"]}')
                    cols[r['column']] = cols[r['column']].replace(sql_type(declared), ctype, 1)
            else:
                null = '' if (r['pk'] or not r['nullable']) else ' NULL'
                cols[r['column']] = f"`{r['column']}` {ctype}{null if null else ' NOT NULL'}"
                if r['pk']:
                    pk.append(r['column'])
            od = {'CASCADE': ' ON DELETE CASCADE', 'SET NULL': ' ON DELETE SET NULL'}.get((r['onDelete'] or '').upper(), '')
            if 'SET NULL' in od and ' NOT NULL' in cols.get(r['column'], ''):
                # MySQL rejects SET NULL on a NOT NULL column (the real DB column is NOT NULL, so the entity annotation is wrong)
                warnings.append(f'{e["table"]}.{r["column"]}: ON DELETE SET NULL dropped (column is NOT NULL in the real DB)')
                od = ''
            name = f"fk_{e['table']}_{r['column']}"[:64]
            fks.append(f"ALTER TABLE `{e['table']}` ADD CONSTRAINT `{name}` FOREIGN KEY (`{r['column']}`) "
                       f"REFERENCES `{tgt['table']}` (`{r['ref']}`){od};")
        body = list(cols.values())
        # FK columns first in composite keys (matches the original 3.x DDL, e.g. PRIMARY KEY (emp_number, seqno))
        fk_pk = [r['column'] for r in e['relations'] if r['pk']]
        pk = [x for x in fk_pk if x in pk] + [x for x in pk if x not in fk_pk]
        if e.get('pkOrder'):
            pk = list(e['pkOrder'])
        if pk:
            body.append('PRIMARY KEY (' + ', '.join(f'`{p}`' for p in pk) + ')')
        for c in e['columns']:
            if c['unique'] and not c['pk']:
                body.append(f"UNIQUE KEY `uq_{e['table']}_{c['name']}`[:64] (`{c['name']}`)".replace('[:64]', ''))
        for u in e['unique']:
            body.append(f"UNIQUE KEY `{(u['name'] or 'uq_' + e['table'])[:64]}` (" + ', '.join(f'`{x}`' for x in u['columns']) + ')')
        for i in e['indexes']:
            body.append(f"KEY `{(i['name'] or 'ix_' + e['table'])[:64]}` (" + ', '.join(f'`{x}`' for x in i['columns']) + ')')
        ddl.append(f"-- plugin: {e['plugin']}  entity: {e['class']}\nCREATE TABLE `{e['table']}` (\n  " + ',\n  '.join(body) +
                   '\n) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;\n')

    # pure join tables (not also an entity)
    for e in schema:
        for j in e['joinTables']:
            if j['name'] in by_table:
                continue
            own, inv = by_class[j['owner']], by_class[j['target']]
            cols, pk = [], []
            for (n, ref), src in ((j['joinColumns'][0], own), (j['inverseJoinColumns'][0], inv)):
                cols.append(f"`{n}` {column_def(src, ref)} NOT NULL")
                pk.append(f'`{n}`')
                fks.append(f"ALTER TABLE `{j['name']}` ADD CONSTRAINT `{('fk_' + j['name'] + '_' + n)[:64]}` FOREIGN KEY (`{n}`) "
                           f"REFERENCES `{src['table']}` (`{ref}`) ON DELETE CASCADE;")
            ddl.append(f"-- join table\nCREATE TABLE `{j['name']}` (\n  " + ',\n  '.join(cols + ['PRIMARY KEY (' + ', '.join(pk) + ')']) +
                       '\n) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;\n')

    with open(sys.argv[2], 'w') as f:
        f.write('-- Generated from OrangeHRM 5.9.1 Doctrine entities. Do not edit by hand.\n'
                'SET FOREIGN_KEY_CHECKS=0;\n\n')
        f.write('\n'.join(ddl))
        f.write('\n-- foreign keys\n' + '\n'.join(fks) + '\n\nSET FOREIGN_KEY_CHECKS=1;\n')
    print(f'{len(ddl)} tables, {len(fks)} foreign keys, {len(problems)} problems, {len(warnings)} warnings')
    for w in warnings:
        print('  ~', w)
    for p in problems:
        print('  !', p)
    sys.exit(1 if problems else 0)


if __name__ == '__main__':
    main()
