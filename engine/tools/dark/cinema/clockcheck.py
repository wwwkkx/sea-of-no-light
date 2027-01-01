"""Compare the mission's exported clocks with the 24 fps edit, at frame centres."""
from pathlib import Path
import argparse, csv, math, statistics, sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from feature import PLAN, END, SCORE, FPS, CARD, shot
from take import write, sha

def rate(i,s):
    seconds=s.count/FPS
    if i<17:return PLAN[i][5]
    if i==17:return 3.52/seconds
    if i==22:return .86/seconds
    if i==23:return 1.78/seconds
    if i==25:
        beta=.56*180000/299792.458
        return (15.2727281106-8.0629692818)*math.sqrt(1-beta**2)/(.56*seconds)
    return 1.

def check(recordings):
    rows=[]
    hashes={}
    for key in ['launch','passage']:
        path=recordings/(key+'.csv')
        hashes[key]=sha(path)
        with path.open(encoding='utf-8-sig') as f:
            data=csv.reader(f)
            header=next(data)
            assert header[0]=='frame' and header[2]==('flight_s' if key=='launch' else 'clock')
            rows.extend(list(data))
    assert [int(r[0]) for r in rows]==list(range(END))
    stats=[]
    for i in range(len(PLAN)):
        s=shot(i)
        dt=rate(i,s)
        assert 0<dt<=1
        block=rows[s.offset:s.offset+s.count]
        if i>=17:assert all(int(r[1])==i+1 for r in block)
        # Last five clocks are reception *hours* for the observer at r=88 M.
        # Other units are seconds of flight, encounter or traveller proper time.
        stamps=[float(r[2])*(3600 if i>=28 else 1) for r in block]
        assert all(b>a for a,b in zip(stamps,stamps[1:])),s.name
        epoch=statistics.fmean(v-dt*(k+.5)/FPS for k,v in enumerate(stamps))
        if i<17:assert abs(epoch-PLAN[i][4])<.000002,(s.name,epoch)
        worst=max(abs(v-epoch-dt*(k+.5)/FPS) for k,v in enumerate(stamps))
        # Camera transforms and the U-coordinate of the Kerr LUT are float32.
        # Their quantisation is under one twentieth of a frame, with no drift.
        assert worst<.00172,(s.name,worst)
        if i<17 and i:
            assert stats[-1]['epochSeconds']+stats[-1]['frames']*stats[-1]['rate']/FPS<=epoch+.00001
        if i>=29:
            assert stats[-1]['epochSeconds']+stats[-1]['frames']/FPS<epoch
        clock='flight' if i<17 else 'encounter' if i<24 else 'proper' if i<27 else 'camera' if i==27 else 'reception'
        stats.append(dict(shot=s.name,first=s.offset,frames=s.count,epochSeconds=round(epoch,9),
                          clock=clock,rate=dt,maxResidualSeconds=round(worst,9)))
    assert sum(s['frames'] for s in stats)==END
    assert stats[13]['rate']==.5 and stats[19]['frames']==583
    assert sum(s['frames'] for s in stats[30:])==30*FPS==END-SCORE
    return dict(fps=FPS,titleFrames=CARD,clean=[SCORE,END],sources=hashes,shots=stats)

if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('recordings',type=Path)
    ap.add_argument('report',type=Path)
    x=ap.parse_args()
    result=check(x.recordings)
    write(x.report,result)
    print('Verified',len(result['shots']),'shots and',END,'clock samples.')
