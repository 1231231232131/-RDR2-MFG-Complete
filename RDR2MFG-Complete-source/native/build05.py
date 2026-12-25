from pathlib import Path
import hashlib,struct
P=Path('outputs/RDR2MFG_Menu_v0.5')
orig=Path('outputs/RDR2MFG_Direct_v0.4/payload/RDR2FrameGen.asi').read_bytes()
assert hashlib.sha256(orig).hexdigest()=='c5e699dbfffe5c69d071c71cbb3e1dd8b12c487255ebe07e81c92f009887c5ac'
data=bytearray(orig)
def rel(end,target):return struct.pack('<i',target-end)
def target(end):return end+struct.unpack_from('<i',orig,end-4)[0]
def write(a,end,v):
 assert len(v)==end-a,(hex(a),len(v),end-a)
 data[a:end]=v
B=bytes.fromhex
def put(i,fmt,*args):struct.pack_into('<'+fmt,data,i,*args)
# V5 data-only interface for the paired ScriptHook menu, strictly tied to our own v04.
pe=struct.unpack_from('<I',data,60)[0]; opt=pe+24
assert pe==0x108 and data[opt+112:opt+120]==bytes(8)
sec=0x210+7*40; assert data[sec:sec+40]==bytes(40)
va=0x5f000; raw=len(data); assert raw==0x4a000
assert struct.unpack_from('<I',data,opt+56)[0]==va
data.extend(bytes(512));put(pe+6,'H',8);put(opt+56,'I',va+4096)
put(opt+8,'I',struct.unpack_from('<I',data,opt+8)[0]+512)
put(sec,'8sIIIIIIHHI',b'.mfg5',512,va,512,raw,0,0,0,0,0xc0000040)
api=va-0xc00
put(raw,'IIII',2,0,0,0)
cap=target(0x5a12)
assert target(0x54e4)==target(0x54fb)==target(0x559a)==0x464c0
assert target(0x51a5)==0x560ec and target(0x5ce5)==0x560ed
exports={'MfgV5Request':api,'MfgV5Shown':api+4,'MfgV5Error':api+8,'MfgV5Sample':api+12,
         'MfgV5Limit':cap,'MfgV5Allowed':target(0x559a),'MfgV5Restart':target(0x51a5),'MfgV5Active':target(0x5ce5)}
def string(s):
 global pos
 start=pos; b=s.encode('ascii')+bytes(1);pos+=len(b); write(raw+start,raw+pos,b);return va+start
n=len(exports);pos=64+40+10*n
put(raw+64,'IIHHIIIIIII',0,0,0,0,string('RDR2FrameGen.asi'),1,n,n,va+104,va+104+4*n,va+104+8*n)
for i,name in enumerate(sorted(exports)):
 put(raw+104+4*i,'I',exports[name]+0xc00)
 put(raw+104+4*n+4*i,'I',string(name))
 put(raw+104+8*n+2*i,'H',i)
assert pos<=512
put(opt+112,'II',va+64,pos-64)
# Preserve state query and error path. Publish SDK sample immediately before existing log call.
d=20
write(0x5951,0x5971-d,b'\x90'*(26-d)+B('0f 85')+rel(0x5971-d,0x5a1e))
write(0x5971-d,0x5a12-d,orig[0x5971:0x5a12])
for end in [0x5978,0x59cf,0x59db,0x59e0,0x59eb,0x59f9,0x5a12]:
 write(end-d-4,end-d,rel(end-d,target(end)))
s=0x5a12-d
write(s,0x5a12,B('44 89 0d')+rel(s+7,api+4)+B('44 89 05')+rel(s+14,api+8)+B('ff 05')+rel(s+20,api+12))
# The menu only writes 1..5. Keep X2 when a request exceeds the latest healthy cap or FG is off.
write(0x5c10,0x5c1f,B('8b 15')+rel(0x5c16,api)+B('3b 15')+rel(0x5c1c,cap)+B('0f 46 ca'))
idx=data.index(b'DLSS-G v04:')
data[idx+9]=ord('5')
assert b'DLSS-G v05:' in data
(P/'payload/RDR2FrameGen.asi').write_bytes(data)
print(hex(cap),hashlib.sha256(data).hexdigest())

