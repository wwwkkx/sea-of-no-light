"""Combine actual game subframes into a single exposure on the local GPU."""
import math
import moderngl as gl


VERTEX="""#version 430
void main(){
    vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);
    gl_Position=vec4(2.*p-1.,0.,1.);
}
"""
EXPOSE="""#version 430
out vec4 colour;
uniform sampler2D sensor;
uniform int formatCode;
uniform float weight;
vec3 decode(vec3 c){
    return mix(c/12.92,pow((c+.055)/1.055,vec3(2.4)),greaterThan(c,vec3(.04045)));
}
void main(){
    ivec2 p=ivec2(gl_FragCoord.xy);
    p.y=textureSize(sensor,0).y-1-p.y;
    vec4 sampleRgb=texelFetch(sensor,p,0);
    vec3 rgb=formatCode==3?sampleRgb.bgr:formatCode==4?sampleRgb.gba:sampleRgb.rgb;
    colour=vec4(decode(rgb)*weight,weight);
}
"""
DEVELOP="""#version 430
out vec4 colour;
uniform sampler2D sensor;
vec3 encode(vec3 c){
    return mix(c*12.92,1.055*pow(max(c,0.),vec3(1./2.4))-.055,
               greaterThan(c,vec3(.0031308)));
}
void main(){
    ivec2 p=ivec2(gl_FragCoord.xy);
    vec4 linear=texelFetch(sensor,p,0);
    // No synthesized pixels or optical flow. Preserve the player's own
    // ACES curve. Keep the grading and the typography for the final print.
    vec3 c=linear.rgb/max(.0001,linear.a);
    colour=vec4(encode(c),1.);
}
"""


class Exposure:
    def __init__(self,w,h,samples):
        self.shape=w,h
        self.ctx=ctx=gl.create_standalone_context(require=430)
        self.model=ctx.info['GL_RENDERER']
        self.buffers={}
        self.n=samples
        self.next=0
        # A tapered shutter. No subframe from the previous or following
        # exposure is permitted, including at an edit.
        self.weights=[.03+max(0.,math.cos(math.pi*((i+.5)/samples-.5)))**2.6
                      for i in range(samples)]
        if samples>10:
            # The player has already closed the shutter for half of the
            # period. Give its inner 80% full weight with a short shoulder.
            self.weights=[min(1.,(min(i,samples-1-i)+.5)*10/samples) for i in range(samples)]
        self.weights=[w/sum(self.weights) for w in self.weights]
        self.hdr=ctx.texture((w,h),4,dtype='f2')
        self.sdr=ctx.texture((w,h),3,dtype='f1')
        self.neg=ctx.framebuffer([self.hdr])
        self.print=ctx.framebuffer([self.sdr])
        self.expose=ctx.program(vertex_shader=VERTEX,fragment_shader=EXPOSE)
        self.develop=ctx.program(vertex_shader=VERTEX,fragment_shader=DEVELOP)
        self.a=ctx.vertex_array(self.expose,[])
        self.b=ctx.vertex_array(self.develop,[])
        self.ctx.blend_func=gl.ONE,gl.ONE
        self.expose['sensor'].value=0
        self.develop['sensor'].value=0

    def sample(self,index,fmt,raw):
        assert index==self.next and fmt in (1,2,3,4)
        self.next+=1
        n=index%self.n
        if fmt not in self.buffers:
            self.buffers[fmt]=self.ctx.texture(self.shape,3 if fmt==1 else 4,dtype='f1')
        source=self.buffers[fmt]
        source.write(raw,alignment=1)
        self.neg.use()
        if n==0:self.neg.clear()
        self.ctx.enable_only(gl.BLEND)
        source.use(location=0)
        self.expose['formatCode'].value=fmt
        self.expose['weight'].value=self.weights[n]
        self.a.render(vertices=3)
        if n+1<self.n:return None
        self.ctx.enable_only(0)
        self.print.use()
        self.hdr.use(location=0)
        self.b.render(vertices=3)
        return self.print.read(components=3,alignment=1)

    def close(self):
        for b in (*self.buffers.values(),self.neg,self.print,self.hdr,self.sdr,
                  self.a,self.b,self.expose,self.develop):
            b.release()
        self.ctx.release()

    def __enter__(self):return self
    def __exit__(self,*args):self.close()


if __name__=='__main__':
    import numpy as np
    for fmt in range(1,5):
        rgb=np.random.default_rng(812).integers(0,256,(72,128,4),dtype=np.uint8)
        expected=rgb[:,:,0:3]
        if fmt==3:expected=expected[:,:,::-1]
        if fmt==4:expected=rgb[:,:,1:4]
        with Exposure(128,72,5) as e:
            data=rgb if fmt!=1 else expected
            for j in range(5):
                result=e.sample(j,fmt,bytearray(data.tobytes()))
            value=np.frombuffer(result,'u1').reshape(72,128,3)
            assert np.max(abs(expected[::-1].astype(int)-value))<=1
    print('Four channel orders and scanline orientations passed')
