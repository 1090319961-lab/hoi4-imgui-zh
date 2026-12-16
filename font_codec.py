"""Local font packaging for the two validated builds. Standard library only."""
import struct, zlib, hashlib
from pathlib import Path

FONT_HASH = '9b1959db3b3abeb7efdaec26edf7dfe871a6039de8d614af7248575207be629e'
WENKAI_HASH = 'f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a'
PAIRS = [(32,255),(0x2000,0x206f),(0x2100,0x22ff),(0x2500,0x25ff),
         (0x3000,0x30ff),(0x4e00,0x9fff),(0xff01,0xffef)]

def ranges():
    return b''.join(struct.pack('<HH',a,b) for a,b in PAIRS)+b'\0\0'

def encode(ttf):
    # stb_compress accepts uncompressed literal tokens of length 1..65536.
    data = bytearray(struct.pack('>IIII',0x57bc0000,0,len(ttf),0x40000))
    for off in range(0,len(ttf),65536):
        block = ttf[off:off+65536]
        data += struct.pack('>BH',7,len(block)-1)+block
    data += struct.pack('>HI',0x05fa,zlib.adler32(ttf))
    data += b'\0'*(-len(data)%4)
    chars = bytes(i+35+(i>=57) for i in range(85))
    pairs = [bytes((chars[n%85],chars[n//85])) for n in range(7225)]
    out = bytearray()
    for (v,) in struct.iter_unpack('<I',data):
        q,r = divmod(v,7225)
        out.extend(pairs[r])
        out.extend(pairs[q%7225])
        out.append(chars[q//7225])
    return bytes(out),len(data)

def load(path):
    data=Path(path).read_bytes()
    names = {FONT_HASH:b'SimHei', WENKAI_HASH:b'LXGWWenKai-Medium'}
    name = names.get(hashlib.sha256(data).hexdigest())
    if not name:
        raise ValueError('字体不匹配。请指定发布包内原版霞鹜文楷 Medium 或已验证的本机黑体。')
    return (*encode(data), name)
