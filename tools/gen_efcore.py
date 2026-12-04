#!/usr/bin/env python3
"""schema.json -> EF Core entities + IEntityTypeConfiguration classes + DbContext.

Usage: gen_efcore.py schema.json <Ohrm.Domain dir>
The database schema itself is owned by schema.sql; EF is used for data access only (no EF migrations).
"""
import json
import os
import re
import shutil
import sys

NS = 'Ohrm.Domain'
CS_KEYWORDS = {'abstract', 'as', 'base', 'bool', 'break', 'byte', 'case', 'catch', 'char', 'checked', 'class', 'const', 'continue',
               'decimal', 'default', 'delegate', 'do', 'double', 'else', 'enum', 'event', 'explicit', 'extern', 'false', 'finally',
               'fixed', 'float', 'for', 'foreach', 'goto', 'if', 'implicit', 'in', 'int', 'interface', 'internal', 'is', 'lock',
               'long', 'namespace', 'new', 'null', 'object', 'operator', 'out', 'override', 'params', 'private', 'protected',
               'public', 'readonly', 'ref', 'return', 'sbyte', 'sealed', 'short', 'sizeof', 'static', 'string', 'struct', 'switch',
               'this', 'throw', 'true', 'try', 'typeof', 'uint', 'ulong', 'unchecked', 'unsafe', 'ushort', 'using', 'virtual',
               'void', 'volatile', 'while'}


def pascal(name):
    parts = re.split(r'[_\W]+', name)
    out = ''.join(p[:1].upper() + p[1:] for p in parts if p)
    return out if not out[:1].isdigit() else '_' + out


def cs_type(c):
    t, uns = c['type'], str(c['options'].get('unsigned', '')).lower() in ('true', '1')
    return {
        'integer': 'uint' if uns else 'int', 'smallint': 'ushort' if uns else 'short', 'bigint': 'ulong' if uns else 'long',
        'boolean': 'bool', 'datetime': 'DateTime', 'datetime_immutable': 'DateTime', 'date': 'DateTime', 'time': 'TimeSpan',
        'string': 'string', 'text': 'string', 'json': 'string', 'array': 'string', 'blob': 'byte[]',
        'decimal': 'decimal', 'float': 'double'}[t]


