import sys, zlib, struct
def png(path, px, w, h):
    raw=b''.join(b'\0'+bytes(c for p in row for c in p) for row in px)
    def ch(t,d): return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw))+ch(b'IEND',b''))
COL={'Start':(140,140,140),'Combat':(190,80,80),'Treasure':(240,210,60),'Shop':(90,160,240),'Exit':(80,230,120),'Bath':(130,230,220),
     'Traversal':(190,160,90),'Challenge':(240,120,40),'Secret':(210,150,240)}
for k in range(3):
    items=[l.split() for l in open(f'map{k}.txt')]
    xs=[];ys=[]
    for it in items:
        x,y,w,h=map(int,it[1:5]); xs+= [x,x+w]; ys+=[y,y+h]
    x0,x1,y0,y1=min(xs)-2,max(xs)+2,min(ys)-2,max(ys)+2
    S=3; W=(x1-x0)*S; H=(y1-y0)*S
    img=[[(25,30,28,255)]*W for _ in range(H)]
    def fill(x,y,w,h,c):
        for yy in range(y,y+h):
            for xx in range(x,x+w):
                for a in range(S):
                    for b in range(S):
                        py=(y1-1-yy)*S+a; px=(xx-x0)*S+b
                        if 0<=py<H and 0<=px<W: img[py][px]=c+(255,)
    for it in items:
        t=it[0]; x,y,w,h=map(int,it[1:5])
        if t=='R': fill(x,y,w,h,tuple(v//2 for v in COL.get(it[5],(200,200,200)))); fill(x+1,y+1,w-2,h-2,COL.get(it[5],(200,200,200)))
    for it in items:
        t=it[0]; x,y,w,h=map(int,it[1:5])
        if t=='I': fill(x,y,w,h,(70,75,72) if it[5]!='Hazard' else (90,60,60))
        elif t=='S': fill(x,y,w,h,(150,150,140))
        elif t=='P': fill(x,y,w,h,(180,130,60))
        elif t=='T': fill(x,y,w,h,(230,60,60))
        elif t=='E': fill(x,y,w,h,(255,255,255) if it[5]=='door' else (0,255,0))
    png(f'map{k}.png', img, W, H); print(k, W, H)
