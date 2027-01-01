"""Retrieve the selected CC0 finishes via the Poly Haven API, with file integrity verification."""
import os,sys,time,hashlib,json
from pathlib import Path
from urllib.request import Request,urlopen
from PIL import Image
from concurrent.futures import ThreadPoolExecutor
p=Path(os.environ['SOL_FEATURE'])/'scans';p.mkdir(exist_ok=True,parents=True)
def body(url):
    for i in range(3):
        try:
            with urlopen(Request(url,headers={'User-Agent':'TheFarShoreFilm/2 (independent student film - local asset acquisition)'}),timeout=38) as f:
                return f.read()
        except Exception as e:
            if i==2:raise
            time.sleep(1.3)
def get(name):
    src='https://api.polyhaven.com/files/'+name
    doc=p/(name+'.files.json')
    if not doc.is_file():doc.write_bytes(body(src))
    d=json.loads(doc.read_bytes())
    res='1k' if name not in ('brown_leather','metal_plate_02') else '2k'
    entries={}
    for key in ('Diffuse','Rough'):
        if key not in d:continue
        item=d[key][res]['jpg']
        fname=name+'_'+key+'.jpg'
        f=p/fname
        assert item['url'].startswith('https://dl.polyhaven.org/file/ph-assets/Textures/')
        if not f.exists():f.write_bytes(body(item['url']))
        binary=f.read_bytes()
        assert hashlib.md5(binary).hexdigest()==item['md5']
        with Image.open(f) as im:im.verify()
        entries[fname]=dict(source='https://polyhaven.com/a/'+name,license='https://polyhaven.com/license',size=len(binary),
            sourceType=key,resolution=res,uri=item['url'],md5=item['md5'],sha256=hashlib.sha256(binary).hexdigest())
        print(name,key,res,len(binary),flush=True)
    return entries
if __name__=='__main__':
    table={}
    with ThreadPoolExecutor(2) as pool:
        for d in pool.map(get,['metal_plate_02','brown_leather','dirty_carpet','black_walnut_veneer_01','scuffed_cement','worn_plaster_wall']):table.update(d)
    (p/'relay.json').write_text(json.dumps(table,indent=2),'utf8')
