"""Build only from our exact RDR2MFG v0.5 ASI. No changes to game or vendor files."""
from pathlib import Path
import struct,hashlib
P=Path('outputs/RDR2MFG_Quality_v0.6')
b=Path('outputs/RDR2MFG_Menu_v0.5/payload/RDR2FrameGen.asi').read_bytes()
assert hashlib.sha256(b).hexdigest()=='907b3d59e1971367e34e6fdc3a0b44eeb63e9b89b5d674537f00366607cedad9'
data=bytearray(b)
def target(n):return n+struct.unpack_from('<i',b,n-4)[0]
def put(n,fmt,*args):struct.pack_into('<'+fmt,data,n,*args)
raw=0x4a000; va=0x5f000; api=va-0xc00
assert len(b)==raw+512 and b[raw:raw+64]==b'\x02'+bytes(63)
assert target(0x33f7)==0x46458 and target(0x594c)==0x56108 and target(0x10a5)==0x47718
assert target(0xb8c)==target(0xd2e)==0x47708
cfg=target(0x33f7)
# In-memory config used by this MIT plugin only. Original .ini is not written.
put(raw+16,'II',2,0)
exports={'Request':api,'Shown':api+4,'Error':api+8,'Sample':api+12,'Limit':target(0x59fe),
    'Allowed':target(0x559a),'Restart':target(0x51a5),'Active':target(0x5ce5),
    'Margin':api+16,'Apply':api+20,'Delay':cfg+16,'Near':cfg+8,
    'Steps':target(0x10a5),'Frames':target(0x594c)}
exports={'MfgV6'+k:v for k,v in exports.items()}
data[raw+64:]=bytes(448)
def string(s):
 global pos
 start=pos; z=s.encode('ascii')+bytes(1);pos+=len(z);data[raw+start:raw+pos]=z;return va+start
n=len(exports);pos=104+10*n
put(raw+64,'IIHHIIIIIII',0,0,0,0,string('RDR2FrameGen.asi'),1,n,n,va+104,va+104+4*n,va+104+8*n)
for i,name in enumerate(sorted(exports)):
 put(raw+104+4*i,'I',exports[name]+0xc00)
 put(raw+104+4*n+4*i,'I',string(name))
 put(raw+104+8*n+2*i,'H',i)
assert pos<=512
put(0x108+24+112,'II',va+64,pos-64)
# Native implementation of the selector in source/camera.cpp. Under camera mutex.
start=0xb59; end=0xbbb
code=bytearray()
def emit(x):code.extend(bytes.fromhex(x))
def field(op,address):
 emit(op)
 code.extend(struct.pack('<i',address-start-len(code)-4))
labels={};fix=[]
def label(name):labels[name]=len(code)
def branch(op,name):
 emit(op);fix.append((len(code),name));code.append(0)
field('44 8b 0d',target(0xb8c)) # previous camera tick
field('44 8b 05',cfg+16)
emit('41 83 f8 03');branch('76','valid');emit('45 31 c0')
label('valid')
emit('31 c0');field('86 05',api+20);emit('84 c0');branch('74','normal')
# On a live profile change, invalidate history once and acquire a fresh sample.
emit('41 b4 01 4d 85 f6');branch('74','pick');emit('41 c6 06 01');branch('eb','pick')
label('normal')
emit('41 8d 51 01 45 85 c9');branch('74','pick')
emit('89 f1 29 d1') # unsigned distance rejects a future tick by underflow
field('8b 05',api+16)
emit('44 01 c0 39 c1');branch('76','done')
label('pick')
emit('89 f2 44 29 c2 44 39 c6 0f 46 d6 45 85 c9');branch('74','done')
field('ff 05',target(0xbbb))
print('selector bytes',len(code),'of',end-start)
assert len(code)<=end-start
code.extend(b'\x90'*(end-start-len(code)));label('done')
for i,name in fix:code[i]=labels[name]-i-1
data[start:end]=code
idx=data.index(b'DLSS-G v05:')
data[idx+9]=ord('6')
assert len(data)==len(b)
(P/'payload/RDR2FrameGen.asi').write_bytes(data)
print(hashlib.sha256(data).hexdigest())
