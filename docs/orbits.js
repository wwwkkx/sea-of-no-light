/* Planet-centred hyperbolas. Inputs use seconds, kilometres and ICRS vectors.
   The same scalar equation is evaluated in Assets/Solar/Deep/Flyby.cs. */
(function(scope){
  'use strict';
  function state(p,t) {
    const {a,e,mu,radial,forward,planet}=p;
    const m=t/(a*Math.sqrt(a/mu)), k=Math.sqrt(e*e-1), excess=Math.sqrt(mu/a);
    let h=Math.asinh(m/e);
    for (let i=0; i<14; ++i) {
      const correction=(e*Math.sinh(h)-h-m)/(e*Math.cosh(h)-1);
      h-=correction;
      if (Math.abs(correction)<2e-14) break;
    }
    const sh=Math.sinh(h),ch=Math.cosh(h),r=a*(e*ch-1);
    const x=a*k*sh, y=a*(e-ch);
    const vx=excess*k*ch/(e*ch-1), vy=-excess*sh/(e*ch-1);
    const v=radial.map((u,i)=>vy*u+vx*forward[i]);
    const solarSpeed=Math.hypot(...v.map((u,i)=>u+planet[i]));
    return {x,y,vx,vy,r,alt:r-p.radius,speed:Math.hypot(...v),solarSpeed,g:mu*1000/(r*r)};
  }
  function encounter(p) {
    const {a,e,mu,radial,forward,planet}=p;
    const k=Math.sqrt(e*e-1),excess=Math.sqrt(mu/a);
    const far=sign=>Math.hypot(...radial.map((u,i)=>planet[i]+excess/e*(k*forward[i]-sign*u)));
    const incoming=far(-1),outgoing=far(1);
    return {excess,incoming,outgoing,delta:outgoing-incoming,bend:360/Math.PI*Math.asin(1/e),closest:a*(e-1)-p.radius};
  }
  scope.Orbits={state,encounter};
})(globalThis);

