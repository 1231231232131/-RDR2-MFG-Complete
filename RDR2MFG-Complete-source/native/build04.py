from pathlib import Path
import struct,hashlib
import difflib
src=Path('work/rdr2framegen_release_100/RDR2FrameGen.asi')
orig=src.read_bytes()
assert hashlib.sha256(orig).hexdigest()=='61ccbbd8de0d9bc5378b388c32a96acb82822387074ba6628302d7df439c44c9'
data=bytearray(orig)
def rel(end,target):return struct.pack('<i',target-end)
def target(end):return end+struct.unpack_from('<i',orig,end-4)[0]
def write(a,end,v):
 assert len(v)==end-a,(hex(a),len(v),end-a)
 data[a:end]=v
B=bytes.fromhex
# Native layout for this specific MIT release. Reuse lastReport on the present thread for the cached limit.
cap=target(0x595a)
assert cap==target(0x5980)
# Use the low six bits of the existing present counter; EBX = zero for a failed report.
write(0x594c,0x596b,B('31 db 83 e2 3f')+b'\x90'*26)
write(0x596b,0x596d,B('0f 85'))
assert target(0x5971)==0x5a1e
write(0x597a,0x5980,b'\x90'*6)
# State v4, preserve SDK result and status as one composite error. Reuse original logging call.
log=target(0x5a09)
post=B('8b 55 1b 44 8b 45 0f 44 8b 4d 17 41 09 c0 0f 45 d3 89 15')+rel(0x5a12,cap)+B('48 8d 0d')+rel(0x5a19,log)
write(0x59fb,0x5a19,post)
idx=data.index(b'DLSS-G: generating=')
assert log-idx==0x600
stop=data.index(0,idx)
fmt=b'DLSS-G v04: safeMaxGenerated=%u flagsOrError=0x%X shown=%u'
write(idx,stop,fmt.ljust(stop-idx,b'\0'))
# Reproduce the original DLSSGOptions v5 fields, replacing only the fixed count with capped 2 or 1.
v=B('0f 57 c0')+b''.join(B('0f 11 45')+bytes([disp&255]) for disp in (-17,-1,15,31,47))
v+=B('c6 45 2f 02 c6 45 ef 08 89 7d e7 ff c1 85 ff 74 0f 31 d2 87 15')
v+=rel(0x5be8+len(v)+4,cap)+B('83 fa 02 72 02 ff c1 89 4d eb')
write(0x5be8,0x5c22,v)
assert len(orig)==len(data)
print('meta',hex(cap),hex(idx),hex(log))
out=Path('outputs/RDR2MFG_Direct_v0.4/payload')
out.mkdir(exist_ok=True)
(out/'RDR2FrameGen.asi').write_bytes(data)
print(hashlib.sha256(data).hexdigest())

