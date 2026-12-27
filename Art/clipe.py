# Junta as cenas de filme.sh com a trilha. python3 clipe.py <pasta> <saida.mp4>
import subprocess as sp, sys, os
P,O=sys.argv[1:3]; A=os.path.dirname(os.path.abspath(__file__)); V=[f'{P}/c{i}.avi' for i in range(9)]
d=[float(sp.check_output(['ffprobe','-v','error','-show_entries','format=duration','-of','csv=p=0',v])) for v in V]; c=[sum(d[:i]) for i in range(9)]; T=sum(d); print(d,T)
sp.check_call(['python3',A+'/trilha.py',P+'/trilha.wav',str(T),','.join(f'{x:.3f}' for x in c)])
f=''.join(f'[{i}:v]setpts=PTS-STARTPTS[v{i}];[{i}:a]aresample=44100,aformat=channel_layouts=stereo[a{i}];' for i in range(9))+''.join(f'[v{i}][a{i}]' for i in range(9))+'concat=n=9:v=1:a=1[v][j];[j]volume=0.75[j2];[9:a]volume=0.8[m];[j2][m]amix=inputs=2:normalize=0,alimiter=limit=0.89,loudnorm=I=-15:TP=-1.2[a]'
sp.check_call(['ffmpeg','-v','error','-y',*sum([['-i',v] for v in V],[]),'-i',P+'/trilha.wav','-filter_complex',f,'-map','[v]','-map','[a]','-c:v','libx264','-preset','medium','-crf','21','-pix_fmt','yuv420p','-threads','6','-c:a','aac','-b:a','192k','-ar','48000','-movflags','+faststart',O])