def main():
    schema = json.load(open(sys.argv[1]))
    out = sys.argv[2]
    ent_dir, cfg_dir = os.path.join(out, 'Entities'), os.path.join(out, 'Configurations')
    for d in (ent_dir, cfg_dir):
        shutil.rmtree(d, ignore_errors=True)
        os.makedirs(d)
    by_class = {e['class']: e for e in schema}

    # pure join table -> synthetic entity
    for e in list(schema):
        for j in e['joinTables']:
            if any(x['table'] == j['name'] for x in schema):
                continue
            own, inv = by_class[j['owner']], by_class[j['target']]
            cname = ''.join(pascal(p) for p in j['name'].replace('ohrm_', '').split('_'))
            if any(x['class'] == cname for x in schema):
                continue
            (c1, r1), (c2, r2) = j['joinColumns'][0], j['inverseJoinColumns'][0]
            schema.append({'class': cname, 'table': j['name'], 'plugin': e['plugin'], 'unique': [], 'indexes': [], 'columns': [],
                           'joinTables': [], 'relations': [
                               {'prop': pascal(own['class']).lower() if False else own['class'][0].lower() + own['class'][1:], 'kind': 'ManyToOne', 'target': own['class'], 'column': c1, 'ref': r1, 'nullable': False, 'onDelete': 'CASCADE', 'pk': True},
                               {'prop': inv['class'][0].lower() + inv['class'][1:] + 'Ref', 'kind': 'ManyToOne', 'target': inv['class'], 'column': c2, 'ref': r2, 'nullable': False, 'onDelete': 'CASCADE', 'pk': True}]})
            by_class[cname] = schema[-1]

    # property name per (class, db column)
    propname = {}
    for e in schema:
        for c in e['columns']:
            propname[(e['class'], c['name'])] = pascal(c['prop'])
    used = {e['class']: {propname[(e['class'], c['name'])] for c in e['columns']} for e in schema}
    for e in schema:
        for r in e['relations']:
            if (e['class'], r['column']) not in propname:
                n = pascal(r['column'])
                while n in used[e['class']] or n == e['class']:
                    n += 'Id'
                propname[(e['class'], r['column'])] = n
                used[e['class']].add(n)
            nav = pascal(r['prop'])
            while nav in used[e['class']] or nav == e['class']:
                nav += 'Nav'
            r['_nav'] = nav
            used[e['class']].add(nav)

    def col_info(cls, colname):
        """(csharp type, nullable) following FK chains."""
        e = by_class[cls]
        for c in e['columns']:
            if c['name'] == colname:
                return cs_type(c)
        for r in e['relations']:
            if r['column'] == colname:
                return col_info(r['target'], r['ref'])
        raise KeyError((cls, colname))

    ctx_sets = []
    for e in sorted(schema, key=lambda x: x['class']):
        cls = e['class']
        lines = [f'namespace {NS}.Entities;', '', f'/// <summary>Table <c>{e["table"]}</c> ({e["plugin"]} module).</summary>', f'public class {cls}', '{']
        decl = {c['name'] for c in e['columns']}
        for c in e['columns']:
            t = cs_type(c)
            nullable = c['nullable'] and not c['pk']
            suffix = '?' if nullable and t not in ('string', 'byte[]') else ''
            ref_suffix = '?' if nullable and t in ('string', 'byte[]') else ''
            init = ' = string.Empty;' if t == 'string' and not nullable else ('' if not (t == 'byte[]' and not nullable) else ' = Array.Empty<byte>();')
            doc = '    /// <remarks>PHP serialize() payload in the legacy app.</remarks>\n' if c['type'] == 'array' else ''
            lines.append(f'{doc}    public {t}{suffix}{ref_suffix} {propname[(cls, c["name"])]} {{ get; set; }}{init}')
        for r in e['relations']:
            if r['column'] not in decl:
                t = col_info(r['target'], r['ref'])
                nullable = r['nullable'] and not r['pk']
                lines.append(f'    public {t}{"?" if nullable else ""} {propname[(cls, r["column"])]} {{ get; set; }}')
        for r in e['relations']:
            nullable = r['nullable'] and not r['pk']
            lines.append(f'    public {r["target"]}{"?" if nullable else ""} {r["_nav"]} {{ get; set; }}' + ('' if nullable else ' = null!;'))
        lines.append('}')
        lines.append('')
        open(os.path.join(ent_dir, cls + '.cs'), 'w').write('using System;\n\n' + '\n'.join(lines))

        # configuration
        cfg = [f'using Microsoft.EntityFrameworkCore;', 'using Microsoft.EntityFrameworkCore.Metadata.Builders;', f'using {NS}.Entities;', '',
               f'namespace {NS}.Configurations;', '', f'public class {cls}EntityConfiguration : IEntityTypeConfiguration<{cls}>', '{',
               f'    public void Configure(EntityTypeBuilder<{cls}> b)', '    {', f'        b.ToTable("{e["table"]}");']
        pk = [c['name'] for c in e['columns'] if c['pk']] + [r['column'] for r in e['relations'] if r['pk'] and r['column'] not in decl]
        pk += [r['column'] for r in e['relations'] if r['pk'] and r['column'] in decl and r['column'] not in pk]
        fk_pk = [r['column'] for r in e['relations'] if r['pk']]
        pk = [x for x in fk_pk if x in pk] + [x for x in pk if x not in fk_pk]
        if e.get('pkOrder'):
            pk = list(e['pkOrder'])
        pkp = [propname[(cls, n)] for n in pk]
        cfg.append('        b.HasKey(x => ' + (f'x.{pkp[0]}' if len(pkp) == 1 else 'new { ' + ', '.join('x.' + p for p in pkp) + ' }') + ');')
        for c in e['columns']:
            p = propname[(cls, c['name'])]
            chain = f'        b.Property(x => x.{p}).HasColumnName("{c["name"]}")'
            t = c['type']
            if t == 'string':
                chain += f'.HasMaxLength({c["length"] or 255})'
            elif t == 'decimal':
                chain += f'.HasColumnType("decimal({c["precision"] or 10},{c["scale"] or 0})")'
            elif t == 'date':
                chain += '.HasColumnType("date")'
            elif t == 'text' or t == 'array':
                chain += '.HasColumnType("longtext")'
            elif t == 'json':
                chain += '.HasColumnType("json")'
            elif t == 'blob':
                chain += '.HasColumnType("longblob")'
            if c['autoinc'] and c['type'] in ('integer', 'smallint', 'bigint') and len(pk) == 1:
                chain += '.ValueGeneratedOnAdd()'
            elif c['pk']:
                chain += '.ValueGeneratedNever()'
            cfg.append(chain + ';')
        for r in e['relations']:
            if r['column'] not in decl:
                cfg.append(f'        b.Property(x => x.{propname[(cls, r["column"])]}).HasColumnName("{r["column"]}");')
        for r in e['relations']:
            tgt = by_class[r['target']]
            fkp = propname[(cls, r['column'])]
            tpk = [c['name'] for c in tgt['columns'] if c['pk']] + [x['column'] for x in tgt['relations'] if x['pk'] and x['column'] not in {c['name'] for c in tgt['columns']}]
            line = f'        b.HasOne(x => x.{r["_nav"]}).WithMany().HasForeignKey(x => x.{fkp})'
            if tpk != [r['ref']]:
                line += f'.HasPrincipalKey(x => x.{propname[(r["target"], r["ref"])]})'
            od = (r['onDelete'] or '').upper()
            line += {'CASCADE': '.OnDelete(DeleteBehavior.Cascade)', 'SET NULL': '.OnDelete(DeleteBehavior.SetNull)'}.get(od, '.OnDelete(DeleteBehavior.NoAction)')
            cfg.append(line + ';')
        cfg += ['    }', '}', '']
        open(os.path.join(cfg_dir, cls + 'EntityConfiguration.cs'), 'w').write('\n'.join(cfg))
        ctx_sets.append(cls)

    plural = lambda n: (n + 'es') if n.endswith(('s', 'x', 'ch', 'sh')) else (n[:-1] + 'ies') if (n.endswith('y') and n[-2] not in 'aeiou') else (n + 's')
    ctx = ['using Microsoft.EntityFrameworkCore;', f'using {NS}.Entities;', '', f'namespace {NS};', '',
           '/// <summary>Generated. Schema is owned by db/schema.sql; do not use EF migrations.</summary>',
           'public class OhrmDbContext : DbContext', '{', '    public OhrmDbContext(DbContextOptions<OhrmDbContext> options) : base(options) { }', '']
    names = {}
    for c in ctx_sets:
        n = plural(c)
        while n in names or n in ctx_sets:
            n += 'Set'
        names[n] = 1
        ctx.append(f'    public DbSet<{c}> {n} => Set<{c}>();')
    ctx += ['', '    protected override void OnModelCreating(ModelBuilder modelBuilder)', '    {',
            '        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OhrmDbContext).Assembly);', '    }', '}', '']
    open(os.path.join(out, 'OhrmDbContext.cs'), 'w').write('\n'.join(ctx))
    print(f'{len(ctx_sets)} entities + configurations + DbContext written to {out}')


if __name__ == '__main__':
    main()
