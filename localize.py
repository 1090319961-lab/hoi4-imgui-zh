"""Local, offline Dear ImGui localization. Never writes to the source."""
from pathlib import Path
import argparse, hashlib, json, os, re, struct, sys
from font_codec import load, ranges

HERE = Path(__file__).resolve().parent
BASE, DT = 0x140000000, 0xc00
BUILDS = {
    "d4584fdaf6593ca08696715c8fb773a87bde28727c92b6b7f796c9b01aab16fe":"postern",
    "89a2490b21bba02f95c753b30399f563ade2cfa8af4ac7068cd77a4c0637a2fd":"sample",
    "7c0be4eabf7dff4b9f0196850587325668f383180ae27a6d50623ce307683ecf":"steam"
}
def require(ok,why):
    if not ok: raise ValueError(why)
def digest(data): return hashlib.sha256(data).hexdigest()
def align(x,a): return (x+a-1)//a*a
def p4(i): return struct.pack("<I",i)
def q8(i): return struct.pack("<Q",i)
def formats(text):
    return re.findall(r'%(?:%|[-+ #0]*[0-9*]*(?:\.[0-9*]+)?(?:ll|l|hh|h|z|t|j|I64)?[diouxXFeEgGfcsap])',text)

def build(source,font,px=18):
    sha=digest(source)
    require(sha in BUILDS,'未知游戏版本，未写文件。SHA-256 '+sha)
    kind=BUILDS[sha]
    meta=json.loads((HERE/(kind+'.json')).read_text(encoding='utf8'))
    require(sha==meta['sha256'] and meta['build']==kind,'清单与输入不符')
    data=bytearray(source)
    def u4(i): return struct.unpack_from('<I',data,i)[0]
    def rel(i): return struct.unpack_from('<i',data,i)[0]+i+DT+4
    def setval(off,old,new):
        require(len(new)==len(old) and data[off:off+len(old)]==old,f'原始字节不符 0x{off:X}')
        data[off:off+len(old)]=new
    pe=u4(0x3c)
    n=struct.unpack_from('<H',data,pe+6)[0]
    opt=pe+24
    h=opt+struct.unpack_from('<H',data,pe+20)[0]+40*n
    sa,fa=u4(opt+32),u4(opt+36)
    rv=u4(opt+56)
    sec=opt+112+4*8
    raw=u4(sec)
    require(n==6 and h+40<=u4(opt+60) and not any(data[h:h+40]),'节表无可用空间')
    require(raw+u4(sec+4)==len(data) and raw%fa==0 and rv%sa==0,'文件布局与已知版本不符')
    # The new local file is unsigned. Do not retain a misleading certificate.
    del data[raw:]
    data[sec:sec+8]=bytes(8)
    data[opt+64:opt+68]=bytes(4)
    pool=bytearray()
    def add(b):
        pool.extend(bytes(-len(pool)%4))
        r=rv+len(pool)
        pool.extend(b)
        return r
    def redirect(off,expected,dest):
        require(rel(off)==expected,f'引用不匹配 0x{off:X}')
        struct.pack_into('<i',data,off,dest-(off+DT+4))
        require(rel(off)==dest,'相对地址错误')
    dr=meta['dr']
    b85,size,font_name=load(font)
    require(len(b85)*4==size*5 and b85[0]==55 and 0 not in b85,'字体编码失败')
    f=meta['font']
    def old(r):return r-dr
    def strcheck(r,s):
        p=old(r)
        require(data[p:p+len(s)+1]==s+b'\0',f'原文字节不符 0x{r:X}')
    strcheck(rel(f+3),b'ProggyClean.ttf, %dpx')
    redirect(f+3,rel(f+3),add(font_name+b'.ttf, %dpx\0'))
    # The range table and 13px constant reside 28 bytes apart in both builds.
    default_px=rel(f-0x27)
    require(data[old(default_px):old(default_px)+4]==struct.pack('<f',13),'字号不符')
    require(data[old(default_px)-28:old(default_px)-22]==struct.pack('<HHH',32,255,0),'范围不符')
    redirect(f+0x23,default_px-28,add(ranges()))
    redirect(f-0x27,rel(f-0x27),add(struct.pack('<f',px)))
    require(data[f+0x44:f+0x47]==b'\x4c\x8d\x1d' and data[f+0x4b:f+0x4e]==b'\x41\xb6\x37','默认字体数据指针不符')
    require(data[old(rel(f+0x47))-2:old(rel(f+0x47))+6]==b'7])#####','默认字体编码不符')
    redirect(f+0x47,rel(f+0x47),add(b85+b'\0')+2)
    setval(f+0x2b,b'\xb9'+p4(0x2570),b'\xb9'+p4(size))
    setval(f+0x11b,b'\x41\xb8'+p4(0x2570),b'\x41\xb8'+p4(size))
    cache={}
    for t,o,en,zh,k in meta['records']:
        require(formats(en)==formats(zh) and en.count('%')==zh.count('%'),f'占位符不匹配 {en}')
        require(en.partition('##')[1:]==zh.partition('##')[1:],f'隐藏标识不符 {en}')
        src=en.encode('ascii')
        dst=zh.encode('utf8')
        if t=='bytes':
            setval(o,src,dst)
            continue
        require(b'\0' not in dst,'文本含意外的 NUL')
        if dst not in cache:cache[dst]=add(dst+b'\0')
        addr=cache[dst]
        if t=='lea':
            require(data[o] in (72,76) and data[o+1]==141 and data[o+2]&199==5,'LEA 不符')
            orig=rel(o+3)
            strcheck(orig,src)
            redirect(o+3,orig,addr)
        elif t=='parts':
            require(len(src)==len(dst),'分段读取长度不符')
            orig=rel(o[0][0])
            strcheck(orig,src)
            for disp,delta in o:
                redirect(disp,orig+delta,addr+delta)
        elif t=='va':
            orig=struct.unpack_from('<Q',data,o)[0]-BASE
            strcheck(orig,src)
            setval(o,q8(BASE+orig),q8(BASE+addr))
        else:raise ValueError('未知记录类型')
    # Only initialized, read-only data. No new executable code or imports.
    padded=align(len(pool),fa)
    struct.pack_into('<8sIIIIIIHHI',data,h,b'.imzh',len(pool),rv,padded,raw,0,0,0,0,0x40000040)
    struct.pack_into('<H',data,pe+6,n+1)
    data[opt+8:opt+12]=p4(u4(opt+8)+padded)
    data[opt+56:opt+60]=p4(align(rv+len(pool),sa))
    data+=pool+bytes(padded-len(pool))
    return data,kind

def main():
    a=argparse.ArgumentParser(description='只创建新的本地汉化副本。拒绝覆盖已有文件。')
    a.add_argument('source',type=Path)
    a.add_argument('--font',type=Path,default=Path(os.environ.get('WINDIR', 'C:/Windows')) / 'Fonts' / 'simhei.ttf')
    a.add_argument('--px',type=int,choices=[13,16,18],default=18)
    a.add_argument('--out',type=Path)
    a.add_argument('--check',action='store_true',help='仅在内存构建并输出哈希')
    args=a.parse_args()
    dest=args.out or args.source.with_name(args.source.stem+'_ImGui_ZH.exe')
    data,kind=build(args.source.read_bytes(),args.font,args.px)
    print(kind, args.px, 'px',len(data),'bytes SHA-256',digest(data))
    if not args.check:
        with dest.open('xb') as fp:fp.write(data)
        require(digest(dest.read_bytes())==digest(data),'回读校验失败')
        print('新建未签名副本',dest.resolve())

if __name__=='__main__':
    try:main()
    except (ValueError,OSError,KeyError,struct.error) as exc:
        sys.exit(str(exc))
