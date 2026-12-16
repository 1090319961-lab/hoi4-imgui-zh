r"""Read-only PE, relocation, text, and font audit. Pass paths to the original and the localized copy.
No game code is loaded. No dependency on the patcher's Python implementation."""
from pathlib import Path
from collections import Counter, defaultdict
import sys, struct, re, hashlib, json, io, zlib, traceback
import pefile, capstone, numpy as np
from capstone.x86_const import X86_REG_RIP, X86_OP_MEM
from fontTools.ttLib import TTFont

ROOT = Path(__file__).resolve().parent
PKG = ROOT.parent
BUILD = [('postern','postern.exe','d4584fdaf6593ca08696715c8fb773a87bde28727c92b6b7f796c9b01aab16fe'),
         ('sample','target_x64.exe','89a2490b21bba02f95c753b30399f563ade2cfa8af4ac7068cd77a4c0637a2fd'),
         ('steam','steam.exe','7c0be4eabf7dff4b9f0196850587325668f383180ae27a6d50623ce307683ecf')]
FONT_SHA256 = '9b1959db3b3abeb7efdaec26edf7dfe871a6039de8d614af7248575207be629e'
FONT_NAMES = {FONT_SHA256:b'SimHei', 'f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a':b'LXGWWenKai-Medium'}
MD=capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
MD.detail=True
FMT=re.compile(r'%(?:%|(?:[0-9]+\$)?[+ 0#\-\']*(?:\*|[0-9]+)?(?:\.(?:\*|[0-9]+)?)?(?:ll|hh|I64|I32|l|h|z|t|j|L)?[diuoxXfFeEgGaAcspn])')
def need(cond, msg):
    if not cond: raise ValueError(msg)
def zstr(data, off, expected, tag):
    need(data[off:off+len(expected)+1]==expected+b'\0',f'{tag}: mismatch at {off:#x}')
def sha(data):return hashlib.sha256(data).hexdigest()
def aligned(x,n):return (x+n-1)//n*n
def signed_addr(ins):
    refs=[op.mem.disp+ins.address+ins.size for op in ins.operands if op.type==X86_OP_MEM and op.mem.base==X86_REG_RIP]
    need(len(refs)==1 and ins.disp_size==4, f'expected single RIP operand {ins.address:#x}')
    return refs[0]
