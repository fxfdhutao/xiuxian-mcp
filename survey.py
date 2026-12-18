"""Read-only inventory of menus. Never invokes action buttons."""
import game as g,json,time
from pathlib import Path

def describe(rs):
    top=min(r['y'] for r in rs if r['role']=='TabItem')
    end=next(r['y'] for r in rs if r['id']=='WorldTabItem')-34
    return [r for r in rs if top+6<r['y']<end and r['role'] in ('Button','RadioButton','CheckBox','TabItem','Edit','ComboBox','TreeItem','Slider','List') and (r['name'] or r['id']) and not r['id'].startswith('PART_')]

def entry(rs):
    return list(dict.fromkeys(r['role']+' '+(r['name'] or '#'+r['id']) for r in describe(rs) if r['role']!='TabItem'))

if __name__=='__main__':
    h=g.target(0)
    start=g.rows(h)
    tabs=[r for r in start if r['role']=='TabItem' and r['y']<22]
    orig=next(r['name'] for r in tabs if r['selected'])
    menus={}
    try:
        for tab in tabs:
            name=tab['name']
            _,rs=g.navigate(name)
            inner=[r for r in describe(rs) if r['role']=='TabItem' and r['enabled']]
            menus[name]={'':entry(rs)}
            print(name,[t['name'] for t in inner],flush=True)
            if inner:
                prev=next((t['name'] for t in inner if t['selected']),None)
                for t in inner:
                    if t['selected']: continue
                    r=next(r for r in describe(rs) if r['role']=='TabItem' and r['name']==t['name'])
                    g.activate(h,r)
                    time.sleep(.2)
                    rs=g.rows(h)
                    if not any(r['name']==t['name'] and r['selected'] for r in rs):raise RuntimeError(t['name'])
                    menus[name][t['name']]=entry(rs)
                if prev:
                    menus[name][prev]=menus[name].pop('')
                    g.activate(h,next(r for r in describe(rs) if r['role']=='TabItem' and r['name']==prev))
            Path('menus.json').write_text(json.dumps(menus,ensure_ascii=False,indent=2),encoding='utf8')
    finally:
        g.navigate(orig)
