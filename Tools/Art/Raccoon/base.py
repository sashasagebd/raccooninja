import zlib, struct, math, json, sys
W=H=48
PAL = {
 'o':(25,26,34), 'd':(74,78,95), 'g':(109,114,133), 'l':(180,185,201), 'm':(35,37,47),
 'w':(243,243,243), 'n':(16,17,22), 'r':(200,55,45), 'R':(126,33,28), 'p':(43,45,56),
 't':(43,45,56), 's':(162,168,185),
}
X0, Y0 = 8, 24   # local grid origin on the 48x48 canvas (feet outline lands on row 47)

def blank(): return [[None]*W for _ in range(H)]
def stamp(layer, rows, dx=0, dy=0):
    for y,row in enumerate(rows):
        for x,ch in enumerate(row):
            if ch=='.' or ch==' ': continue
            X,Y = X0+x+dx, Y0+y+dy
            if 0<=X<W and 0<=Y<H: layer[Y][X]=ch

HEAD = [
"..............dg....dg",
"..............dgg...dgg",
".............ggggggggggg",
"............ggggggggggggg",
"............gggglllllgggg",
"............ggmmmmmmmmmll",
"............gmmmwwmmmmlllll",
"............gmmmwnmmmlllllln",
"............ggmmmmmmlllllll",
"............ggggllllllllll",
".............dggglllllld",
]
SCARF_A = [""]*11 + [
"............rrrrrrrrrrrrr",
"..........RrRRrrrrrrrrrrR",
".........Rrr",
"..........R",
]
SCARF_B = [""]*11 + [
"............rrrrrrrrrrrrr",
"...........RRRrrrrrrrrrrR",
".........RRr",
"........R",
]
BODY = [""]*13 + [
"............gggggglllllgg",
"............ggggggllllggg",
"............gggggglllllgg",
"............dggggggllllgd",
".............dgggggggggd",
".............ddggggggdd",
]
ARM = [""]*13 + [
"",
"",
"..................dd",
"..................pp",
]
LEGS = [""]*19 + [
"..............dd...dd",
"..............dd...dd",
"..............dd...dd",
".............ppp...ppp",
]

def tail_layer(tip_y):
    L = blank()
    # quadratic bezier from hip (local 13,17) to tip (local 1,tip_y), control (1,21)
    p0, p1, p2 = (13.0,17.0), (1.0,21.5), (1.5,float(tip_y))
    steps=200
    for i in range(steps+1):
        t=i/steps
        x=(1-t)**2*p0[0]+2*(1-t)*t*p1[0]+t*t*p2[0]
        y=(1-t)**2*p0[1]+2*(1-t)*t*p1[1]+t*t*p2[1]
        r = 2.6 - 0.6*t if t<0.85 else (2.0-(t-0.85)*6)
        band = 't' if (int(t*7)%2==1 or t>0.86) else 's'
        for yy in range(int(y-r)-1, int(y+r)+2):
            for xx in range(int(x-r)-1, int(x+r)+2):
                if (xx-x)**2+(yy-y)**2 <= r*r:
                    X,Y=X0+xx,Y0+yy
                    if 0<=X<W and 0<=Y<H: L[Y][X]=band
    return L

def outline_layer(layers):
    solid=[[any(l[y][x] for l in layers) for x in range(W)] for y in range(H)]
    O=blank()
    for y in range(H):
        for x in range(W):
            if solid[y][x]: continue
            for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
                X,Y=x+dx,y+dy
                if 0<=X<W and 0<=Y<H and solid[Y][X]: O[y][x]='o'; break
    return O

# idle: head/scarf/arm bob down on frames 2-3, tail tip sways, scarf flutters
FRAMES=[]
for f,(bob,tip,scarf) in enumerate([(0,10,SCARF_A),(0,9,SCARF_B),(1,9,SCARF_A),(1,10,SCARF_B)]):
    tail=tail_layer(tip); legs=blank(); body=blank(); head=blank(); sc=blank()
    stamp(legs,LEGS); stamp(body,BODY); stamp(body,ARM,0,bob)
    stamp(head,HEAD,0,bob); stamp(sc,scarf,0,bob)
    layers={'Tail':tail,'Legs':legs,'Body':body,'Head':head,'Scarf':sc}
    layers['Outline']=outline_layer(list(layers.values()))
    FRAMES.append(layers)

ORDER=['Outline','Tail','Legs','Body','Head','Scarf']  # bottom → top

def png(path, px, w, h):
    raw=b''.join(b'\0'+bytes(c for p in row for c in p) for row in px)
    def ch(t,d): return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw))+ch(b'IEND',b''))

def rgba(layer):
    return [[(PAL[c]+(255,)) if c else (0,0,0,0) for c in row] for row in layer]

def merged(layers):
    out=blank()
    for name in ORDER:
        for y in range(H):
            for x in range(W):
                if layers[name][y][x]: out[y][x]=layers[name][y][x]
    return out

if __name__=='__main__':
    # per-layer frame PNGs for the Aseprite script
    for i,fr in enumerate(FRAMES):
        for name in ORDER: png(f'{name}_{i}.png', rgba(fr[name]), W, H)
    # preview: 4 frames at 8x on a background
    S=8; pw=W*S*4+30; ph=H*S
    bg=(60,90,60,255)
    img=[[bg]*pw for _ in range(ph)]
    for i,fr in enumerate(FRAMES):
        m=merged(fr)
        for y in range(H):
            for x in range(W):
                c=m[y][x]
                if not c: continue
                for yy in range(S):
                    for xx in range(S): img[y*S+yy][i*(W*S+10)+x*S+xx]=PAL[c]+(255,)
    png('preview.png', img, pw, ph)
    json.dump({k:'#%02x%02x%02x'%v for k,v in PAL.items()}, open('palette.json','w'))
    print('ok')
