import hashlib,json,sys
from pathlib import Path
if len(sys.argv)<3:raise SystemExit('catalog.py sample.json steam.json')
for arg in sys.argv[1:]:
 p=Path(arg)
 data=json.loads(p.read_text(encoding='utf8'))
 labels={}
 recs=data['records']
 for row in recs:
  text=row[3].rstrip('\0')
  assert '\0' not in text and '\r' not in text and text.strip(),row
  idx=row[4]
  if idx<0 or idx in labels: idx=10000+len(labels)
  labels[idx]=text
 assert len(labels)==len(recs)
 codes={c for value in labels.values() for c in value if ord(c)>0x20}
 print(f'{p.name}: SHA-256 {hashlib.sha256(p.read_bytes()).hexdigest()}, {len(recs)} rows, {len(set(labels.values()))} distinct translated strings, {len(codes)} unique non-space chars, {sum(0x4e00<=ord(c)<=0x9fff for c in codes)} unique CJK unified ideographs.')
 initial='\n'.join(f'{idx} '+s.replace('\n','\\n') for idx,s in labels.items())+'\n'
 Path(p.stem+'.txt').write_text(initial,encoding='utf8')
