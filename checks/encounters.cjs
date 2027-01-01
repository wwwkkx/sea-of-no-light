#!/usr/bin/env node
// Recalculate each filmed flyby sample and compare with the exported record.
'use strict';
const assert = require('node:assert/strict');
const path = require('node:path');
const fs = require('node:fs');
const root = path.resolve(__dirname, '..');
globalThis.window = globalThis;
require('../docs/data/flight.js');
require('../docs/data/encounters.js');
require('../docs/orbits.js');
const csFile=path.join(root,'engine/Assets/Solar/Deep/AssistData.cs');
let count=0;
for (const [key,p] of Object.entries(Encounters)) {
  const arc=Flight.sections.find(s=>s.key===key);
  assert.ok(arc);
  {
    const raw=fs.readFileSync(csFile,'utf8').split(p.name+' = new Flyby(')[1].split('));')[0];
    const coeff=raw.replaceAll('D3','').match(/-?\d+(?:\.\d+)?/g).map(Number);
    assert.deepEqual(coeff,[p.day,p.radius,p.mu,p.a,p.e,...p.radial,...p.forward,...p.sun,...p.pole,...p.planet]);
  }
  const exact=Orbits.encounter(p), ledger=[0,0,0,0];
  assert.ok(Math.abs(Orbits.state(p,0).alt-exact.closest)<1e-6);
  for (let i=0;i<arc.rows.length;i++) {
    const [t,...r]=arc.rows[i];
    const s=Orbits.state(p,t), values=[s.alt,s.speed,s.solarSpeed,s.g];
    values.forEach((v,k)=>{ledger[k]=Math.max(ledger[k],Math.abs(v-r[k]))});
    const energy=.5*s.speed**2-p.mu/s.r, angularMomentum=Math.abs(s.x*s.vy-s.y*s.vx);
    assert.ok(Math.abs(energy-exact.excess**2/2)<1e-8);
    assert.ok(Math.abs(angularMomentum/Math.sqrt(p.mu*p.a*(p.e*p.e-1))-1)<1e-11);
    count++;
  }
  const plan=Flight.sections.find(s=>s.key==='plan'||s.title==='Mission planning');
  const expected=plan.rows[0][key==='jupiter'?3:4];
  assert.ok(Math.abs(exact.delta-expected)<1e-6);
  for (const t of [p.span/4,p.span/2,p.span]) {
    const a=Orbits.state(p,-t), b=Orbits.state(p,t);
    assert.ok(Math.abs(a.speed-b.speed)<1e-10&&Math.abs(a.alt-b.alt)<1e-9);
    assert.ok(b.solarSpeed>a.solarSpeed);
  }
  // The production export stores times and measurements with six decimal places.
  [1e-5,1e-6,1e-6,1e-6].forEach((epsilon,k)=>assert.ok(ledger[k]<=epsilon,p.name+' field '+k+' outside tolerance'));
  console.log(p.name,arc.rows.length+' film samples. Maximum absolute differences (km, km/s, km/s, m/s²)',ledger);
  console.log('Deflection',exact.bend.toFixed(4),'deg. Heliocentric speed gain',exact.delta.toFixed(6),'km/s.');
}
assert.equal(count,974);
console.log('Verified',count,'samples.');

