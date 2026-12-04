from pathlib import Path
import argparse,hashlib,json,wave
import numpy as np

def main():
 ap=argparse.ArgumentParser();ap.add_argument('directory',type=Path);ap.add_argument('--report',type=Path,required=True);args=ap.parse_args()
 manifest=json.loads((args.directory/'production-audio-manifest.json').read_text('utf-8-sig'));rows=[]
 for cue in manifest['clips']:
  path=args.directory/cue['file'];assert hashlib.sha256(path.read_bytes()).hexdigest()==cue['measurement']['sha256']
  with wave.open(str(path),'rb') as w:
   rate,channels,width,frames=w.getframerate(),w.getnchannels(),w.getsampwidth(),w.getnframes();values=np.frombuffer(w.readframes(frames),'<i2').reshape(-1,channels).astype(np.float64)/32768
  assert rate==48000 and width==2 and channels==(1 if cue['kind']=='sfx' else 2)
  assert len(values)==frames and frames>0;assert np.isfinite(values).all();assert np.max(abs(values))>1e-5;assert not (abs(values)>=32767/32768).any()
  assert abs(frames/rate-cue['measurement']['durationSeconds'])<1e-8
  delta=abs(np.diff(values,axis=0));ordinary=float(np.quantile(delta,.99));boundary=float(np.max(abs(values[0]-values[-1])))
  if cue['loop']:assert boundary<=max(.001,ordinary*2),(cue['id'],boundary,ordinary)
  rows.append({'id':cue['id'],'durationSeconds':frames/rate,'channels':channels,'sampleRate':rate,'sha256Matches':True,'clippedSamples':0,'peakDbfs':float(20*np.log10(max(np.max(abs(values)),1e-12))),'rmsDbfs':float(20*np.log10(max(np.sqrt(np.mean(values**2)),1e-12))),'loopBoundaryDifference':boundary,'ordinarySampleDifferenceP99':ordinary,'loopBoundaryCheck':'passed' if cue['loop'] else 'not applicable','listened':False})
 report={'clips':len(rows),'passed':len(rows),'failed':0,'method':'Independent PCM decoding, hash, sample-rate/channel, clipping, duration and endpoint-derivative checks; not a listening evaluation.','results':rows}
 args.report.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(json.dumps({'clips':len(rows),'passed':len(rows),'failed':0}))
if __name__=='__main__':main()
