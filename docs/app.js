/* Sea of No Light • AresW. Screen time is kept separate from modeled time. */
'use strict';
const $ = name => document.getElementById(name);
const qa = sel => Array.from(document.querySelectorAll(sel));
const F = JSON.parse($('filmIndex').textContent), FPS = F.fps, COUNT = F.frames, END = COUNT - 1;
const pad = n => String(n).padStart(2,'0');
const stamp = f => pad(Math.floor(f/1440))+':'+pad(Math.floor(f/24)%60);
const precise = f => stamp(f)+':'+pad(f%24);
const clamp = (x,a,b) => Math.max(a,Math.min(b,x));
const icon = (id,n) => $(id).querySelector('use').setAttribute('href','#'+n);
const mark = (el,on) => el.setAttribute('aria-pressed',String(on));
const label = (id,t) => {$(id).setAttribute('aria-label',t);$(id).title=t};
const later = (id,fn) => $(id).addEventListener('click',fn);
const ready = (el,name,v) => el.classList.toggle(name,v);
let noteTimer;
function note(s){$('notice').textContent=s;$('notice').hidden=false;clearTimeout(noteTimer);noteTimer=setTimeout(()=>$('notice').hidden=true,3800)}
const md=matchMedia('(prefers-reduced-motion: reduce)');
const offline=location.protocol==='file:';
const $film=$('film'), v=$('feature'), a=$('amb'), hall=$('auditorium');
const previews=[
 ['umbra','Event horizon','20.5%','94%','50% 50%','51% 50%','52% 50%'],
 ['signal','The suit','23%','90%','50% center','47% center','49% center'],
 ['ascent','Liftoff','21%','94%','center','48% center','50% center'],
 ['jupiter','Jupiter','29%','101%','center','43% center','40% center'],
 ['throat','The crossing','17%','98%','center','46% center','57% center']
];
let active=-1, reel=null, deck=$('openingPoster'), motion=!md.matches && !navigator.connection?.saveData, audible=false;
let wasSound=false, current='film', dataMode=false, frameNo=0, studyNo=0, shotIdx=0;
let resumeStory=null,returnTo='#film', playerSource=null, newFrame=-1, pendingPlay=false, busySeek=false, resumeAfterDrag=false;
let lastMove, pendingRetry=0, resetWait, frameObserver=false, activeHash='', lastSection='', lastTick=0;
// The muxed fMP4 presentation starts two frames after its first decode timestamp.
// Always establish the media timeline on fragment zero before a direct seek.
let videoOrigin=0;
const sampleTime=n=>n===0?0:Math.min((n+.5)/FPS+videoOrigin,Number.isFinite(v.duration)?v.duration-.001:Infinity);
const clockFrame=time=>clamp(Math.floor((time-videoOrigin)*FPS+.0001),0,END);
const inFilm=()=>current==='film'&&!$('scenes').open;
function displayMotion(){
 if(!reel)return;
 if(inFilm() && motion && !document.hidden){reel.play().catch(()=>{});}else reel.pause();
 icon('motion',motion?'pause':'play');label('motion',motion?'Pause background':'Play background');
}
function chooseReel(i,intro=false){
 i=(i+previews.length)%previews.length;
 if(active===i&&!deck?.classList.contains('montage'))return;
 const [key,title,dx,w,focus,narrow,portrait]=previews[i];
 active=i;
 $('currentNo').textContent=pad(i+1);$('reelName').textContent=title;
 qa('#strip button').forEach((b,k)=>mark(b,k===i));
 const wrap=document.createElement('div');
 wrap.className='reel';
 for(const [k,val] of Object.entries({'--offset':dx,'--width':w,'--focus':focus,'--focus-narrow':narrow,'--portrait':portrait}))wrap.style.setProperty(k,val);
 const pic=new Image();pic.alt='';pic.decoding='async';pic.src='stills/'+key+'.webp';
 const clip=document.createElement('video');clip.muted=clip.defaultMuted=true;clip.playsInline=true;
 clip.preload='none';clip.disablePictureInPicture=true;clip.src='reels/'+(intro?'first-look':key)+'.mp4';clip.loop=!intro;
 if(intro){
  wrap.classList.add('montage');
  $('reelName').textContent='First look';
  const settle=()=>{if(reel===clip)chooseReel(0)};
  clip.addEventListener('ended',settle,{once:true});
  clip.addEventListener('error',settle,{once:true});
 }
 clip.addEventListener('playing',()=>{if(active===i)clip.classList.add('ready')});
 clip.addEventListener('timeupdate',()=>{if(!intro&&clip.duration>0 && clip.currentTime>clip.duration-.7)clip.classList.remove('ready');else if(!clip.paused&&clip.currentTime<.8)clip.classList.add('ready')});
 if(reel)reel.pause();
 const prev=deck;
 wrap.append(pic,clip);
 $('cosmos').prepend(wrap);
 deck=wrap;reel=clip;
 const show=()=>{
  if(wrap!==deck){wrap.remove();return}
  wrap.classList.add('on');
  if(prev){prev.classList.remove('on');setTimeout(()=>prev.remove(),1100)}
 };
 if(!prev)show();
 else if(prev.id==='openingPoster'){
  // The film may start before the full-size still has arrived.
  const reveal=()=>{if(!wrap.classList.contains('on'))show()};
  clip.addEventListener('playing',reveal,{once:true});
  pic.decode().then(reveal).catch(()=>{if(!motion)show()});
 }else pic.decode().catch(()=>{}).then(show);
 displayMotion();
}
function audioUI(){
 mark($('sound'),audible);$('sound').lastElementChild.textContent=audible?'Sound on':'Sound off'
}
function ambience(on){
 audible=on;audioUI();
 if(on){a.volume=.72;a.play().catch(()=>{if(a.paused){audible=false;audioUI()}})}
 else a.pause()
}
previews.forEach(([k,name],i)=>{
 const b=document.createElement('button');b.type='button';b.title=name;b.setAttribute('aria-label','Preview '+name);
 const im=new Image();im.src=i===0?deck.querySelector('img').src:'stills/'+k+'-sm.webp';im.alt='';b.append(im);b.onclick=()=>chooseReel(i);$('strip').append(b)
});
later('sound',()=>ambience(!audible));later('motion',()=>{motion=!motion;displayMotion()});
later('prevReel',()=>chooseReel(active-1));later('nextReel',()=>chooseReel(active+1));
md.addEventListener?.('change',e=>{motion=!e.matches;displayMotion()});
document.addEventListener('visibilitychange',()=>{displayMotion();if(document.hidden)a.pause();else if(inFilm()&&audible)ambience(true)});
const menu = on => {ready(document.body,'menu-open',on);$('menuB').setAttribute('aria-expanded',String(on));icon('menuB',on?'close':'menu');$('menuB').setAttribute('aria-label',on?'Close navigation':'Open navigation')};
later('menuB',()=>menu(!document.body.classList.contains('menu-open')));
document.addEventListener('click',e=>{if(!e.target.closest('#menuB'))menu(false)});
function positionOf(arr,frame,fn){
 let i=arr.length-1;
 while(i>0&&fn(arr[i])>frame)i--;
 return i;
}
const dialog=$('scenes');
let drawerFromPlayer=false,drawerPlay=false;
function fillDrawer(key){
 qa('[data-index]').forEach(b=>mark(b,b.dataset.index===key));
 const rows=F[key],highlight=drawerFromPlayer?positionOf(rows,frameNo,r=>r[1]):-1;
 $('entries').replaceChildren(...rows.map(([title,f,p],i)=>{
  const b=document.createElement('button');b.type='button';b.className='entry'+(i===highlight?' current':'');
  const pic=new Image();pic.loading='lazy';pic.alt='';pic.src='stills/'+(key==='shots'?'shot-':'chapter-')+pad(i)+'.webp';
  const nm=document.createElement('span');nm.textContent=title;
  const tm=document.createElement('span');tm.className='tm';tm.textContent=key==='shots'?precise(f):stamp(f);
  b.append(pic,nm,tm);
  b.onclick=()=>{drawerPlay=false;dialog.close();startScreen(f,drawerFromPlayer&&dataMode,true)};
  return b
 }));
 $('entries').scrollTop=0;
 if(highlight>0)$('entries').querySelector('.current')?.scrollIntoView({block:'center'})
}
function drawer(){
 drawerFromPlayer=current==='theatre';drawerPlay=drawerFromPlayer&&!v.paused;
 if(drawerFromPlayer)v.pause();
 dialog.showModal();displayMotion();fillDrawer('chapters');$('closeIndex').focus()
}
dialog.addEventListener('close',()=>{displayMotion();if(drawerPlay&&current==='theatre')playActual();drawerPlay=false});
dialog.onclick=e=>{if(e.target===dialog&&e.clientX<dialog.getBoundingClientRect().left)dialog.close()};
later('indexB',drawer);later('toc',drawer);later('closeIndex',()=>dialog.close());
qa('[data-index]').forEach(b=>b.onclick=()=>fillDrawer(b.dataset.index));
function flip(view){
 current=view;document.body.dataset.view=view;
 $('mast').hidden=view==='theatre'||view==='trailer';
 qa('.view').forEach(s=>s.hidden=s.id!==view);
 qa('nav a').forEach(l=>{if(l.hash==='#'+view)l.setAttribute('aria-current','page');else l.removeAttribute('aria-current')});
 menu(false);displayMotion();
}
function setLocation(s,replace=false){
 activeHash=s;
 if(location.hash!==s)history[replace?'replaceState':'pushState'](null,'',s)
}
function showTransport(){
 $('screen').classList.remove('inactive');clearTimeout(lastMove);
 if(!v.paused&&!dataMode)lastMove=setTimeout(()=>{if(!v.paused&&!busySeek&&!dataMode&&!dialog.open)$('screen').classList.add('inactive')},2700)
}
function playActual(){
 if(current!=='theatre'||dialog.open)return;
 if(v.ended)go(0);
 const res=v.play();res?.catch(e=>{if(e.name==='NotAllowedError'){pendingPlay=false;updateTools()}else if(e.name!=='AbortError')reportPlayer()})
}
function toggle(){if(v.paused){pendingPlay=true;if(v.readyState>=1)playActual();else{v.play().catch(()=>{});$('loading').hidden=false}}else{pendingPlay=false;v.pause()}}
// The source list is low to high. Let HLS choose a rendition unless the viewer picks one.
const masterPlaylist='stream/sea.m3u8?v=uhd1';
const quality=$('quality');
let requestedHeight=0, firstFrameTimer, recovering=false;
const resolution=h=>h===2160?'4K · 2160p':h+'p';
const streams=[720,1080,2160];
function showQuality(levels){
 quality.replaceChildren(new Option('Auto','0'));
 for(const {height} of [...levels].reverse())quality.add(new Option(resolution(height),String(height)));
 if(!levels.some(l=>l.height===requestedHeight))requestedHeight=0;
 quality.value=String(requestedHeight);
 quality.hidden=levels.length<2;
}
function refreshAuto(){
 const height=v.videoHeight;
 quality.options[0].textContent=height&&!requestedHeight?'Auto · '+(height===2160?'4K':height+'p'):'Auto';
}
function nativeQuality(){
 const position=frameNo,play=pendingPlay||!v.paused;
 if(newFrame<0)newFrame=position;
 pendingPlay=play;
 v.src=requestedHeight?'stream/'+requestedHeight+'/index.m3u8':masterPlaylist;
 if(play)v.play().catch(()=>{});
}
function selectQuality(height){
 requestedHeight=height;
 if(playerSource==='local')return;
 if(!playerSource||playerSource==='loading')return;
 const selected=quality.querySelector('option[value="'+height+'"]');
 if(!selected){
  if(height===2160)note('4K is unavailable on this device. Using Auto.');
  requestedHeight=0;
 }
 quality.value=String(requestedHeight);
 refreshAuto();
 if(playerSource==='native'){nativeQuality();return}
 const h=playerSource,index=h.levels.findIndex(l=>l.height===requestedHeight);
 h.capLevelToPlayerSize=index<0;
 if(index>=0)h.autoLevelCapping=-1;
 // A manual selection should be visible now, even while paused on a flight record.
 if(index<0)h.nextLevel=-1;
 else if(h.currentLevel!==index||h.autoLevelEnabled)h.currentLevel=index;
}
function fallBackFromUHD(){
 if(requestedHeight!==2160||recovering||current!=='theatre')return false;
 recovering=true;
 clearTimeout(firstFrameTimer);
 const wasPlaying=pendingPlay||!v.paused;
 const at=newFrame>=0?newFrame:frameNo;
 if(playerSource?.destroy)playerSource.destroy();
 playerSource=null;pendingRetry=0;requestedHeight=0;videoOrigin=0;
 v.removeAttribute('src');v.load();
 newFrame=at;pendingPlay=wasPlaying;loadFeature();
 note('4K playback stalled. Continuing on Auto.');
 return true
}
function avoidLongStartup(){
 clearTimeout(firstFrameTimer);
 if(requestedHeight===2160 && current==='theatre'){
  firstFrameTimer=setTimeout(()=>{if(v.readyState<3&&(pendingPlay||!v.paused))fallBackFromUHD()},18000);
 }
}
quality.onchange=()=>{selectQuality(Number(quality.value));avoidLongStartup();showTransport()};
v.addEventListener('resize',refreshAuto);
function reportPlayer(){
 $('loading').hidden=true;
 $('warning').innerHTML='Playback interrupted. <button id="tryAgain">Retry</button> or <a href="https://github.com/wwwkkx/sea-of-no-light/releases/latest" target="_blank" rel="noopener">open downloads</a>.';
 $('warning').hidden=false;
 $('tryAgain').onclick=()=>{
  if(playerSource?.destroy)playerSource.destroy();playerSource=null;v.removeAttribute('src');v.load();pendingRetry=0;
  $('warning').hidden=true;newFrame=frameNo;pendingPlay=true;loadFeature()
 }
}
// Warm only the small bootstrap files on a normal network. No player runs offscreen.
const connection=navigator.connection;
const limited=connection?.saveData||['slow-2g','2g'].includes(connection?.effectiveType);
const initialLevel=!limited&&connection?.effectiveType!=='3g'&&innerWidth>=1180&&(connection?.downlink??8)>=6?1:0;
let warmed=false,hlsModule;
function loadModule(){
 if(window.Hls)return Promise.resolve();
 if(!hlsModule)hlsModule=new Promise((resolve,reject)=>{
  const s=document.createElement('script');s.src='lib/hls.min.js';s.onload=resolve;
  s.onerror=()=>{s.remove();hlsModule=null;reject(new Error('Cannot load HLS'))};document.head.append(s)
 });
 return hlsModule
}
function nativeStream(){
 return v.canPlayType('application/vnd.apple.mpegurl') && (!window.MediaSource||/Apple/i.test(navigator.vendor))
}
function prime(){
 if(warmed||offline||limited||playerSource||document.hidden||nativeStream()||!window.MediaSource)return;
 warmed=true;
 const dir='stream/'+(initialLevel?'1080/':'720/');
 loadModule().catch(()=>{});
 for(const path of [masterPlaylist,dir+'index.m3u8',dir+'init.mp4',dir+'r000.m4s']){
  fetch(path,{priority:'low'}).then(r=>r.ok&&r.arrayBuffer()).catch(()=>{})
 }
}
for(const button of [$('watch'),$('indexB'),document.querySelector('nav a[href="#flight"]')].filter(Boolean)){
 button.addEventListener('pointerenter',prime,{once:true});button.addEventListener('focus',prime,{once:true})
}
// The scripts are deferred. Do not wait for the film reel to finish loading
// before requesting the player and its first fragment in parallel.
if(/^#(?:flight|watch)(?:\/|$)/.test(location.hash))prime();
else setTimeout(()=>{if(inFilm())prime()},160);
function loadFeature(){
 if(playerSource)return;
 $('warning').hidden=true;
 if(offline){
  v.src='../../Sea%20of%20No%20Light%20-%20International.mp4';playerSource='local';showQuality([]);return;
 }
 const hlsURL=masterPlaylist;
 function initNative(){
  playerSource='native';showQuality(streams.map(height=>({height})));
  nativeQuality();
 }
 if(nativeStream()){
  initNative();return;
 }
 playerSource='loading';
 const init=()=>{
  if(!window.Hls||!Hls.isSupported()){
   if(v.canPlayType('application/vnd.apple.mpegurl'))initNative();
   else reportPlayer();
   return;
  }
  videoOrigin=2/FPS;
  const h=playerSource=new Hls({startLevel:requestedHeight?streams.indexOf(requestedHeight):initialLevel,testBandwidth:false,startPosition:0,capLevelToPlayerSize:!requestedHeight,backBufferLength:12,maxBufferLength:16,maxMaxBufferLength:28,maxBufferSize:32000000,enableWorker:true,abrEwmaDefaultEstimate:7200000});
  h.on(Hls.Events.MANIFEST_PARSED,(_,payload)=>{
   const wanted=requestedHeight;
   showQuality(payload.levels);
   if(wanted&&!requestedHeight){h.startLevel=0;h.capLevelToPlayerSize=true;note('4K is unavailable on this device. Using Auto.')}
   if(requestedHeight){
    const level=h.levels.findIndex(l=>l.height===requestedHeight);
    h.capLevelToPlayerSize=false;h.startLevel=level;h.loadLevel=level;
   }
   if(pendingPlay)playActual()
  });
  h.on(Hls.Events.LEVEL_SWITCHED,(_,event)=>{
   refreshAuto();
   // A recoverable network failure can return the player to adaptive mode.
   if(h===playerSource&&requestedHeight&&h.autoLevelEnabled&&h.levels[event.level]?.height!==requestedHeight){
    selectQuality(0);note('Playback switched to Auto to keep the film running.');
   }
  });
  h.on(Hls.Events.ERROR,(_,d)=>{
   if(playerSource!==h)return;
   if(requestedHeight===2160&&d.response?.code===404&&fallBackFromUHD())return;
   if(!d.fatal)return;
   if(fallBackFromUHD())return;
   if(pendingRetry++<2){
    if(d.type===Hls.ErrorTypes.MEDIA_ERROR)h.recoverMediaError();
    else h.startLoad(Math.max(frameNo,newFrame,0)/FPS);
   }else reportPlayer();
  });
  h.attachMedia(v);h.loadSource(hlsURL);
 };
 if(window.Hls)init();else loadModule().then(init).catch(reportPlayer)
}

function activatePending(){
 if(newFrame>=0 && v.readyState>=1){
  const n=newFrame;newFrame=-1;go(n);
  if(pendingPlay)playActual();
 }
}
function go(n){
 dismissEnd();
 n=clamp(Math.round(n),0,END);
 updateFrame(n);
 if(v.readyState<1){newFrame=n;return}
 if(!v.seeking&&Math.abs(v.currentTime-sampleTime(n))<.002)return;
 v.currentTime=sampleTime(n);
}
function updateTools(){
 const off=v.paused||v.ended;
 $('centre').hidden=dataMode||!off||!$('loading').hidden;icon('playB',off?'play':'pause');label('playB',off?'Play':'Pause');
 icon('volume',v.muted||!v.volume?'mute':'audio');label('volume',v.muted?'Unmute':'Mute');
 showTransport()
}
function startScreen(at=0,instruments=false,play=true,historyMode='push'){
 dismissEnd();
 if(current!=='theatre'){
  if(current==='making')resumeStory=scrollY;
  returnTo=current==='studies'?'#studies/'+(studyNo+1):current==='making'?'#making':'#film';
  wasSound=audible;ambience(false);
 }
 flip('theatre');scrollTo(0,0);$('warning').hidden=true;
 if(historyMode==='push')setLocation((instruments?'#flight/':'#watch/')+at,current===document.body.dataset.view&&location.hash.match(/^#(?:flight|watch)/));
 pendingPlay=play;newFrame=at;
 switchData(instruments,false);updateFrame(at);
 if(!play)v.pause();
 if(!playerSource)loadFeature();
 if(requestedHeight===2160)avoidLongStartup();
 if(v.readyState>=1)activatePending();
 else if(play){v.play().catch(()=>{})}
 $('loading').hidden=v.readyState>=2;
 updateTools();
}
function leaveScreen(){
 dismissEnd();clearTimeout(firstFrameTimer);
 v.pause();pendingPlay=false;newFrame=-1;
 if(document.fullscreenElement)document.exitFullscreen().catch(()=>{});
 if(wasSound&&location.hash==='#film')ambience(true);
 wasSound=false;clearTimeout(resetWait);
}
function leave(){setLocation(returnTo,true);route()}
function switchData(on,routeIt=true){
 dataMode=on;mark($('telemetry'),on);$('flightPanel').hidden=!on;
 ready(hall,'with-data',on);updateTools();lastSection='';
 if(routeIt)setLocation((on?'#flight/':'#watch/')+frameNo,true);
 if(on)drawStats(frameNo);
}
function step(d){pendingPlay=false;v.pause();go(frameNo+d);showTransport()}
function fullscreen(){
 if(document.fullscreenElement)document.exitFullscreen().catch(()=>{});
 else if(hall.requestFullscreen)hall.requestFullscreen().catch(()=>note('Fullscreen is unavailable in this browser.'));
 else if(v.webkitEnterFullscreen)v.webkitEnterFullscreen()
}
later('watch',()=>startScreen());later('back',leave);
later('telemetry',()=>switchData(!dataMode));later('closeFlight',()=>switchData(false));
later('playB',toggle);later('centre',toggle);later('volume',()=>v.muted=!v.muted);
later('fullscreen',fullscreen);later('stepBack',()=>step(-1));later('stepNext',()=>step(1));
v.addEventListener('click',()=>{if($('screen').classList.contains('inactive')&&matchMedia('(pointer:coarse)').matches)showTransport();else toggle()});
v.addEventListener('dblclick',fullscreen);
$('screen').addEventListener('pointermove',showTransport);
v.addEventListener('loadedmetadata',activatePending);
v.addEventListener('canplay',()=>{$('loading').hidden=true;activatePending();if(pendingPlay&&v.paused&&!v.ended)playActual();updateTools()});
v.addEventListener('waiting',()=>{clearTimeout(resetWait);avoidLongStartup();resetWait=setTimeout(()=>{if(!v.paused&&v.readyState<3)$('loading').hidden=false},700)});
v.addEventListener('error',()=>{if(playerSource==='local'||(playerSource==='native'&&!fallBackFromUHD()))reportPlayer()});
v.addEventListener('volumechange',updateTools);
v.addEventListener('play',()=>{pendingPlay=false;updateTools()});
v.addEventListener('playing',()=>{dismissEnd();clearTimeout(firstFrameTimer);$('loading').hidden=true;recovering=false;pendingRetry=0;updateTools();refreshAuto()});
v.addEventListener('pause',updateTools);v.addEventListener('ended',finishFilm);
function bookmark(){
 if(current==='theatre'&&dataMode&&v.paused&&!busySeek&&!v.seeking&&newFrame<0)setLocation('#flight/'+frameNo,true)
}
v.addEventListener('seeked',()=>{if(!busySeek)updateFrame(clockFrame(v.currentTime));bookmark()});
v.addEventListener('pause',bookmark);
v.addEventListener('timeupdate',()=>{if(!frameObserver&&!busySeek&&!v.seeking)updateFrame(clockFrame(v.currentTime))});
if(v.requestVideoFrameCallback){
 frameObserver=true;
 const follow=(_,m)=>{if(!busySeek&&!v.seeking&&!v.paused)updateFrame(Math.round((m.mediaTime-videoOrigin)*FPS));v.requestVideoFrameCallback(follow)};
 v.requestVideoFrameCallback(follow);
}
const seek=$('seek');
seek.addEventListener('pointerdown',()=>{busySeek=true;resumeAfterDrag=!v.paused;v.pause()});
seek.addEventListener('input',()=>{const n=Number(seek.value);if(busySeek)updateFrame(n);else go(n)});
function finishSeek(){
 if(!busySeek)return;const n=Number(seek.value);busySeek=false;go(n);if(resumeAfterDrag)playActual();resumeAfterDrag=false
}
seek.addEventListener('change',finishSeek);seek.addEventListener('pointercancel',finishSeek);seek.addEventListener('pointerup',finishSeek);
function seekPreview(e){
 const p=clamp((e.clientX-seek.getBoundingClientRect().left)/seek.clientWidth,0,1);
 const h=$('hoverstamp'),n=Math.round(p*END),idx=positionOf(F.shots,n,r=>r[1]);
 h.hidden=false;
 const gap=(h.offsetWidth/2+4)/seek.clientWidth;
 h.style.left=clamp(p,gap,1-gap)*100+'%';
 if(h.dataset.shot!==String(idx)){
  h.dataset.shot=idx;$('hoverStill').src='stills/shot-'+pad(idx)+'.webp';
  $('hoverTitle').textContent=F.shots[idx][0]
 }
 $('hoverClock').textContent=precise(n)
}
seek.addEventListener('pointermove',seekPreview);
seek.addEventListener('pointerdown',seekPreview);
for(const name of ['pointerleave','pointerup','pointercancel'])seek.addEventListener(name,()=>$('hoverstamp').hidden=true);
F.chapters.slice(1).forEach(c=>{const i=document.createElement('i');i.style.left=c[1]*100/END+'%';$('ticks').append(i)});
function updateFrame(n){
 frameNo=clamp(n,0,END);
 if(!busySeek)seek.value=frameNo;
 seek.style.setProperty('--done',frameNo*100/END+'%');
 const idx=positionOf(F.shots,frameNo,r=>r[1]);
 if(shotIdx!==idx||!$('shot').textContent){shotIdx=idx;$('shot').textContent=F.shots[idx][0]}
 if(lastTick!==Math.floor(frameNo/24)||!seek.hasAttribute('aria-valuetext')){
  lastTick=Math.floor(frameNo/24);$('elapsed').textContent=stamp(frameNo);seek.setAttribute('aria-valuetext',stamp(frameNo)+' of 05:56')
 }
 if(dataMode)drawStats(frameNo)
}
const sector=$('sector'),evs=$('eventList'),compare=$('studySelect');
const fmt=(val,n=2)=>Number.isFinite(val)?val.toLocaleString('en-US',{minimumFractionDigits:n,maximumFractionDigits:n}):'—';
const dash=(name,clk,sign)=>{const key=document.createElement('span'),val=document.createElement('output');key.textContent=name;val.textContent=clk+' '+sign;$('hudClock').replaceChildren(key,val)};
const seconds=(s)=>fmt(s,2);
sector.add(new Option('Title sequence','0'));
sector.disabled=true;
$('explain').textContent='Loading the flight record…';
function attachRecord(){
 F.sections=window.Flight.sections;
 F.sections.forEach(s=>sector.add(new Option(s.title,String(s.first))));
 sector.add(new Option('End titles','7173'));sector.disabled=false;
 if(current==='theatre'&&dataMode)drawStats(frameNo);
 if(current==='making'&&window.mountMaking)window.mountMaking(location.hash.split('/')[1]);
}
function retryRecord(){
 const retry=document.createElement('button');
 retry.type='button';retry.className='textlink';retry.textContent='Reload flight record';
 retry.onclick=()=>{
  const file=document.createElement('script');file.src=$('records').src;
  file.onload=attachRecord;file.onerror=retryRecord;
  $('explain').textContent='Loading the flight record…';document.head.append(file)
 };
 $('explain').replaceChildren(retry)
}
$('records').addEventListener('load',attachRecord);
$('records').addEventListener('error',retryRecord);
document.addEventListener('DOMContentLoaded',()=>{
 if(current==='making'&&window.mountMaking&&F.sections)window.mountMaking(location.hash.split('/')[1])
},{once:true});
F.moments.forEach(([n,t])=>evs.add(new Option(stamp(n)+'   '+t,String(n))));
sector.onchange=()=>{v.pause();go(Number(sector.value))};
evs.onchange=()=>{if(evs.value){v.pause();go(Number(evs.value));evs.selectedIndex=0}};
let graphs=[];
function graph(series,n,field){
 const [name,unit,digits]=field;
 const ys=series.rows.map(r=>r[n+1]),values=ys.filter(Number.isFinite);
 const lo=Math.min(...values),hi=Math.max(...values),sz=ys.length;
 const points=ys.map((y,i)=>Number.isFinite(y)?[5+i*136/(sz-1),hi===lo?21:37-(y-lo)*32/(hi-lo)]:null);
 const d=points.map((p,i)=>!p?'':(i&&points[i-1]?'L':'M')+p.map(a=>a.toFixed(2)).join(',')).join('');
 const block=document.createElement('div');block.className='stat';
 block.innerHTML='<span></span><svg viewBox="0 0 146 42" preserveAspectRatio="none" aria-hidden="true"><path/><circle r="2.4"/></svg><output><b></b> <small></small></output>';
 block.querySelector('span').textContent=name;
 const line=block.querySelector('svg');
 const chart=document.createElement('div');chart.className='trend';line.replaceWith(chart);chart.append(line);
 const scrub=document.createElement('input');scrub.type='range';scrub.min=0;scrub.max=sz-1;scrub.step=1;
 scrub.setAttribute('aria-label','Seek in '+name+' chart');scrub.title='Drag to inspect '+name.toLowerCase();
 chart.append(scrub);
 scrub.onpointerdown=()=>{pendingPlay=false;v.pause()};
 scrub.oninput=()=>{pendingPlay=false;v.pause();go(series.first+Number(scrub.value))};
 chart.onpointermove=e=>{
  const bounds=chart.getBoundingClientRect(),p=clamp((e.clientX-bounds.left)/bounds.width,0,1);
  const k=Math.round(p*(sz-1));chart.dataset.value=precise(series.first+k)+'  ·  '+fmt(ys[k],digits)+' '+unit;
  chart.style.setProperty('--guide',p*100+'%')
 };
 block.querySelector('path').setAttribute('d',d);
 const dot=block.querySelector('circle'),amount=block.querySelector('b');
 block.querySelector('small').textContent=unit;
 $('gauges').append(block);
 const update=i=>{
  const val=fmt(ys[i],digits);amount.textContent=val;
  scrub.value=i;scrub.setAttribute('aria-valuetext',precise(series.first+i)+'  '+val+' '+unit);
  const p=points[i];dot.style.display=p?'':'none';if(p){dot.setAttribute('cx',p[0]);dot.setAttribute('cy',p[1])}
 };
 return update
}
function drawStats(n){
 $('frameTime').textContent=precise(n);
 if(!F.sections)return;
 const titles=n<288||n>=7173;
 const s=titles?null:F.sections[positionOf(F.sections,n,r=>r.first)],key=titles?(n<288?'start':'end'):s.key;
 if(key!==lastSection){
  const link=$('toFlyby');link.hidden=!['jupiter','uranus'].includes(key);if(!link.hidden)link.href='#making/'+key;
  $('gauges').replaceChildren();
  sector.value=String(s?s.first:n<288?0:7173);
  if(s){
   $('explain').textContent=s.note;
   graphs=s.fields.map((fld,i)=>graph(s,i,fld))
  }else $('explain').textContent=n<288?'The flight record starts as the signal reaches Jinchang, twelve seconds into the film. Choose a segment to go there.':'The final light has reached the camera. Revisit a flight segment to inspect its data.';
  lastSection=key
 }
 if(!s){dash('Film frame',String(n),'');return}
 const i=n-s.first;dash(s.clock[0],seconds(s.rows[i][0]),s.clock[1]);graphs.forEach(g=>g(i));
}
const srcPair=(i,side)=>'stills/pair-'+pad(i)+'-'+side+'.webp';
F.studies.forEach((s,i)=>{
 compare.add(new Option(pad(i+1)+'   '+s.title,String(i)));
 const b=document.createElement('button');b.type='button';b.title=s.title;b.setAttribute('aria-label',s.title);
 b.innerHTML='<img alt="" loading="lazy" src="'+srcPair(i,'b')+'"><span>'+pad(i+1)+'</span>';
 b.onclick=()=>study(i);$('studyThumbs').append(b)
});
function reveal(){
 const pct=Number($('reveal').value)/10;$('pair').style.setProperty('--frac',pct+'%');$('reveal').setAttribute('aria-valuetext',Math.round(pct)+' percent earlier frame')
}
function study(i,nav=true){
 studyNo=(i+F.studies.length)%F.studies.length;
 const s=F.studies[studyNo];
 if(nav)setLocation('#studies/'+(studyNo+1),true);
 const old=$('before'),now=$('after');
 old.src=srcPair(studyNo,'a');now.src=srcPair(studyNo,'b');
 old.alt=s.title+' at '+precise(s.a);now.alt=s.title+' at '+precise(s.b);
 $('studyTitle').textContent=s.title;$('studyText').textContent=s.note;
 $('studyNumber').textContent='Study '+pad(studyNo+1)+' / '+F.studies.length;
 document.querySelector('.frame.a').textContent=precise(s.a);document.querySelector('.frame.b').textContent=precise(s.b);
 $('crop').textContent=s.crop[2]+' × '+s.crop[3]+' source pixels   /   '+(s.b-s.a)+' frames apart';
 compare.value=String(studyNo);$('reveal').value=500;reveal();
 const bar=$('studyThumbs');
 Array.from(bar.children).forEach((b,j)=>mark(b,j===studyNo));
 const b=bar.children[studyNo];
 bar.scrollTo({left:b.offsetLeft-bar.offsetLeft-(bar.clientWidth-b.clientWidth)/2,behavior:md.matches?'instant':'smooth'});
}
$('reveal').oninput=reveal;compare.onchange=()=>study(Number(compare.value));
later('prevStudy',()=>study(studyNo-1));later('nextStudy',()=>study(studyNo+1));
later('copyFrame',async()=>{
 v.pause();bookmark();
 const link='https://wwwkkx.github.io/sea-of-no-light/#flight/'+frameNo;
 try{await navigator.clipboard.writeText(link);note('Link copied for '+precise(frameNo))}
 catch{note(link)}
});
for(const [cls,side] of [['.frame.a','a'],['.frame.b','b']]){
 document.querySelector(cls).onclick=()=>startScreen(F.studies[studyNo][side],true,false)
}
later('studyPlay',()=>startScreen(F.studies[studyNo].a,true,false));
const previewPlayer=$('previewPlayer');
let trailerTimeout,previewRestore=false;
function revealPreviewControls(){
 clearTimeout(trailerTimeout);
 $('trailer').classList.remove('quiet');
 if(!previewPlayer.paused)trailerTimeout=setTimeout(()=>{
  if(!previewPlayer.paused)$('trailer').classList.add('quiet')
 },2500);
}
function exitPreview(){
 previewPlayer.pause();clearTimeout(trailerTimeout);
 if(document.fullscreenElement)document.exitFullscreen().catch(()=>{});
 if(previewRestore&&location.hash==='#film')ambience(true);
 previewRestore=false;
}
function showPreview(){
 if(current!=='trailer'){previewRestore=audible;ambience(false)}
 flip('trailer');scrollTo(0,0);$('previewEnd').hidden=true;
 if(!previewPlayer.getAttribute('src'))previewPlayer.src='reels/trailer.mp4';
 else previewPlayer.currentTime=0;
 previewPlayer.controls=true;
 previewPlayer.play().catch(()=>revealPreviewControls());revealPreviewControls();
}
previewPlayer.addEventListener('ended',()=>{
 previewPlayer.controls=false;$('previewEnd').hidden=false;revealPreviewControls();
});
previewPlayer.addEventListener('play',revealPreviewControls);
previewPlayer.addEventListener('pause',revealPreviewControls);
$('trailer').addEventListener('pointermove',revealPreviewControls);
$('trailer').addEventListener('pointerdown',revealPreviewControls);
previewPlayer.addEventListener('error',()=>note('The trailer could not load. You can still play the full film.'));
later('playTrailer',()=>{setLocation('#trailer');showPreview()});
later('teaserReplay',showPreview);
later('closeTrailer',()=>{setLocation('#film',true);route()});
for(const id of ['teaserPlay','afterTeaser'])later(id,()=>{
 exitPreview();setLocation('#watch/0',true);startScreen(0,false,true,'skip')
});
function dismissEnd(){
 $('endcard').hidden=true;
}
function finishFilm(){
 pendingPlay=false;updateFrame(END);updateTools();
 if(!dataMode && current==='theatre'){
  $('endcard').hidden=false;
  $('screen').classList.remove('inactive');
 }
}
later('endClose',leave);
later('restartFilm',()=>{dismissEnd();startScreen(0)});
later('watch4',()=>{
 recovering=false;
 if(!playerSource)requestedHeight=2160;
 else if(playerSource!=='local')selectQuality(2160);
 startScreen();setLocation('#watch/0/2160',true)
});

function route(){
 const hash=location.hash||'#film';activeHash=hash;
 const [key,entry]=hash.slice(1).split('/');
 if(dialog.open)dialog.close();
 if(current==='trailer'&&key!=='trailer')exitPreview();
 if(key==='trailer'){
  if(current==='theatre')leaveScreen();
  showPreview();return
 }
 if(key==='flight'||key==='watch'){
  const at=/^\d+$/.test(entry||'')?clamp(+entry,0,END):key==='flight'?1440:0;
  const force4k=key==='watch'&&hash.split('/')[2]==='2160';
  if(force4k&&requestedHeight!==2160)selectQuality(2160);
  startScreen(at,key==='flight',key==='watch','skip');return;
 }
 if(current==='theatre')leaveScreen();
 const nxt=['film','making','studies'].includes(key)?key:'film';
 flip(nxt);
 if(nxt==='studies')study(/^\d+$/.test(entry||'')?clamp(+entry-1,0,F.studies.length-1):0,false);
 if(nxt==='making'&&F.sections&&window.mountMaking)window.mountMaking(entry);
 if(nxt==='film'){
  if(active<0)chooseReel(0,motion&&!limited);
  if(audible)ambience(true)
 }else{a.pause();if(reel)reel.pause()}
 if(nxt==='making'&&['jupiter','uranus'].includes(entry))document.querySelector('.lab').scrollIntoView({block:'start'});
 else if(nxt==='making'&&resumeStory!==null)scrollTo(0,resumeStory);
 else scrollTo(0,0);
 resumeStory=null;
}
window.addEventListener('hashchange',route);
document.addEventListener('click',e=>{
 const link=e.target.closest('a[href^="#"]');if(!link)return;
 e.preventDefault();setLocation(link.hash);route()
});
document.addEventListener('keydown',e=>{
 if(dialog.open||e.ctrlKey||e.altKey||e.metaKey)return;
 if(e.key==='Escape'){
  if(document.body.classList.contains('menu-open'))menu(false);
  else if(current==='theatre'&&!document.fullscreenElement)leave();
  else if(current!=='theatre'&&current!=='film'){setLocation('#film');route()}
  return
 }
 if(e.target.closest('input,select,textarea,[contenteditable]'))return;
 if(current==='theatre'){
  if(!$('endcard').hidden)return;
  if(e.key===' '&&e.target.tagName!=='BUTTON'){e.preventDefault();toggle()}
  else if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();go(frameNo+(e.key==='ArrowRight'?120:-120))}
  else if(e.key===','||e.key==='.'){step(e.key===','?-1:1)}
  else if(e.key==='m')v.muted=!v.muted;
  else if(e.key==='f')switchData(!dataMode);
  else if(e.key==='c')drawer()
 }else if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
  const off=e.key==='ArrowLeft'?-1:1;
  if(current==='film')chooseReel(active+off);
  if(current==='studies')study(studyNo+off)
 }
});
document.addEventListener('pointerdown',e=>{if(e.target.closest('button'))e.target.closest('button').blur()});
document.addEventListener('click',e=>{if(e.detail&&e.target.closest('button'))e.target.closest('button').blur()});
window.addEventListener('pageshow',()=>{if(current==='film')displayMotion()});
document.removeEventListener('click',queueStart);
route();
const queued=$(document.body.dataset.queued);
if(queued&&current==='film'){queued.removeAttribute('aria-busy');queued.click()}
delete document.body.dataset.queued;
