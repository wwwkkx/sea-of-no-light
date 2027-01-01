'''Layer two full-size, frame-synchronous UHD exposures in the firing room.
The signed-off six-sample display wall is held at native size only where
camera origin, lens, shutter, aperture, focus and pose coincide. All the
workstations and places where they cast light come from the live room.
No frame retiming, resizing or tracking warp is used.
'''
import json,math,os
from pathlib import Path
from PIL import Image
import numpy as np
def mask(m):
    # Place the join in free space higher than the uppermost console.
    v=np.clip((np.arange(96)+.5)/96,0.,1.)
    cover=(1.-m)+m*v*v*(3.-2*v)
    return Image.fromarray(np.tile(np.uint8(255*cover+.5),(3840,1)).T.copy())
def bound(row):
    # Conservative upper bound for four tiers of 1.57 m envelopes.
    # Every desk and bracket is below these corners. Also project the
    # backrest and armrest area, from just in front to well behind.
    from mathutils import Quaternion
    fr=row[8]*(3840./36.)
    R=np.array(Quaternion(row[4:8]).to_matrix())
    p=np.array([(x,-3.39-2.46*j+y,.22*j+1.57)
                for j in range(4) for x in (-9.55,9.55)
                for y in (.51,-1.46)])-np.asarray(row[1:4])
    local=p@R
    local=local[local[:,2]<-.20]
    assert len(local)>=8
    return min(1080.+fr*local[:,1]/local[:,2])
class Wall:
    def __init__(self,root,info):
        self.folder=root/'capture/native1/gallery'
        primary=json.loads((self.folder/'setup.json').read_text('utf8'))
        assert primary['film_gate']==info['size']==[3840,2160] and primary['spp']==6
        assert primary['percentage']==info['percentage']==100
        assert primary['length']==info['length']==195
        assert primary['track'][89:]==info['track'][89:]
        assert all(a[0]==b[0] for a,b in zip(info['exposure_per_frame'],primary['exposure_per_frame']))
        assert all((self.folder/f'gallery-{i:04d}.png').exists()for i in range(91,195))
        self.bands={}
        heights={k:float(bound(info['track'][k])) for k in range(90,195)}
        for i in range(91,195):
            y=min(heights[k]for k in range(i-1,min(195,i+2)))
            u=min(1.,(i-90.)/8.)
            # 96 pixels for a soft joint plus 62 pixels of full coverage
            # for the camera shutter, defocus and spatial reconstruction.
            start=32*int((y-158.)/32) if i>=99 else 0
            assert 0<=start<1152 and start+158<=y
            self.bands[i]=[i,start,round(y,3),round(u*u*(3.-2*u),6)]
        info['notes']['wall_gate']=dict(primary='native1/gallery',samples=6,film_gate=[3840,2160],
            unchanged_camera_from=89,scope='Wall, overhead equipment and signs. Workstations and the complete foreground are traced in the matching second exposure.',
            columns=['frame','foreground_origin_px','conservative_desk_top_px','primary_wall_weight'],
            blending_width_px=96,spatial_resize=False,bands=list(self.bands.values()))
    def expose(self,i,render):
        if i<99:return
        start=self.bands[i][1]
        render.use_border=True;render.use_crop_to_border=True
        render.border_min_x=render.border_min_y=0.
        render.border_max_x=1.
        render.border_max_y=(2160-start+.08)/2160.
    def print(self,i,neg,dest):
        _,top,limit,weight=self.bands[i]
        # First eight positions have two complete full-gate exposures.
        # The blend takes place above all set dressing for all 104 positions.
        src=self.folder/f'gallery-{i:04d}.png'
        with Image.open(src) as plate, Image.open(neg) as fore:
            assert fore.mode==plate.mode=='RGB' and plate.size==(3840,2160)
            assert fore.width==3840 and abs((2160-fore.height)-top)<=1
            top=2160-fore.height
            seam=top if i>=99 else 32*int((limit-158.)/32)
            assert seam>=top and seam+96<limit
            if weight<1.:
                box=(0,0,3840,seam)
                sky=Image.blend(fore.crop(box),plate.crop(box),weight)
                plate.paste(sky,(0,0))
            band=fore.crop((0,seam-top,3840,seam-top+96))
            plate.paste(band,(0,seam),mask(weight))
            plate.paste(fore.crop((0,seam-top+96,3840,2160-top)),(0,seam+96))
            tmp=neg.with_name('joined.png')
            plate.save(tmp,compress_level=0)
            tmp.replace(dest)
        neg.unlink()
