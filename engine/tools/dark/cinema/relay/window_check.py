"""Independent geometry checks for the six-second look back.

Cross-check each propagated state with hyperbolic Kepler time. For every
azimuth on the solid limb, trace the chief ray from the photographic centre
through the four parallel refractive slabs to the retaining lips. The test
does not include an atmospheric halo or a finite entrance pupil.
"""
from pathlib import Path
import sys,os,math
import numpy as np
from scipy.spatial.transform import Rotation
import master as m
from take import read,write
P=m.P
glass=[(-.0055,.0025,1.488),(.017,.042,1.459),(.064,.089,1.459),(.111,.123,1.458)]
def test(setup):
    stage=read(setup)
    assert stage['shot']=='window' and stage['notes']['pane_mm']==[8.,25.,25.,12.]
    sky=read(P/'stores/earth/timeline.json')
    table=read(P/'nav/assist2099.json')
    c3=table['earth_v_infinity_kms']**2
    assert abs(sky['c3_km2_s2']-c3)<1e-6
    GM=sky['gm_km3_s2'];R=sky['radius_km']
    a=GM/c3
    e=1.+sky['periapsis_km']/a
    theta=np.arange(720)*2*math.pi/720
    N=np.array([0.,0.,1.])
    apertures=[(-.011,.263),(-.019,.269),(-.063,.282)]
    for i,(lo,hi,ior) in enumerate(glass):
        apertures.extend(((lo,.2723+.0015*i),(hi+.0031,.2723+.0015*i)))
    for j,y in enumerate([.01383,.06083,.10783]):apertures.append((y,.2711+.0016*j))
    rows=[];maxError=0.
    for k,(pose,track) in enumerate(zip(sky['poses'],stage['track'],strict=True)):
        assert pose['frame']==track[0]==k
        p=np.array(pose['vessel']);v=np.array(pose['velocity_inertial'])
        r=np.linalg.norm(p);t=pose['t']
        # a is the positive magnitude of the negative semimajor axis.
        H=np.arccosh((1.+r/a)/e)
        exact=np.sqrt(a**3/GM)*(e*np.sinh(H)-H)
        maxError=max(abs(exact-t),maxError)
        assert abs(np.dot(v,v)-2.*GM/r-c3)<.000001
        eye=np.array(track[1:4]);lens=track[8]
        rot=Rotation.from_quat(np.roll(track[4:8],-1)).as_matrix()
        z=np.asarray(pose['basis']).T@(-p/r)
        arc=np.arcsin(R/r)
        x=np.cross(z,N);x/=np.linalg.norm(x)
        y=np.cross(x,z)
        ray=z*math.cos(arc)+np.sin(arc)*(np.cos(theta)[:,None]*x+np.sin(theta)[:,None]*y)
        assert np.min(ray[:,1])>.92
        local=ray@rot
        im=(lens/36.)*(local[:,[0,1]]/(-local[:,2:]))
        margins=np.array([.5,9./32])-np.max(np.abs(im),axis=0)
        clear=[]
        for at,aperture in apertures:
            span=(at-eye[1])/ray[:,1]
            # Snell's law. Transverse slope is direction in the air gap
            # divided by sqrt(n^2 - sin(theta_air)^2) in a glass slab.
            for lo,hi,index in glass:
                depth=np.clip(at-lo,0.,hi-lo)
                span+=depth*(1./np.sqrt(index**2-1.+ray[:,1]**2)-1./ray[:,1])
            offset=eye[[0,2]]+ray[:,[0,2]]*span[:,None]
            clear.append(aperture-np.max(np.linalg.norm(offset,axis=1)))
        rows.append([k,r-R,np.degrees(2*arc),1000*min(clear),3840*min(margins),3840*np.ptp(im[:,0])])
    a=np.asarray(rows)
    assert len(a)==144 and maxError<.0001
    hdr=['frame','height_km','angular_diameter_deg','mechanical_margin_mm','frame_margin_UHD_px','disc_span_UHD_px']
    test=dict(columns=hdr,azimuths=720,scope='Solid limb, parallel slabs, chief ray. Excludes cloud tops, lens blur, finite aperture and atmosphere.',
            kepler_error_s=maxError,min_margin_mm=float(np.min(a[:,3])),min_screen_px=float(np.min(a[:,4])),
            track=np.round(a,6).tolist())
    print('Check',maxError,'s. Minima and maxima',np.min(a,axis=0),np.max(a,axis=0))
    return test
def check_edge(im,idx,sky,take):
    import cv2 as cv
    h,w=im.shape
    pose=sky['poses'][idx]
    cam=take['track'][idx]
    view=Rotation.from_quat(np.roll(cam[4:8],-1)).as_matrix()
    xyz=np.array(pose['vessel']);rho=np.linalg.norm(xyz)
    earth=np.array(pose['basis']).T@(-xyz/rho)
    sun=np.array(pose['basis']).T@np.array(pose['sun'])
    alpha=np.arcsin(sky['radius_km']/rho)
    A=np.cross(earth,[0.,0.,1.]);A/=np.linalg.norm(A);B=np.cross(A,earth)
    beta=np.arange(360)*np.pi/180
    cross=np.cos(beta)[:,None]*A+np.sin(beta)[:,None]*B
    rays=np.cos(alpha)*earth+np.sin(alpha)*cross
    # View apparent surface normals in the plane containing the Sun.
    normal=np.cos(alpha)*cross-np.sin(alpha)*earth
    near=normal@sun>.24
    def sensor(r):
        local=r@view
        return w*cam[8]/36.*local[...,:2]/(-local[...,2:])*[1.,-1.]+[w*.5-.5,h*.5-.5]
    centre=sensor(earth);p=sensor(rays)[near]
    dr=p-centre
    delta=np.linspace(-.038,.03,69)
    xy=p[:,None,:]+dr[:,None,:]*delta[None,:,None]
    field=cv.remap(im,xy.astype('f'),None,cv.INTER_LINEAR).astype('f')
    edge=np.argmax(field[:,:-4]-field[:,4:],axis=1)+2
    contrast=(field[:,:-4]-field[:,4:]).max(axis=1)
    accept=contrast>8.0
    fractions=[None,None,None]
    if accept.any():
        fractions=np.round(100*np.percentile(delta[edge][accept],[10.,50.,90.]),3).tolist()
    return [idx,int(near.sum()),int(accept.sum()),*fractions,*np.round(centre,1).tolist()]

if __name__=='__main__':
    preview=len(sys.argv)>1
    target=P/('tests/port08' if preview else 'capture/lot9')/'window/setup.json'
    report=test(target)
    if not preview:write(P/'validation/limb.json',report)