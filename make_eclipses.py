"""Maintainer tool. Pass NASA's eclipse_besselian_from_mysqldump2.csv as argv[1]."""
import csv
import sys
from datetime import datetime, timedelta
from pathlib import Path

fields = "dt x0 x1 x2 x3 y0 y1 y2 y3 d0 d1 d2 mu0 mu1 mu2 l10 l11 l12 l20 l21 l22 tan_f1 tan_f2".split()
lines = []
with open(sys.argv[1], newline="", encoding="utf-8-sig") as source:
    for row in csv.DictReader(source):
        if not 1901 <= int(row["year"]) <= 2200:
            continue
        peak = datetime.strptime("{year}-{month}-{day} {td_ge}".format(**row), "%Y-%m-%d %H:%M:%S")
        origin = peak.replace(hour=int(float(row["t0"])), minute=0, second=0)
        if origin < peak - timedelta(hours=12):
            origin += timedelta(days=1)
        delta = int((peak-origin).total_seconds())
        assert abs(delta) <= 1900 and float(row["tmin"]) == -3 and float(row["tmax"]) == 3, (peak, delta, row["tmax"])
        values = [format(float(row[k]), ".8f").rstrip("0").rstrip(".") for k in fields]
        lines.append(" ".join([origin.strftime("%Y%m%d%H"), str(delta), row["eclipse_type"][0]] + values))
assert len(lines) == 687
Path("eclipses.txt").write_bytes(("\n".join(lines)+"\n").encode("ascii"))
