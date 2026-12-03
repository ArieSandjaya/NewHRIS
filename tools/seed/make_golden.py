#!/usr/bin/env python3
"""Export the authorization seed as JSON and compute GOLDEN expected permissions with an independent
Python implementation of the PHP semantics (ScreenPermissionService, DataGroupService/DataGroupDao).
The C# tests load both files; any disagreement between C# and this reference fails the test.

Usage: make_golden.py <authz_replay.sqlite> <out_dir>"""
import itertools
import json
import os
import sqlite3
import sys

db = sqlite3.connect(sys.argv[1])
out = sys.argv[2]
os.makedirs(out, exist_ok=True)


def rows(sql):
    cur = db.execute(sql)
    cols = [d[0] for d in cur.description]
    return [dict(zip(cols, r)) for r in cur.fetchall()]


b = lambda v: bool(v) if v is not None else False   # noqa: E731  (NULL flag == false, as in the PHP entities)

roles = rows('SELECT id, name FROM ohrm_user_role ORDER BY id')
modules = rows('SELECT id, name FROM ohrm_module ORDER BY id')
screens = rows('SELECT id, module_id AS moduleId, action_url AS actionUrl FROM ohrm_screen ORDER BY id')
sp = [dict(screenId=r['screen_id'], roleId=r['user_role_id'], r=b(r['can_read']), c=b(r['can_create']), u=b(r['can_update']), d=b(r['can_delete']))
      for r in rows('SELECT * FROM ohrm_user_role_screen ORDER BY id')]
dgs = rows('SELECT id, name FROM ohrm_data_group ORDER BY id')
dgp = [dict(dgId=r['data_group_id'], roleId=r['user_role_id'], self=b(r['self']), r=b(r['can_read']), c=b(r['can_create']), u=b(r['can_update']), d=b(r['can_delete']))
       for r in rows('SELECT * FROM ohrm_user_role_data_group ORDER BY id')]
aps = rows('SELECT api_name AS apiName, data_group_id AS dgId FROM ohrm_api_permission ORDER BY id')
seed = dict(roles=roles, modules=modules, screens=screens, screenPermissions=sp, dataGroups=dgs, dataGroupPermissions=dgp, apiPermissions=aps)
json.dump(seed, open(os.path.join(out, 'authz_seed.json'), 'w'), indent=0)

rid = {r['name']: r['id'] for r in roles}
mname = {m['id']: m['name'] for m in modules}
dgname = {d['id']: d['name'] for d in dgs}
screen_by = {}
for s in screens:
    screen_by.setdefault((mname[s['moduleId']], s['actionUrl']), []).append(s['id'])


def orp(rs):
    return [any(x['r'] for x in rs), any(x['c'] for x in rs), any(x['u'] for x in rs), any(x['d'] for x in rs)]


def api_perm(api, role_names):                       # DataGroupService::getApiPermissions (ignores `self`)
    ids = {rid[n] for n in role_names if n in rid}
    dg_ids = {a['dgId'] for a in aps if a['apiName'] == api}
    return orp([p for p in dgp if p['roleId'] in ids and p['dgId'] in dg_ids])


def screen_perm(module, url, role_names):            # ScreenPermissionService::getScreenPermissions
    ids = {rid[n] for n in role_names if n in rid}
    sids = set(screen_by.get((module, url), []))
    found = [p for p in sp if p['roleId'] in ids and p['screenId'] in sids]
    if not found:
        return [False] * 4 if sids else [True] * 4   # unregistered screen -> open; registered w/o row -> denied
    return orp(found)


def dg_perm(dg, role_names, self_flag):              # BasicUserRoleManager::getDataGroupPermissions
    ids = {rid[n] for n in role_names if n in rid}
    dids = {d['id'] for d in dgs if d['name'] == dg}
    return orp([p for p in dgp if p['roleId'] in ids and p['dgId'] in dids and p['self'] == self_flag])


scenarios = [[], ['Admin'], ['ESS'], ['Admin', 'ESS'], ['ESS', 'Supervisor'], ['ESS', 'ProjectAdmin'], ['ESS', 'HiringManager', 'Interviewer'],
             ['ESS', 'Supervisor', 'Reviewer'], ['ESS', 'ProjectAdmin', 'HiringManager', 'Interviewer', 'Supervisor', 'Reviewer'], ['Nonexistent']]
api_names = sorted({a['apiName'] for a in aps})
screen_keys = sorted(screen_by) + [('pim', 'notRegisteredAnywhere'), ('help', 'help'), ('nomodule', 'x')]
golden = []
for rn in scenarios:
    golden.append(dict(
        roles=rn,
        api={a: api_perm(a, rn) for a in api_names},
        screen={f'{m}/{u}': screen_perm(m, u, rn) for m, u in screen_keys},
        dataGroup={f'{d["name"]}|{int(s)}': dg_perm(d['name'], rn, s) for d in dgs for s in (False, True)}))
json.dump(dict(scenarios=golden, apiNames=api_names, screenKeys=[f'{m}/{u}' for m, u in screen_keys]), open(os.path.join(out, 'authz_golden.json'), 'w'))
print(f'seed: {len(roles)} roles, {len(screens)} screens, {len(sp)} screen perms, {len(dgs)} data groups, {len(dgp)} dg perms, {len(aps)} api perms')
print(f'golden: {len(scenarios)} scenarios x ({len(api_names)} apis + {len(screen_keys)} screens + {len(dgs) * 2} data-group lookups)')
# sanity on the reference itself
adm = golden[1]
print('sanity: Admin can read JobTitleAPI ->', adm['api'].get('OrangeHRM\\Admin\\Api\\JobTitleAPI'), '| ESS ->', golden[2]['api'].get('OrangeHRM\\Admin\\Api\\JobTitleAPI'))
print('sanity: ESS screen admin/viewJobTitleList ->', golden[2]['screen'].get('admin/viewJobTitleList'), '| unregistered ->', golden[2]['screen']['pim/notRegisteredAnywhere'])
