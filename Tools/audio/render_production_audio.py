"""Render project-authored editable note events and procedural Foley to PCM WAV.
No external recordings are sampled by the instruments. Existing project Foley is
read-only input, level-limited in new candidate files, and keeps source hashes.
"""
from pathlib import Path
import argparse,hashlib,json,math,wave
import numpy as np
RATE=48000

def load(p):return json.loads(p.read_text('utf-8-sig'))
def seed(text):return int.from_bytes(hashlib.sha256(text.encode()).digest()[:8],'little')
def read_wave(path):
 with wave.open(str(path),'rb') as w:
  assert w.getframerate()==RATE and w.getsampwidth()==2
  return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,w.getnchannels()).astype(np.float64)/32768

def tone(event,bpm,identifier):
 duration=event['beats']*60/bpm;n=max(8,round(duration*RATE));t=np.arange(n)/RATE
 f=440*2**((event['midi']-69)/12);kind=event['instrument'];rng=np.random.default_rng(seed(identifier))
 if kind=='pluck':
  x=sum(a*np.sin(2*np.pi*f*r*t) for r,a in [(1,1),(2,.24),(3,.09),(5,.025)])
  x*=np.exp(-t/(duration*.42));attack=.004;release=min(.08,duration*.2)
 elif kind=='bell':
  x=sum(a*np.sin(2*np.pi*f*r*t)*np.exp(-t/(duration*d)) for r,a,d in [(1,1,.65),(2.01,.22,.35),(3.9,.07,.18)])
  attack=.006;release=min(.12,duration*.2)
 elif kind=='bass':
  x=np.sin(2*np.pi*f*t)+.1*np.sin(2*np.pi*f*2*t);x*=np.exp(-t/(duration*.7));attack=.015;release=min(.15,duration*.3)
 elif kind=='wood':
  x=np.sin(2*np.pi*f*t)*np.exp(-t/.025)+.22*rng.normal(size=n)*np.exp(-t/.008);attack=.002;release=min(.02,duration*.2)
 elif kind=='pulse':
  x=np.sin(2*np.pi*f*t)+.16*np.sin(2*np.pi*f*3*t);x*=np.exp(-t/(duration*.4));attack=.008;release=min(.08,duration*.25)
 elif kind=='air':
  x=np.sin(2*np.pi*f*t+.012*np.sin(2*np.pi*4*t))+.08*np.sin(2*np.pi*f*2*t)
  x+=np.convolve(rng.normal(size=n),np.ones(12)/12,mode='same')*.025;attack=min(.12,duration*.25);release=min(.2,duration*.35)
 else:
  x=np.sin(2*np.pi*f*t+.003*np.sin(2*np.pi*.3*t))+.09*np.sin(2*np.pi*f*3*t)
  attack=min(.4,duration*.22);release=min(.7,duration*.3)
 envelope=np.minimum(1,t/max(attack,1/RATE))*np.minimum(1,(duration-t)/max(release,1/RATE))
 x=x*envelope*event['gain']
 angle=(event.get('pan',0)+1)*np.pi/4
 return np.column_stack((x*np.cos(angle),x*np.sin(angle)))

def mix_wrap(output,part,start):
 start%=len(output);first=min(len(part),len(output)-start);output[start:start+first]+=part[:first]
 if first<len(part):output[:len(part)-first]+=part[first:]

def periodic_noise(seconds,kind):
 n=round(seconds*RATE);rng=np.random.default_rng(seed('ambience-'+kind));freq=np.fft.rfftfreq(n,1/RATE)
 profile=1/np.maximum(freq,25)**(.75 if kind=='room' else .3);profile*=np.exp(-(freq/(1500 if kind=='room' else 6000))**2);profile[0]=0
 channels=[]
 for ch in range(2):
  spectrum=profile*np.exp(1j*rng.uniform(0,2*np.pi,len(freq)));x=np.fft.irfft(spectrum,n);x=x/(np.std(x) or 1)*(.004 if kind=='room' else .02 if kind=='rain' else .009);channels.append(x)
 return np.column_stack(channels)

def hit(seconds,frequency,decay,level,key):
 t=np.arange(round(seconds*RATE))/RATE;rng=np.random.default_rng(seed(key));x=(np.sin(2*np.pi*frequency*t)+.22*np.sin(2*np.pi*frequency*2.61*t))*np.exp(-t/decay)
 x+=.12*np.convolve(rng.normal(size=len(t)),np.ones(8)/8,mode='same')*np.exp(-t/.012)
 return (x*level*np.minimum(1,t/.002))[:,None]

