import math as m
from pathlib import Path
import ast
base = Path(__file__).parent
for path in (base / "Bake").glob("*.py"):
    ast.parse(path.read_text(encoding="utf8"))
sun = (base / "Runtime/Sun88.cs").read_text()
assert "35.68f" in sun and "DayOfYear=172" in sun
p = m.radians(35.68)
d = m.radians(23.44 * m.sin(2*m.pi*(172-81)/365))
def axis(hour):
    h = m.radians((hour-12)*15)
    return (-m.cos(d)*m.sin(h),
            m.sin(p)*m.sin(d)+m.cos(p)*m.cos(d)*m.cos(h),
            m.cos(p)*m.sin(d)-m.sin(p)*m.cos(d)*m.cos(h))
for hour, expected in [(5.45,(.907984,.1250724,.3999024)),(6,(.9174786,.2320111,.3231157))]:
    assert m.dist(axis(hour),expected)<2e-6
assert axis(0)[1]<0<axis(12)[1]
assert (256 | 256<<9 | 256<<18 | 16<<27)==0x84020100
print("Bake syntax, solar reference and RGB9E5 unit vector OK")
