#!/usr/bin/env python3
"""Proves the nested-set SQL used by SubunitService, by executing the SAME statements on SQLite and checking invariants
after every operation, over many random add/delete sequences.

  add child under P (R = P.rgt, L = P.level):
      UPDATE t SET rgt = rgt + 2 WHERE rgt >= R;   UPDATE t SET lft = lft + 2 WHERE lft > R;   INSERT (lft=R, rgt=R+1, level=L+1)
  delete node N (A = N.lft, B = N.rgt, W = B - A + 1):
      DELETE WHERE lft >= A AND rgt <= B;   UPDATE t SET lft = lft - W WHERE lft > B;   UPDATE t SET rgt = rgt - W WHERE rgt > B
"""
import random, sqlite3, sys

def check(db):
    rows = db.execute('SELECT id, lft, rgt, level FROM t ORDER BY lft').fetchall()
    n = len(rows)
    assert n >= 1, 'tree empty'
    nums = sorted([r[1] for r in rows] + [r[2] for r in rows])
    assert nums == list(range(1, 2 * n + 1)), f'lft/rgt are not exactly 1..2n: {nums[:12]}...'
    stack = []
    for id_, lft, rgt, level in rows:                      # rows are in lft order = document order
        assert lft < rgt, f'node {id_} lft>=rgt'
        while stack and stack[-1][1] < lft:                # leave finished ancestors
            stack.pop()
        if stack:
            assert rgt < stack[-1][1], f'node {id_} not nested in its ancestor'
        assert level == len(stack), f'node {id_} level {level} != depth {len(stack)}'
        stack.append((id_, rgt))
    root = rows[0]
    assert root[1] == 1 and root[2] == 2 * n and root[3] == 0, 'root must span 1..2n at level 0'

def add(db, parent_id):
    R, L = db.execute('SELECT rgt, level FROM t WHERE id=?', [parent_id]).fetchone()
    db.execute('UPDATE t SET rgt = rgt + 2 WHERE rgt >= ?', [R])
    db.execute('UPDATE t SET lft = lft + 2 WHERE lft > ?', [R])
    return db.execute('INSERT INTO t (lft, rgt, level) VALUES (?, ?, ?)', [R, R + 1, L + 1]).lastrowid

def delete(db, node_id):
    A, B = db.execute('SELECT lft, rgt FROM t WHERE id=?', [node_id]).fetchone()
    W = B - A + 1
    db.execute('DELETE FROM t WHERE lft >= ? AND rgt <= ?', [A, B])
    db.execute('UPDATE t SET lft = lft - ? WHERE lft > ?', [W, B])
    db.execute('UPDATE t SET rgt = rgt - ? WHERE rgt > ?', [W, B])
    return (B - A + 1) // 2

def run(seed, steps):
    rnd = random.Random(seed)
    db = sqlite3.connect(':memory:')
    db.execute('CREATE TABLE t (id INTEGER PRIMARY KEY AUTOINCREMENT, lft INT, rgt INT, level INT)')
    db.execute('INSERT INTO t (lft, rgt, level) VALUES (1, 2, 0)')
    adds = dels = 0
    for _ in range(steps):
        ids = [r[0] for r in db.execute('SELECT id FROM t WHERE level > 0')]
        if ids and rnd.random() < 0.35:
            before = db.execute('SELECT COUNT(*) FROM t').fetchone()[0]
            removed = delete(db, rnd.choice(ids))
            assert db.execute('SELECT COUNT(*) FROM t').fetchone()[0] == before - removed
            dels += 1
        else:
            add(db, rnd.choice([r[0] for r in db.execute('SELECT id FROM t')]))
            adds += 1
        check(db)
    return adds, dels, db.execute('SELECT COUNT(*) FROM t').fetchone()[0]

tot_a = tot_d = ops = 0
for seed in range(300):
    a, d, n = run(seed, 120)
    tot_a += a; tot_d += d; ops += a + d
print(f'300 random trees x 120 operations = {ops} operations ({tot_a} adds, {tot_d} subtree deletes); invariants held after every one')
# the cases people get wrong, explicitly
db = sqlite3.connect(':memory:'); db.execute('CREATE TABLE t (id INTEGER PRIMARY KEY AUTOINCREMENT, lft INT, rgt INT, level INT)'); db.execute('INSERT INTO t (lft,rgt,level) VALUES (1,2,0)')
a = add(db, 1); b = add(db, 1); c = add(db, a); check(db)
print('root with 2 children, first child with 1 child:', db.execute('SELECT id,lft,rgt,level FROM t ORDER BY lft').fetchall())
delete(db, a); check(db)                                   # deleting a subtree that is not last
print('after deleting the first child (and its child):', db.execute('SELECT id,lft,rgt,level FROM t ORDER BY lft').fetchall())
