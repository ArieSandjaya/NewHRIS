#!/usr/bin/env python3
"""Independent verification of the replayed authorization seed against the application's own routes.

Usage: check_authz.py <authz_replay.sqlite> <orangehrm-main/src/plugins>
Exit code 1 if referential integrity fails; route coverage gaps are reported, not hidden.
"""
import glob
import os
import re
import sqlite3
import sys

import yaml

db = sqlite3.connect(sys.argv[1])
plugins = sys.argv[2]
bad = 0


def q(sql, *a):
    return db.execute(sql, a).fetchall()


def section(t):
    print(f'\n== {t}')


section('Referential integrity')
checks = {
    'user_role_screen -> screen': 'SELECT count(*) FROM ohrm_user_role_screen x LEFT JOIN ohrm_screen s ON s.id=x.screen_id WHERE s.id IS NULL',
    'user_role_screen -> role': 'SELECT count(*) FROM ohrm_user_role_screen x LEFT JOIN ohrm_user_role r ON r.id=x.user_role_id WHERE r.id IS NULL',
    'user_role_data_group -> data_group': 'SELECT count(*) FROM ohrm_user_role_data_group x LEFT JOIN ohrm_data_group d ON d.id=x.data_group_id WHERE d.id IS NULL',
    'user_role_data_group -> role': 'SELECT count(*) FROM ohrm_user_role_data_group x LEFT JOIN ohrm_user_role r ON r.id=x.user_role_id WHERE r.id IS NULL',
    'api_permission -> data_group': 'SELECT count(*) FROM ohrm_api_permission x LEFT JOIN ohrm_data_group d ON d.id=x.data_group_id WHERE d.id IS NULL',
    'api_permission -> module': 'SELECT count(*) FROM ohrm_api_permission x LEFT JOIN ohrm_module m ON m.id=x.module_id WHERE m.id IS NULL',
    'screen -> module': 'SELECT count(*) FROM ohrm_screen x LEFT JOIN ohrm_module m ON m.id=x.module_id WHERE m.id IS NULL',
    'data_group_screen -> data_group': 'SELECT count(*) FROM ohrm_data_group_screen x LEFT JOIN ohrm_data_group d ON d.id=x.data_group_id WHERE d.id IS NULL',
    'data_group_screen -> screen': 'SELECT count(*) FROM ohrm_data_group_screen x LEFT JOIN ohrm_screen s ON s.id=x.screen_id WHERE s.id IS NULL',
}
for k, sql in checks.items():
    n = q(sql)[0][0]
    bad += n > 0
    print(f'  {"FAIL" if n else "ok  "} {k}: {n} orphans')

section('Duplicates')
dups = {
    'screen (module, url)': 'SELECT module_id, action_url, count(*) FROM ohrm_screen GROUP BY 1,2 HAVING count(*)>1',
    'user_role_screen (screen, role)': 'SELECT screen_id, user_role_id, count(*) FROM ohrm_user_role_screen GROUP BY 1,2 HAVING count(*)>1',
    'user_role_data_group (data_group, role, self)': 'SELECT data_group_id, user_role_id, self, count(*) FROM ohrm_user_role_data_group GROUP BY 1,2,3 HAVING count(*)>1',
    'data_group name': 'SELECT name, count(*) FROM ohrm_data_group GROUP BY 1 HAVING count(*)>1',
    'api_permission api_name': 'SELECT api_name, count(*) FROM ohrm_api_permission GROUP BY 1 HAVING count(*)>1',
}
for k, sql in dups.items():
    rows = q(sql)
    print(f'  {"warn" if rows else "ok  "} {k}: {len(rows)}')
    for r in rows[:5]:
        print('      ', r)

# ---------------------------------------------------------------- routes
section('Routes in the application')
routes = []
for f in glob.glob(os.path.join(plugins, '*/config/routes.yaml')):
    for name, d in (yaml.safe_load(open(f)) or {}).items():
        routes.append((name, d, f))
