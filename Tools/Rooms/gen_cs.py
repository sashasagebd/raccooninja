import json
from rooms2 import SHELVED  # rooms kept but left off the floors
R=json.load(open('rooms.json'))+json.load(open('rooms2.json'))
specs=[]
for r in R:
    rows=',\n'.join('                    "%s"'%row.replace('\\', '\\\\') for row in r['rows'])  # '\\' (stair down) needs escaping
    if any(len(d) > 4 and d[4] for d in r['doors']):  # the mock-up builder can't mark gated doors yet: paint those rooms by hand
        raise SystemExit(f"{r['name']}: gated doors (a 5th door item) aren't supported in mock-ups yet")
    doors=', '.join('(Side.%s, %d, %d, %d)'%tuple(d[:4]) for d in r['doors'])
    doorlist=('new[] { ' + doors + ' }') if doors else 'System.Array.Empty<(Side, int, int, int)>()'
    types=', '.join('"%s"'%t for t in r['types'])
    sp=sorted(r['spawns'], key=lambda t:(-t[2], t[1]))
    spawns=', '.join("('%s', %sf, \"%s\", %d)"%(t[0],t[3],t[4] if len(t)>4 else 'A',t[5] if len(t)>5 else 1) for t in sp)
    shelf='\n                Shelved = true,' if r['name'] in SHELVED else ''
    mask=('\n                Types = ' + ' | '.join('RoomTypeMask.' + t for t in r['allowed']) + ',') if r.get('allowed') else ''
    specs.append(f'''            new Spec
            {{
                Name = "{r['name']}", Cells = new Vector2Int({r['cells'][0]}, {r['cells'][1]}), Biome = RoomBiome.{r['biome']},
                Idea = "{r['idea']}",
                EnemyTypes = {('new[] { ' + types + ' }') if types else 'System.Array.Empty<string>()'},
                Doors = {doorlist},{shelf}{mask}
                Chances = {('new[] { ' + spawns + ' }') if spawns else 'System.Array.Empty<(char, float, string, int)>()'},
                Rows = new[]
                {{
{rows},
                }},
            }},''')
import os
p=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Scripts', 'Editor', 'RoomMockups.cs')
s=open(p).read()
head='        private static readonly Spec[] Specs =\n        {\n'
a=s.index(head)+len(head); b=s.index('        };\n\n        [MenuItem')
open(p,'w').write(s[:a]+'\n'.join(specs)+'\n'+s[b:])
print(len(R),'rooms written')