def decode_font(encoded, expected):
    """Reverse the embedded decoder independently, using 64-bit accumulators."""
    need(len(encoded)%5==0 and len(encoded)*4//5==expected,'base85 length')
    need(encoded[:1]==b'7' and b'\\' not in encoded and b'\0' not in encoded,'base85 punctuation')
    a=np.frombuffer(encoded, dtype=np.uint8)
    need(a.min()>=35 and a.max()<=120,'base85 range')
    a=(a-35-(a>92)).reshape(-1,5)
    vals=np.zeros(len(a),np.uint64)
    for j in range(4,-1,-1):vals=vals*85+a[:,j]
    need(vals.max()<=0xffffffff,'base85 overflow')
    raw=vals.astype('<u4').tobytes()
    magic,hi,size,window=struct.unpack_from('>IIII',raw)
    need((magic,hi,window)==(0x57bc0000,0,0x40000),'stb header')
    ttf=bytearray()
    off=16
    while raw[off:off+2]!=b'\x05\xfa':
        op,n=struct.unpack_from('>BH',raw,off)
        need(op==7 and off+4+n<=len(raw),'stb literal token')
        ttf.extend(raw[off+3:off+4+n]);off+=4+n
    need(len(ttf)==size and zlib.adler32(ttf)==struct.unpack_from('>I',raw,off+2)[0],'stb checksum/length')
    need(0<=len(raw)-off-6<4 and not any(raw[off+6:]),'stb alignment')
    need(sha(ttf) in FONT_NAMES,'font file hash mismatch')
    return ttf

def audit(kind, source, expected, localized):
    original=(ROOT/source).read_bytes()
    trial=localized.read_bytes()
    meta=json.loads((PKG/f'{kind}.json').read_text(encoding='utf-8'))
    print(f'\n[{kind}] source {len(original)} bytes SHA256={sha(original)}')
    print(f'[{kind}] trial  {len(trial)} bytes SHA256={sha(trial)}')
    need(sha(original)==expected==meta['sha256'] and kind==meta['build'],'sample version mismatch')
    old,new=(pefile.PE(data=data,fast_load=True) for data in (original,trial))
    need(not new.get_warnings(),f'pefile warnings: {new.get_warnings()}')
    oe,ne=old.OPTIONAL_HEADER,new.OPTIONAL_HEADER
    sec=oe.DATA_DIRECTORY[4]
    need((ne.DATA_DIRECTORY[4].VirtualAddress,ne.DATA_DIRECTORY[4].Size,ne.CheckSum)==(0,0,0),'signature/checksum not cleared')
    need(sec.VirtualAddress+sec.Size==len(original),'unrecognized overlay')
    need(old.FILE_HEADER.Machine==new.FILE_HEADER.Machine==0x8664 and ne.Magic==oe.Magic==0x20b,'PE32+ target')
    need(len(new.sections)==len(old.sections)+1==7,'section count')
    need(all(a.__pack__()==b.__pack__() for a,b in zip(old.sections,new.sections)),'original section definitions changed')
    section=new.sections[-1]
    raw=section.PointerToRawData
    start=section.VirtualAddress
    stop=raw+section.Misc_VirtualSize
    need(raw==sec.VirtualAddress and start==oe.SizeOfImage and raw%ne.FileAlignment==0,'section layout')
    need(raw+section.SizeOfRawData==len(trial)==aligned(stop,ne.FileAlignment),'section length')
    need(max(s.PointerToRawData+s.SizeOfRawData for s in old.sections)<=raw and
         max(s.VirtualAddress+max(s.Misc_VirtualSize,s.SizeOfRawData) for s in old.sections)<=start,'overlapping sections')
    need(section.Name.rstrip(b'\0')==b'.imzh' and section.Characteristics==0x40000040,'new section permissions')
    need(not any((section.NumberOfLinenumbers,section.NumberOfRelocations,section.PointerToLinenumbers,section.PointerToRelocations)),'section header')
    need(ne.SizeOfImage==aligned(start+section.Misc_VirtualSize,ne.SectionAlignment) and
         ne.SizeOfInitializedData==oe.SizeOfInitializedData+section.SizeOfRawData, 'image size')
    need(ne.AddressOfEntryPoint==oe.AddressOfEntryPoint and ne.ImageBase==oe.ImageBase==0x140000000 and
         ne.DllCharacteristics==oe.DllCharacteristics and (ne.DllCharacteristics&0x40),'entrypoint/ASLR changed')
    print(f'PE32+ amd64, {len(new.sections)} sections, read-only .imzh RVA {start:#x} ({stop-raw} bytes); unsigned copy.')
    text,rdata=new.sections[:2]
    def off(pe,rva):
        pos=pe.get_offset_from_rva(rva)
        need(pe.get_rva_from_offset(pos)==rva,f'PE mapping not bijective {rva:#x}')
        return pos
    def instruction(pe,data,pos):
        rva=pe.get_rva_from_offset(pos)
        need(text.contains_rva(rva),'instruction outside .text')
        return next(MD.disasm(data[pos:pos+15],rva,count=1))
    # Whitelist exactly which original file offsets can change, then prove no extra bytes changed.
    spans=[]
    def allow(pos,n,tag):
        need(0<=pos<pos+n<=raw,f'{tag} outside original image')
        spans.append((pos,pos+n,tag))
    for x,name,n in [(old.FILE_HEADER,'NumberOfSections',2),(oe,'SizeOfImage',4),(oe,'SizeOfInitializedData',4),(oe,'CheckSum',4)]:
        allow(x.get_field_absolute_offset(name),n,name)
    allow(sec.get_file_offset(),8,'security directory')
    allow(section.get_file_offset(),40,'section header')
    # Parse all base relocations, verifying the 15 updated absolute pointers are ASLR-safe.
    reloc=ne.DATA_DIRECTORY[5]
    p=off(new,reloc.VirtualAddress); end=p+reloc.Size
    need(trial[p:end]==original[p:end],'relocation directory changed')
    relocations=Counter()
    while p<end:
        page,length=struct.unpack_from('<II',trial,p)
        need(8<=length<=end-p and not length%4 and not page%4096,'invalid relocation block')
        for (v,) in struct.iter_unpack('<H',trial[p+8:p+length]):
            if not v:continue
            need(v>>12==10 and page+(v&4095)<start,'non-DIR64 or new section relocation')
            relocations[page+(v&4095)]+=1
        p+=length
    need(p==end,'reloc block boundary')
    pool={}
    def chunk(pos,bytes_,tag):
        need(raw<=pos<pos+len(bytes_)<=stop and pos%4==0 and trial[pos:pos+len(bytes_)]==bytes_,f'bad pool chunk {tag}')
        if pos in pool:need(pool[pos][0]==len(bytes_),f'pool alias mismatch {tag}')
        pool[pos]=(len(bytes_),tag)
    def mem_ref(pos,mnem):
        a=instruction(old,original,pos); b=instruction(new,trial,pos)
        need(a.mnemonic==b.mnemonic==mnem and a.size==b.size and a.disp_offset==b.disp_offset and
             a.reg_name(a.operands[0].reg)==b.reg_name(b.operands[0].reg),'instruction mismatch '+hex(pos))
        allow(pos+a.disp_offset,4,mnem)
        ra,rb=signed_addr(a),signed_addr(b)
        need(rdata.contains_rva(ra) and section.contains_rva(rb),f'RIP target out of range {pos:#x}')
        return off(old,ra),off(new,rb)
    # Match the original default-font sequence and dereference the actual operands.
    f=meta['font']
    a,b=mem_ref(f,'lea')
    zstr(original,a,b'ProggyClean.ttf, %dpx','font name')
    name_pos=b
    a,b=mem_ref(f-43,'movss')
    px=struct.unpack_from('<f',trial,b)[0]
    need(struct.unpack_from('<f',original,a)==(13.0,) and px in (13,16,18),'font pixel size')
    chunk(b,trial[b:b+4],'px')
    a,b=mem_ref(f+32,'lea')
    need(struct.unpack_from('<HHH',original,a)==(32,255,0),'default range')
    glyphs=set()
    q=b
    while q<stop and struct.unpack_from('<H',trial,q)[0]:
        lo,hi=struct.unpack_from('<HH',trial,q)
        need(0<lo<=hi<=0xfffe and (not glyphs or max(glyphs)<lo),'invalid glyph ranges')
        glyphs.update(range(lo,hi+1));q+=4
    chunk(b,trial[b:q+2],'ranges')
    a,b=mem_ref(f+68,'lea')
    need(original[a-2:a+6]==b'7])#####' and trial[f+75:f+78]==b'\x41\xb6\x37','base85 implicit prefix')
    sizes=set()
    for at,reg in [(f+43,'ecx'),(f+283,'r8d')]:
        before,after=instruction(old,original,at),instruction(new,trial,at)
        need(before.operands[1].imm==0x2570 and before.mnemonic==after.mnemonic=='mov' and
             after.reg_name(after.operands[0].reg)==reg and after.imm_size==4,'font allocation operand')
        sizes.add(after.operands[1].imm);allow(at+after.imm_offset,4,'font length')
    need(len(sizes)==1,'allocation and decode lengths differ')
    size=sizes.pop()
    encoded=trial[b-2:trial.index(0,b-2)]
    chunk(b-2,encoded+b'\0','font')
    ttf=decode_font(encoded,size)
    chunk(name_pos,FONT_NAMES[sha(ttf)]+b'.ttf, %dpx\0','name')
    cmap=TTFont(io.BytesIO(ttf)).getBestCmap()
    print(f'Font {px:g}px; STB / Base85 round trip {len(ttf)} bytes SHA256={sha(ttf)}; {len(glyphs & cmap.keys())} mapped codepoints.')
    # Compare all pointers, string bytes, format sequences, inline MOV operands, and the translation pool.
    ids=set(); chars=set(); seen=defaultdict(set); counts=Counter(); strings=set(); hidden=0
    for typ,pos,en,zh,k in meta['records']:
        src,dst=en.encode('ascii'),zh.encode('utf8')
        need(FMT.findall(en)==FMT.findall(zh) and en.count('%')==zh.count('%'),f'format {pos} {en!r} -> {zh!r}')
        need(en.partition('##')[1:]==zh.partition('##')[1:],f'ID changed at {pos}')
        if '##' in en:hidden+=1
        need(en.count('\t')==zh.count('\t') and en.count('\n')==zh.count('\n'),f'line layout changed {en!r}')
        chars.update(ord(c) for c in zh if ord(c)>=32)
        strings.add(en)
        if typ=='bytes':
            need(len(src)==len(dst) and original[pos:pos+len(src)]==src and trial[pos:pos+len(src)]==dst,f'fixed width mismatch {en!r}')
            if text.contains_offset(pos):
                counts['inline']+=1
                for n in range(2,9):
                    try: ins=instruction(new,trial,pos-n)
                    except StopIteration:continue
                    if ins.mnemonic in ('mov','movabs') and ins.imm_offset==n and ins.imm_size==len(src) and ins.size==n+len(src):break
                else: raise ValueError(f'inline opcode not found {pos:#x}')
            else:
                counts['fixed']+=1
                need(rdata.contains_offset(pos) and original[pos+len(src)]==trial[pos+len(dst)]==0 and b'\0' not in dst.rstrip(b'\0'), 'fixed terminator')
            allow(pos,len(src),en);continue
        counts[typ]+=1
        if typ=='lea':
            a,b=mem_ref(pos,'lea')
            if k>=0:ids.add(k)
        elif typ=='parts':
            need(len(src)==len(dst),'nonuniform parts')
            for disp,delta in pos:
                def r(buf):return disp+0xc04+struct.unpack_from('<i',buf,disp)[0]-delta
                if not delta:a,b=off(old,r(original)),off(new,r(trial))
                need(a==off(old,r(original)) and b==off(new,r(trial)),'split pointer')
                allow(disp,4,'split UI')
        elif typ=='va':
            rva=old.get_rva_from_offset(pos)
            need(relocations[rva]==1 and rdata.contains_rva(rva),'missing or duplicate DIR64 relocation')
            oldptr,newptr=(struct.unpack_from('<Q',buf,pos)[0]-ne.ImageBase for buf in [original,trial])
            need(rdata.contains_rva(oldptr) and section.contains_rva(newptr),'VA target')
            a,b=off(old,oldptr),off(new,newptr);allow(pos,8,'VA')
        else:raise ValueError(f'unknown operation {typ}')
        zstr(original,a,src,'English');zstr(trial,b,dst,'Chinese')
        need(b'\0' not in dst and dst.strip(),f'truncated label {zh!r}')
        chunk(b,dst+b'\0',zh);seen[zh].add(en)
    need(counts['va']==15,'profiler table incomplete')
    missing=chars-(glyphs & cmap.keys())
    need(not missing,f'unavailable glyphs {sorted(missing)}')
    print(f'All {len(meta["records"])} records verified, {len(strings)} English strings, {len(chars)} unique printable codepoints, {hidden} ## checks; {dict(counts)}.')
    print(f'{sum(relocations.values())} DIR64 entries, all profiler VA changes relocated once; formats, UTF-8, fixed-width lengths and line controls verified.')
    p=raw
    for startpos,(n,label) in sorted(pool.items()):
        need(startpos==aligned(p,4) and not any(trial[p:startpos]),f'unaccounted/overlapping bytes in pool near {label!r} ({startpos:#x}, expected {p:#x})')
        p=startpos+n
    need(p==stop and not any(trial[p:]),'extra data in final section')
    p=0;changed=0
    for a,b,name in sorted(spans):
        need(a>=p,f'overlap in allowed changes {a:#x} {name!r}')
        need(original[p:a]==trial[p:a],f'unexpected original change in {p:#x}..{a:#x}')
        changed+=sum(x!=y for x,y in zip(original[a:b],trial[a:b]))
        p=b
    need(original[p:raw]==trial[p:raw],'unexplained change at end of original file')
    print(f'{changed} differing original bytes, every change accounted for. No unrelated changes or unexplained appended data.')
    aliases={z:sorted(v) for z,v in seen.items() if len(v)>1}
    print(f'Same translated label, distinct English sources across all contexts (manual scope check): {aliases}')
    print('PASS: static integrity only. Does not validate UI behavior, atlas rendering or actual game execution.')
if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description="核验指定的原件和汉化副本，只读，不执行游戏。")
    parser.add_argument("source",type=Path)
    parser.add_argument("localized",type=Path)
    args=parser.parse_args()
    try:
        source=args.source.resolve(strict=True)
        digest=sha(source.read_bytes())
        candidates=[(kind, expected) for kind,_,expected in BUILD if expected==digest]
        need(len(candidates)==1,'Unsupported source SHA-256: '+digest)
        kind,expected=candidates[0]
        audit(kind,source,expected,args.localized)
    except (OSError,ValueError,KeyError,struct.error) as e:
        sys.exit(str(e))