print(f'  {len(routes)} routes in {len(set(r[2] for r in routes))} plugins')

# controller class hierarchy -> which controllers are permission-checked screens / public
parents, files = {}, {}
for f in glob.glob(os.path.join(plugins, '*/**/*.php'), recursive=True):
    if '/test/' in f:
        continue
    t = open(f, errors='ignore').read()
    m = re.search(r'\n(?:abstract )?class\s+(\w+)(?:\s+extends\s+(\w+))?(?:\s+implements\s+([\w,\s\\]+))?', t)
    ns = re.search(r'\nnamespace\s+([\w\\]+);', t)
    if m:
        # key by namespace so same-named controllers in different plugins do not overwrite each other
        parents[(ns.group(1) if ns else '') + '\\' + m.group(1)] = (m.group(2), m.group(3) or '', f, t)


short = {}
for k in parents:
    short.setdefault(k.split('\\')[-1], []).append(k)


def resolve(name, hint=None):
    cands = [k for k in short.get(name.split('\\')[-1], [])]
    if hint and hint in parents:
        return hint
    return cands[0] if cands else None


def ancestors(c, seen=None):
    seen = seen or set()
    while c and c in parents and c not in seen:
        seen.add(c)
        yield c, parents[c]
        c = resolve(parents[c][0]) if parents[c][0] else None


def is_public(c):
    return any('PublicControllerInterface' in info[1] for _, info in ancestors(c))


def is_view(c):
    return any(info[0] == 'AbstractViewController' for _, info in ancestors(c)) or c.endswith('AbstractViewController')


api_in_routes, page_need, public_api, public_page, skipped = {}, {}, set(), set(), 0
for name, d, f in routes:
    ctrl_fq = (d.get('controller') or '').split('::')[0]
    ctrl = ctrl_fq if ctrl_fq in parents else (resolve(ctrl_fq) or '')
    api = (d.get('defaults') or {}).get('_api')
    path = d.get('path', '')
    if api:
        if is_public(ctrl):
            public_api.add(api)
        else:
            api_in_routes[api] = name
    elif path.startswith('/api/'):
        skipped += 1
    elif ctrl:
        parts = [p for p in path.split('/') if p]
        if len(parts) >= 2 and not parts[0].startswith('{'):
            if is_public(ctrl):
                public_page.add((parts[0], parts[1]))
            elif is_view(ctrl):
                page_need[(parts[0], parts[1])] = name

section('API coverage: every non-public _api in routes has an api_permission row')
have = {r[0] for r in q('SELECT api_name FROM ohrm_api_permission')}
missing = sorted(set(api_in_routes) - have)
orphan = sorted(have - set(api_in_routes) - public_api)
print(f'  APIs routed (non-public): {len(api_in_routes)}   public: {len(public_api)}   permissions in seed: {len(have)}')
print(f'  routed but NO permission: {len(missing)}')
for m in missing[:15]:
    print('      ', m)
print(f'  permission but NOT routed (stale): {len(orphan)}')
for m in orphan[:15]:
    print('      ', m)
bad += bool(missing)

section('Screen coverage: every permission-checked page route has a screen row')
screens = {(r[0], r[1]) for r in q('SELECT m.name, s.action_url FROM ohrm_screen s JOIN ohrm_module m ON m.id=s.module_id')}
miss_s = sorted(k for k in page_need if k not in screens)
print(f'  page routes checked: {len(page_need)}   public pages: {len(public_page)}   screens in seed: {len(screens)}')
print(f'  routed but NO screen: {len(miss_s)}  (by design: an UNREGISTERED screen is open to every authenticated user -'
      f' see ScreenPermissionService; a registered screen with no matching role row is denied)')
for m in miss_s[:25]:
    print('      ', m, '<-', page_need[m])
unrouted = sorted(s for s in screens if s not in page_need and s not in public_page)
print(f'  screen but no page route (legacy/addon): {len(unrouted)}')
for m in unrouted[:25]:
    print('      ', m)
sys.exit(1 if bad else 0)
