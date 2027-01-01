/* A static camera in the osculating plane of the encounter.
   The cursor changes physical time, independently of the film clock. */
(function(){
 'use strict';
 const node=id=>document.getElementById(id), canvas=node('conic'),range=node('offset');
 const ctx=canvas.getContext('2d'),PI=Math.PI;
 const f=(x,d=3)=>x.toLocaleString('en-US',{minimumFractionDigits:d,maximumFractionDigits:d});
 const two=n=>String(Math.floor(n)).padStart(2,'0');
 const line=(x,y,X,Y,col,w=1)=>{
  ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(X,Y);ctx.strokeStyle=col;ctx.lineWidth=w;ctx.stroke();
 };
 const circ=(x,y,r,col,fill=false,w=1)=>{
  ctx.beginPath();ctx.arc(x,y,r,0,PI*2);ctx.lineWidth=w;
  if(fill){ctx.fillStyle=col;ctx.fill()}else{ctx.strokeStyle=col;ctx.stroke()}
 };
 const txt=(label,x,y,col='#b1b5be',align='center')=>{ctx.fillStyle=col;ctx.textAlign=align;ctx.fillText(label,x,y)};
 const iv='#ffefd8',ab='#eec490',muted='#697787';
 let key='',p,points,span,extent,panDistance=0,drag=null;
 function planet(x,y,r){
  const j=key==='jupiter',t=j?'242,201,157':'174,225,237',shade=(a)=>'rgba('+t+','+a+')';
  const g=ctx.createRadialGradient(x,y,0,x,y,r*2.1);
  g.addColorStop(0,shade(.13));g.addColorStop(.43,shade(.07));g.addColorStop(1,shade(0));
  circ(x,y,2.1*r,g,true);
  ctx.save();ctx.translate(x,y);ctx.rotate(j?.14:-.77);
  const phase=(front)=>{
   if(j)return;
   for(const [q,a] of [[1.76,.35],[1.93,.6],[2.05,.23]]){
    ctx.beginPath();ctx.ellipse(0,0,r*q,r*q*.13,0,front?0:PI,front?PI:2*PI);
    ctx.strokeStyle=shade(a);ctx.lineWidth=.85;ctx.stroke()
   }
  };
  phase(false);
  const body=ctx.createRadialGradient(-.65*r,-.76*r,.1*r,0,0,r*1.26);
  body.addColorStop(0,j?'#dec097':'#a0d7de');body.addColorStop(.48,j?'#816956':'#477181');
  body.addColorStop(.79,'#182028');body.addColorStop(1,'#070b11');
  circ(0,0,r,body,true);
  ctx.save();ctx.beginPath();ctx.arc(0,0,r,0,2*PI);ctx.clip();
  for(let q=-7;q<=7;q++){
   const d=q/8,y0=d*r;
   ctx.beginPath();ctx.ellipse(0,y0,r*Math.sqrt(1-d*d),r*.14,0,0,PI);
   ctx.strokeStyle=shade(.41);ctx.lineWidth=.65;ctx.stroke()
  }
  for(let q=-4;q<5;q++){
   ctx.beginPath();ctx.moveTo(0,-r);ctx.bezierCurveTo(q*r/3.34,-r*.69,q*r/3.34,r*.82,0,r);
   ctx.strokeStyle=shade(.28);ctx.lineWidth=.7;ctx.stroke();
  }
  ctx.restore();phase(true);circ(0,0,r,shade(.8),false,1.05);ctx.restore();
 }
 function draw(){
  if(!p||!canvas.clientWidth||!ctx)return;
  const w=canvas.clientWidth,h=canvas.clientHeight,small=w<540;
  const ratio=Math.min(devicePixelRatio||1,2.5),ww=Math.round(w*ratio),hh=Math.round(h*ratio);
  if(canvas.width!==ww||canvas.height!==hh){canvas.width=ww;canvas.height=hh}
  ctx.setTransform(ratio,0,0,ratio,0,0);ctx.clearRect(0,0,w,h);
  const pad=small?24:46,per=points[points.length>>1];
  const scale=Math.min((w/2-pad)/extent,(h-(small?78:105))/(per.y+p.radius));
  const ox=w/2,oy=(h+(per.y-p.radius)*scale)/2+5;
  panDistance=scale*extent;
  const X=x=>ox+scale*x,Y=y=>oy-scale*y;
  ctx.font=(small?'10':'12')+'px Consolas,monospace';
  const tick=key==='jupiter'?100000:50000;
  const centerY=oy, step=tick*scale;
  for(let n=-8;n<=8;n++){
   let u=ox+n*step,v=centerY+n*step;
   if(u>15&&u<w-15)line(u,19,u,h-19,'#c4d2ea0f');
   if(v>15&&v<h-15)line(19,v,w-19,v,'#c4d2ea0f');
   for(let m=-8;m<=8;m++){
    const my=centerY+m*step;
    if(u>11&&u<w-11&&my>14&&my<h-14){line(u-2,my,u+2,my,'#a6b3cd44');line(u,my-2,u,my+2,'#a6b3cd44')}
   }
  }
  const sx=small?17:32,sy=h-25;
  line(sx,sy,sx+step,sy,muted);line(sx,sy-3,sx,sy+3,muted);line(sx+step,sy-3,sx+step,sy+3,muted);
  txt(f(tick,0)+' km',sx,sy-9,'#929eac','left');
  const t=Number(range.value),now=Orbits.state(p,t),curX=X(now.x),curY=Y(now.y);
  ctx.setLineDash([2,5]);line(ox,oy,curX,curY,'#d5e7ff90');ctx.setLineDash([]);
  ctx.lineWidth=1.35;ctx.strokeStyle='#7b8597';ctx.beginPath();
  points.forEach((a,i)=>i?ctx.lineTo(X(a.x),Y(a.y)):ctx.moveTo(X(a.x),Y(a.y)));ctx.stroke();
  ctx.strokeStyle=ab;ctx.beginPath();
  for(const a of points){if(a.t>=t)break;ctx.lineTo(X(a.x),Y(a.y))}
  ctx.lineTo(curX,curY);ctx.stroke();
  for(let i=0;i<points.length;i+=12){
   let pt=points[i],on=pt.t<t;
   circ(X(pt.x),Y(pt.y),pt.t===0?3.3:1.8,on?ab:'#95a1b0',true)
  }
  planet(ox,oy,scale*p.radius);
  const captionY=oy+scale*p.radius;
  if(key==='jupiter'||!small)txt(p.name.toUpperCase(),ox,captionY+(small?15:20),'#cad0d5');
  if(!small){txt('IN',X(-extent)-6,Y(points[0].y)+20,'#8f99a9');txt('OUT',X(extent)+6,Y(points[0].y)+20,'#8f99a9')}
  const halo=ctx.createRadialGradient(curX,curY,1,curX,curY,21);
  halo.addColorStop(0,'#fff3c680');halo.addColorStop(1,'#ffedbc00');
  circ(curX,curY,21,halo,true);circ(curX,curY,9,'#ffe7c790');circ(curX,curY,4.2,iv,true);
  txt('SEVEN',Math.max(curX,22),Math.max(curY-19,12),iv,curX>w-25?'right':'center');
 }
 function move(t){
  const n=Math.min(span,Math.max(-span,Math.round(t)));
  range.value=String(n);range.style.setProperty('--fill',((n+span)/(2*span)*100)+'%');
  const abs=Math.abs(n);
  node('timeOffset').textContent=(n<0?'−':n>0?'+':'')+two(abs/3600)+':'+two(abs%3600/60)+':'+two(abs%60);
  range.setAttribute('aria-valuetext',n===0?'Closest approach':f(abs,0)+' seconds '+(n<0?'before':'after')+' closest approach');
  const state=Orbits.state(p,n);
  node('aidAlt').textContent=f(state.alt,0);
  node('aidWorld').textContent=f(state.speed);node('aidSun').textContent=f(state.solarSpeed);
  draw()
 }
 function pick(k,change=true){
  if(!window.Flight?.sections||!window.Encounters||!window.Orbits)return;
  if(!Object.hasOwn(window.Encounters,k))k='jupiter';
  key=k;p=window.Encounters[k];span=p.span;
  if(change)history.replaceState(null,'','#making/'+k);
  range.min=-span;range.max=span;
  const jf=k==='jupiter';
  node('jove').setAttribute('aria-pressed',String(jf));node('icegiant').setAttribute('aria-pressed',String(!jf));
  node('worldname').textContent='Relative to '+p.name;
  const q=Orbits.encounter(p);
  node('aidDelta').textContent='+'+f(q.delta);node('aidAngle').textContent=f(q.bend,2);
  const section=window.Flight.sections.find(s=>s.key===key);
  node('seeArc').href='#flight/'+p.cue;
  const count=span/3600*2*12;
  points=Array.from({length:count+1},(_,i)=>{const t=(2*i/count-1)*span;return {t,...Orbits.state(p,t)}});
  extent=points.at(-1).x;
  move(section.rows[p.cue-section.first][0])
 }
 node('jove').onclick=()=>pick('jupiter');node('icegiant').onclick=()=>pick('uranus');
 node('inbound').onclick=()=>move(-span);node('outbound').onclick=()=>move(span);node('peri').onclick=()=>move(0);
 range.oninput=()=>move(+range.value);
 const shift=e=>{
  if(!panDistance)return;
  const b=canvas.getBoundingClientRect();
  const x=(e.clientX-b.left-b.width/2)*extent/panDistance;
  const h=Math.asinh(x/(p.a*Math.sqrt(p.e*p.e-1)));
  move((p.e*Math.sinh(h)-h)*p.a*Math.sqrt(p.a/p.mu))
 };
 canvas.onpointerdown=e=>{if(e.button!==0)return;drag=e.pointerId;canvas.setPointerCapture(drag);shift(e)};
 canvas.onpointermove=e=>{if(e.pointerId===drag)shift(e)};
 canvas.onpointercancel=canvas.onlostpointercapture=canvas.onpointerup=()=>{drag=null};
 if(window.ResizeObserver)new ResizeObserver(draw).observe(canvas);else window.addEventListener('resize',draw);
 window.mountMaking=k=>{pick(k||key||'jupiter',false)}
})();
