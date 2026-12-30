"""Run from Source. Disposable component probe only, no user database input."""
import sqlite3, tempfile, time, statistics
from pathlib import Path
from contextlib import closing

def run(db, folder, label):
    checks, copies = [], []
    for n in range(3):
        start = time.perf_counter()
        assert db.execute("pragma integrity_check").fetchall() == [("ok",)]
        checks.append(round((time.perf_counter()-start)*1000, 2))
        with closing(sqlite3.connect(folder/f"{label}{n}.db")) as copy:
            start = time.perf_counter()
            db.backup(copy)
            copies.append(round((time.perf_counter()-start)*1000, 2))
    print(label, (folder/"probe.db").stat().st_size, checks, copies,
          "medians", statistics.median(checks), statistics.median(copies))

print(sqlite3.sqlite_version)
with tempfile.TemporaryDirectory() as tmp:
    folder = Path(tmp)
    with closing(sqlite3.connect(folder/"probe.db")) as db:
        db.executescript("""
        pragma journal_mode=wal;
        create table Books(Company text,Revision integer,Payload text check(json_valid(Payload)),
          primary key(Company,Revision)) strict;
        with recursive n(i) as (values(1) union all select i+1 from n where i<100000)
        insert into Books select 'Synthetic',i,json_object('Input',json_object(
          'Action',12,'Number','J'||i,'Account','A','Name',printf('%0600d',i)),
          'Document','','Party','','Legs',json_array(json_object('Account','A','Signed',1),
          json_object('Account','B','Signed',-1))) from n;
        """)
        for label in ("base","indexed"):
            if label=="indexed":
                ddl=Path("src/BookVault.Infrastructure/ScaleMigration.cs").read_text()
                db.executescript("\n".join(line for line in ddl.splitlines() if "CREATE INDEX" in line))
            print(db.execute("pragma wal_checkpoint(truncate)").fetchone())
            print(db.execute("explain query plan select Revision from Books where Company='Synthetic' and json_extract(Payload,'$.Input.Number')='J99999'").fetchall())
            run(db,folder,label)