def write(path,samples,limit):
 samples=samples.copy();samples-=samples.mean(axis=0,keepdims=True)
 peak=float(np.max(abs(samples)))
 if peak>limit:samples*=limit/peak
 pcm=np.rint(samples*32767).astype('<i2')
 with wave.open(str(path),'wb') as w:w.setnchannels(samples.shape[1]);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(pcm.tobytes())
 measured=pcm.astype(float)/32768
 return {'sampleRate':RATE,'channels':samples.shape[1],'frames':len(samples),'durationSeconds':len(samples)/RATE,
  'peakDbfs':float(20*np.log10(max(np.max(abs(measured)),1e-12))),'rmsDbfs':float(20*np.log10(max(np.sqrt(np.mean(measured**2)),1e-12))),
  'clippedSamples':int(np.sum(abs(pcm.astype(np.int32))>=32767)),
  'loopBoundaryDifference':float(np.max(abs(measured[0]-measured[-1]))),'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}

def main():
 ap=argparse.ArgumentParser();ap.add_argument('--score',type=Path,default=Path(__file__).with_name('production-score.json'));ap.add_argument('--output',type=Path,required=True);ap.add_argument('--project-foley',type=Path,required=True);args=ap.parse_args();args.output.mkdir(parents=True,exist_ok=True);score=load(args.score);rows=[]
 for track in score['tracks']:
  beats=track['bars']*track['beatsPerBar'];n=round(beats*60/track['bpm']*RATE);samples=np.zeros((n,2),np.float64)
  for index,event in enumerate(track['events']):mix_wrap(samples,tone(event,track['bpm'],track['id']+':'+str(index)),round(event['at']*60/track['bpm']*RATE))
  name=track['id'].replace('.','-')+'.wav';measurement=write(args.output/name,samples,.18)
  rows.append({'id':track['id'],'file':name,'kind':'music','loop':True,'title':track['title'],'scoreId':track['id'],'source':'project-authored editable score and deterministic synthesis','measurement':measurement,'exists':True,'bound':False,'playedInUnity':False,'listened':False})
  print('Rendered',track['id'],round(measurement['durationSeconds'],2),flush=True)
 # The previously authored project Foley is kept unchanged at its original location.
 reuse={'cup-set':'cup-set.wav','drawer':'drawer.wav','paper':'paper-rustle.wav','pour-water':'pour-water.wav','knock':'wood-knock.wav','pencil':'pencil.wav'}
 for id,filename in reuse.items():
  source=args.project_foley/filename;samples=read_wave(source);name='sfx-'+id+'.wav';measurement=write(args.output/name,samples,.12)
  rows.append({'id':'sfx.'+id,'file':name,'kind':'sfx','loop':False,'source':str(source),'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'processing':'DC removal and downward peak limit at 0.12; no speed change','measurement':measurement,'exists':True,'bound':False,'playedInUnity':False,'listened':False})
 for kind in ['room','rain','fire']:
  samples=periodic_noise(12,kind)
  if kind=='fire':
   for i,at in enumerate([.3,1.6,3.1,4.8,7.2,9.4,10.7]):
    mono=hit(.22,290+i*27,.021,.017,'fire-pop'+str(i));mix_wrap(samples,np.repeat(mono,2,axis=1),round(at*RATE))
  name='ambience-'+kind+'.wav';measurement=write(args.output/name,samples,.08)
  rows.append({'id':'ambience.'+kind,'file':name,'kind':'ambience','loop':True,'source':'deterministic circular spectrum synthesis; project-authored','measurement':measurement,'exists':True,'bound':False,'playedInUnity':False,'listened':False})
 for id in ['door-open','door-close','tea-leaf','lid','pour-out','phone','confirm','error']:
  if id in ['door-open','door-close']:
   seconds=.9 if id=='door-open' else .55;t=np.arange(round(seconds*RATE))/RATE;rng=np.random.default_rng(seed(id));signal=np.convolve(rng.normal(size=len(t)),np.ones(50)/50,mode='same')*.045*np.sin(np.pi*t/seconds)**2
   signal+=.006*np.sin(2*np.pi*(150*t+10*t*t))*np.sin(np.pi*t/seconds)**2;samples=signal[:,None];end=hit(.18,180,.035,.035,id+'latch');mix_wrap(samples,end,len(samples)-len(end))
  elif id=='tea-leaf':
   seconds=.45;t=np.arange(round(seconds*RATE))/RATE;rng=np.random.default_rng(seed(id));samples=(np.convolve(rng.normal(size=len(t)),np.ones(5)/5,mode='same')*.025*np.sin(np.pi*t/seconds)**2)[:,None]
  elif id=='lid':samples=hit(.4,1450,.04,.07,id)+hit(.4,460,.025,.025,id+'low')
  elif id=='pour-out':
   seconds=1.0;t=np.arange(RATE)/RATE;rng=np.random.default_rng(seed(id));samples=(np.convolve(rng.normal(size=RATE),np.ones(9)/9,mode='same')*.05*np.sin(np.pi*t)**2*(.8+.2*np.sin(2*np.pi*17*t)))[:,None]
  else:
   seconds=.18 if id!='phone' else .35;t=np.arange(round(seconds*RATE))/RATE
   pitches={'confirm':[740,880],'error':[440,392],'phone':[784,1175]};samples=np.zeros((len(t),1))
   for i,f in enumerate(pitches[id]):mix_wrap(samples,hit(seconds*.6,f,.055,.035,id+str(i)),round(i*.055*RATE))
   samples*=np.minimum(1,(seconds-t)/.03)[:,None]
  name='sfx-'+id+'.wav';measurement=write(args.output/name,samples,.12)
  rows.append({'id':'sfx.'+id,'file':name,'kind':'sfx','loop':False,'source':'deterministic project-authored synthesis','measurement':measurement,'exists':True,'bound':False,'playedInUnity':False,'listened':False})
 manifest={'version':1,'scoreSha256':hashlib.sha256(args.score.read_bytes()).hexdigest(),'generatorSha256':hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),'clips':rows,'listeningStatus':'Not listened. Technical waveform checks are not listening approval.'}
 (args.output/'production-audio-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 print('Wrote',len(rows),'candidate clips',flush=True)
if __name__=='__main__':main()
