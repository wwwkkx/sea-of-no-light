"""Measure full-grade margins for both silhouettes in each pickup.
Geometry is measured in camera space at the exposure centres. The table for
the two adjacent exposure centres also bounds fast pans at either shutter edge.
"""
from overlap import *
from instrument_pass.comms import commset as original
def extent(fn,track):
    b=Parts()
    fn(b.local((-.459,-.237,.11),rz(1.21)),True)
    values=[q for entry in b.books.values() for q in entry[1]]
    radii=[np.zeros(len(v)) for v in values]
    for (_,radius,res),strand in b.strands.items():
        for pts,_ in strand:
            values.append(pts)
            radii.append(np.full(len(pts),radius))
    a=np.concatenate(values,dtype='f')
    rad=np.concatenate(radii)
    out=[]
    for pose in track:
        p=(a-np.array(pose[1:4]))@np.array(Quaternion(pose[4:8]).to_matrix())
        xy=np.array([1920.,1080.])+pose[8]*(3840./36.)*p[:,:2]/(-p[:,2:])*[1.,-1.]
        visible=(xy[:,1]>-76)&(xy[:,1]<2236)
        # Perspective dilation by the strand radius, then the thin-lens
        # circle of confusion. Use the larger radius of the two z bounds.
        f=pose[8]*.001;focus=pose[9];n=pose[10]
        z=-p[:,2]
        assert np.min(z-rad)>f
        c=f*f/(2*n*(focus-f))*np.maximum(abs(1.-focus/(z-rad)),abs(1.-focus/(z+rad)))
        expand=(c+f*(1.+abs(p[:,0])/z)*rad/(z-rad))*(3840/.036)+1.5
        out.append((float((xy[:,0]-expand)[visible].min()),float((xy[:,0]+expand)[visible].max())))
    return np.asarray(out)
if __name__=='__main__':
    folder=P/'capture/ear12/pulse'
    tracks=json.loads((folder/'setup.json').read_text('utf8'))['track']
    gates=np.asarray(json.loads((folder/'run-0.json').read_text('utf8'))['gates'])
    v1=extent(original,tracks);v2=extent(commset,tracks)
    assert v1.shape==v2.shape==(174,2)
    both=np.column_stack((np.minimum(v1[:,0],v2[:,0]),np.maximum(v1[:,1],v2[:,1])))
    times=np.arange(174)
    lo=np.asarray([min(both[max(0,i-1):i+2,0]) for i in times])
    hi=np.asarray([max(both[max(0,i-1):i+2,1]) for i in times])
    left=np.where(gates[:,0]>0,lo-(gates[:,2]-58.),1e4)
    right=np.where(hi>0,gates[:,3]+58.-hi,1e4)
    print('RIM',np.min(left),np.argmin(left),np.min(right),np.argmin(right),flush=True)
    print('offsets',np.min(v1-v2,axis=0),np.max(v1-v2,axis=0),flush=True)
    output=dict(checked=174,camera=[3840,2160],unit='pixels',safety='Includes adjacent exposure centres, curve diameter, a thin-lens defocus radius and 1.5 px sampling support.',
        min_full_coverage_left_px=round(float(np.min(left)),4),min_full_coverage_right_px=round(float(np.min(right)),4),
        columns=['frame','first_min','first_max','pickup_min','pickup_max','min_with_neighbours','max_with_neighbours'],
        rows=np.round(np.column_stack((times,v1,v2,lo,hi)),3).tolist())
    (P/'validation'/'seam.json').write_text(json.dumps(output),'utf8')
