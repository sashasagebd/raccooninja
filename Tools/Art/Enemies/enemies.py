import zlib, struct, json, os
# ------------------------------------------------------------------ helpers
def png(path, px, w, h):
    raw=b''.join(b'\0'+bytes(c for p in row for c in p) for row in px)
    def ch(t,d): return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw))+ch(b'IEND',b''))
def hexrgb(h): return tuple(int(h[i:i+2],16) for i in (1,3,5))

def place(W,H,rows,dx=0,dy=0):
    """Bottom-anchored: last row sits at H-2 (outline goes on H-1), horizontally centered on W/2 + dx."""
    grid=[[None]*W for _ in range(H)]
    width=max(len(r) for r in rows)
    x0=W//2-width//2+dx; y0=H-1-len(rows)+dy
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c in '. ': continue
            X,Y=x0+x,y0+y
            if 0<=X<W and 0<=Y<H: grid[Y][X]=c
    return grid
def outline(grid,W,H):
    O=[[None]*W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            if grid[y][x]: continue
            for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
                X,Y=x+dx,y+dy
                if 0<=X<W and 0<=Y<H and grid[Y][X]: O[y][x]='o'; break
    return O
def shift_rows(rows, start, end, dy):
    """Move rows[start:end] down by dy (positive) keeping the list length (used for bobbing)."""
    rows=list(rows); seg=rows[start:end]
    if dy>0:
        rows[start:end]=['']*dy+seg[:len(seg)-dy] if dy<len(seg) else ['']*len(seg)
        # merge: keep anything below that would be overwritten
    return rows
def merge(*layers):
    W=len(layers[0][0]);H=len(layers[0]); out=[[None]*W for _ in range(H)]
    for L in layers:
        for y in range(H):
            for x in range(W):
                if L[y][x]: out[y][x]=L[y][x]
    return out

OUTLINE='#191a22'
ENEMIES={}

# ------------------------------------------------------------------ RONIN RAT (Canopy melee)
rat_pal={'f':'#8a7a70','d':'#5c4f49','l':'#c2b3a8','p':'#e09a9a','b':'#3f5fa8','B':'#27396e',
         'e':'#f3f3f3','k':'#121214','s':'#cfd8e2','h':'#6b4528'}
RAT=[
"...........dd.......",
"..........dppd......",
".h.......dbbbbd.....",
"..h...BbbbbbbbB.....",
"...s.....ffffekf....",
"....s....fffffffffp.",
".....s...fffffllll..",
"......s.fffffllll...",
".......ffffffllll...",
"......fffffffllll...",
"..p...dfffffflll....",
".p.pppddffffffd.....",
"..p....dd...dd......",
".......dd...dd......",
"......ddd..ddd......",
]
def rat_frames():
    f0=RAT
    f1=list(RAT); f1[11]=".p..ppddffffffd....."; f1[10]="......dfffffflll...."; f1[9]="..p...fffffffllll..."
    return [f0,f1]
ENEMIES['RoninRat']=dict(size=(32,32),pal=rat_pal,frames=rat_frames(),dur=[0.35,0.35])

# ------------------------------------------------------------------ TERMITE SOLDIER (Trunk heavy melee)
ter_pal={'k':'#121214','a':'#c98a3c','A':'#8f5a22','l':'#e8b870','m':'#5a3414','e':'#121214','w':'#f3f3f3','j':'#3a2210'}
TERMITE=[
"........AAAAA.........",
".......AaaaaaA........",
"......AaalaaaaA.......",
"......AaaaawaaAjmmm...",
"......AaaaakaaA....m..",
"......AaaaaaaaAjmmm...",
".......AaaaaaA.....m..",
"........mmmm..........",
".......AaaaaA.........",
"......AalaaaaA........",
"......AaaaaaaA........",
".....mAaaaaaaAm.......",
"......AaaaaaaA........",
".......AAAAAA.........",
"........m..m..........",
".......mm..mm.........",
"......mmm..mmm........",
]
def termite_frames():
    f1=list(TERMITE)
    f1[3]="......AaaaawaaAjmm...."; f1[4]="......AaaaakaaA...m..."; f1[5]="......AaaaaaaaAjmm...."; f1[6]=".......AaaaaaA....m..."
    return [TERMITE,f1]
ENEMIES['TermiteSoldier']=dict(size=(32,32),pal=ter_pal,frames=termite_frames(),dur=[0.3,0.3])

# ------------------------------------------------------------------ CATERPILLAR CRAWLER (Canopy)
cat_pal={'g':'#7cc254','G':'#4e8a35','y':'#e6d25a','w':'#f3f3f3','k':'#121214','f':'#2f5524','r':'#d9524a'}
def caterpillar(phase):
    # five segments + head; segments bob in a wave
    segs=[]
    W=26
    rows=[['.']*W for _ in range(11)]
    def disc(cx,cy,r,ch):
        for y in range(len(rows)):
            for x in range(W):
                if (x-cx)**2+(y-cy)**2<=r*r: rows[y][x]=ch
    base=7
    for i in range(5):
        cx=3+i*4; cy=base-(1 if (i+phase)%2==0 else 0)
        disc(cx,cy,2.6,'g'); rows[cy+2][cx]='G'
        rows[cy-1][cx]='y'  # spot
        rows[10][cx-1]='f'; rows[10][cx+1]='f'  # feet
    hx,hy=22,base-2
    disc(hx,hy,3.2,'g'); rows[hy-1][hx+1]='w'; rows[hy-1][hx+2]='k'; rows[hy+1][hx+2]='r'
    rows[hy-4][hx-1]='f'; rows[hy-5][hx-2]='f'  # antenna
    return [''.join(r) for r in rows]
ENEMIES['CaterpillarCrawler']=dict(size=(32,32),pal=cat_pal,frames=[caterpillar(0),caterpillar(1)],dur=[0.3,0.3])

# ------------------------------------------------------------------ CROW BOMBER (flying)
crow_pal={'c':'#2c2d3d','C':'#1c1d28','g':'#4a4c66','b':'#f0a63a','w':'#f3f3f3','k':'#e04848'}
CROW_UP=[
"....gg............",
"...gcg............",
"..gccg......cc....",
"..gccg.....cccc...",
"...gcc....ccwkcb..",
"....cccccccccccbb.",
".....ccccccccc....",
"......cCcccC......",
".......C...C......",
]
CROW_DOWN=[
"..................",
"..................",
"............cc....",
"...........cccc...",
"..........ccwkcb..",
"...gcccccccccccbb.",
"..gcccccccccccc...",
"..gccgcCcccC......",
"...gg..C...C......",
]
ENEMIES['CrowBomber']=dict(size=(32,32),pal=crow_pal,frames=[CROW_UP,CROW_DOWN],dur=[0.15,0.15])

# ------------------------------------------------------------------ BARK BEETLE (Trunk charger)
bee_pal={'s':'#6b4426','S':'#4a2d17','h':'#9a6a3c','l':'#c79a64','k':'#140e0a','j':'#e8dcc0','w':'#f3f3f3','e':'#d94a3a'}
BEETLE=[
"......SSSSSSS..........",
"....SSssssssSSS........",
"...SsshlssssssSS.......",
"..SsshlsssSssssS.kkk...",
"..SsssssssSsssssSkkkk..",
"..SsssssssSsssssSkekkj.",
"..SSssssssSssssSSkkkk.j",
"...SSSSSSSSSSSSS.kkk...",
"....k..k...k..k........",
"...k..k...k..k.........",
]
def beetle_frames():
    f1=list(BEETLE); f1[8]="...k..k...k..k........."; f1[9]="....k..k...k..k........"
    return [BEETLE,f1]
ENEMIES['BarkBeetle']=dict(size=(32,32),pal=bee_pal,frames=beetle_frames(),dur=[0.25,0.25])

# ------------------------------------------------------------------ SPORE PUFF (Trunk turret)
spo_pal={'p':'#9a5fb0','P':'#6a3a80','l':'#d6a8e6','w':'#f3f3f3','k':'#121214','t':'#e9dcc8','T':'#b8a88f'}
PUFF=[
".......PPPPP.......",
".....PPpplppPP.....",
"....PpplwlppppP....",
"...PppppppplwppP...",
"..PpplwppppppppP...",
"..PppppppplwpppP...",
"..PPpppppppppppPP..",
"...PPPPPPPPPPPPP...",
".....ttttttttt.....",
".....tktttttkt.....",
".....ttttttttt.....",
".....TttttttTT.....",
"......TTTTTTT......",
]
def puff_frames():
    f1=list(PUFF); f1=[".................."]+f1[:7]+f1[8:]  # cap drops 1px (breathing)
    return [PUFF,f1]
ENEMIES['SporePuff']=dict(size=(32,32),pal=spo_pal,frames=puff_frames(),dur=[0.5,0.5])

# ------------------------------------------------------------------ build
if __name__=='__main__':
    preview=[]
    meta={}
    for name,e in ENEMIES.items():
        W,H=e['size']; pal={k:hexrgb(v) for k,v in e['pal'].items()}; pal['o']=hexrgb(OUTLINE)
        frames=[]
        for i,rows in enumerate(e['frames']):
            main=place(W,H,rows)
            ol=outline(main,W,H)
            for lname,L in (('Outline',ol),('Main',main)):
                png(f'{name}_{lname}_{i}.png',[[pal[c]+(255,) if c else (0,0,0,0) for c in row] for row in L],W,H)
            frames.append(merge(ol,main))
        preview.append((name,frames,pal,W,H))
        meta[name]=dict(w=W,h=H,frames=len(frames),dur=e['dur'],pal=[OUTLINE]+list(e['pal'].values()))
    json.dump(meta,open('meta.json','w'))
    S=6; pad=8
    pw=sum((W*S+pad)*len(fr) for _,fr,_,W,_ in preview)+pad*len(preview)*2
    ph=max(H for *_,H in preview)*S
    img=[[(60,90,60,255)]*pw for _ in range(ph)]
    x=0
    for name,frames,pal,W,H in preview:
        for fr in frames:
            for y in range(H):
                for xx in range(W):
                    c=fr[y][xx]
                    if not c: continue
                    for a in range(S):
                        for b in range(S): img[y*S+a][x+xx*S+b]=pal[c]+(255,)
            x+=W*S+pad
        x+=pad*2
    png('preview.png',img,pw,ph)
    print('ok', list(meta))
