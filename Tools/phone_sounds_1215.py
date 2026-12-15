# 12/15 iPhone 느낌 폰 소리 후보 (합성 + Freesound CC0/CC-BY). Apple 소리는 쓰지 않음.
import numpy as np, soundfile as sf, os, sys
SR=44100; R="D:/Projects/ADHD/ADHD/"; W=R+"Art/Audio/work/phone_1215/"; FS=W+"fs/"
OLD=R+"Assets/_Project/Art/Phone/Resources/PhoneSounds/"
rng=np.random.default_rng(7)
def t(d): return np.arange(int(d*SR))/SR
def load(p,a=0,b=None):
    d,sr=sf.read(p); d=d.mean(1) if d.ndim>1 else d
    if sr!=SR:
        n=int(len(d)*SR/sr); d=np.interp(np.linspace(0,len(d)-1,n),np.arange(len(d)),d)
    return d[int(a*SR):(int(b*SR) if b else None)]
def fade(x,fi=0.005,fo=0.05):
    x=x.copy(); n=int(fi*SR); m=int(fo*SR)
    if n: x[:n]*=np.linspace(0,1,n)
    if m: x[-m:]*=np.linspace(1,0,m)
    return x
def arms(x):  # 소리 있는 부분 RMS
    a=np.abs(x); thr=a.max()*0.05; f=np.convolve(a>thr,np.ones(441),'same')>0
    return np.sqrt(np.mean(x[f]**2)+1e-12)
def match(x,ref):
    y=x*arms(ref)/arms(x); p=np.abs(y).max()
    return y*(0.89/p) if p>0.89 else y
def buzz(d,f=172):
    tt=t(d); ph=2*np.pi*f*tt
    s=np.sign(np.sin(ph))*0.5+np.sin(ph)*0.5           # 모터: 각진 파형
    s+=0.25*np.sin(2*ph)+0.12*np.sin(3*ph)
    rat=rng.standard_normal(len(tt))*(0.5+0.5*np.sin(ph))**4  # 책상 덜걱거림
    from numpy.fft import rfft,irfft
    R_=rfft(rat); fr=np.fft.rfftfreq(len(rat),1/SR); R_[(fr<1500)|(fr>6000)]=0
    s=s+0.6*irfft(R_,len(rat))/ (np.abs(irfft(R_,len(rat))).max()+1e-9)
    env=np.minimum(1,tt/0.03)*np.minimum(1,(d-tt)/0.04)  # 모터 올라가고 내려감
    return s*env
def bell(f,d,dec=6,kind="sine"):
    tt=t(d)
    if kind=="marimba":
        s=np.sin(2*np.pi*f*tt)*np.exp(-tt*dec)+0.35*np.sin(2*np.pi*f*4*tt)*np.exp(-tt*dec*4)+0.1*np.sin(2*np.pi*f*10*tt)*np.exp(-tt*dec*9)
    else:
        s=np.sin(2*np.pi*f*tt)*np.exp(-tt*dec)+0.25*np.sin(2*np.pi*f*2*tt)*np.exp(-tt*dec*2)+0.08*np.sin(2*np.pi*f*3.01*tt)*np.exp(-tt*dec*3)
    return fade(s,0.002,0.02)
def seq(notes,d,kind,dec):
    out=np.zeros(int(d*SR))
    for at,f,v in notes:
        b=bell(f,d-at,dec,kind)*v; i=int(at*SR); out[i:i+len(b)]+=b
    return out
def save(name,x,ref):
    x=match(x,ref); sf.write(W+name+".wav",x.astype(np.float32),SR,subtype="PCM_16")
    os.system(f'ffmpeg -loglevel error -y -i "{W}{name}.wav" -b:a 192k "{W}{name}.mp3"')
    print(name, round(len(x)/SR,2))
ob=load(OLD+"buzz.wav"); om=load(OLD+"message.wav"); on=load(OLD+"notify.wav"); orr=load(OLD+"ring.wav")
# 진동 (1초 길이 유지: 전화는 2초마다, 잠금 알림은 0.15·1.2초에 재생)
save("vib_A_synth_172hz_table", np.concatenate([buzz(0.85),np.zeros(int(0.15*SR))]), ob)
save("vib_B_fs384485_woodtable", fade(load(FS+"384485_cell-phone-vibrate-wood-table-loopable-w_preview-hq.mp3",0,1.0)), ob)
v=load(FS+"349483_vibrating-mobile-phone-2-x-1500ms_preview-hq.mp3"); a=np.abs(v); st=np.argmax(a>a.max()*0.1)/SR
save("vib_C_fs349483_xperia_wood", fade(load(FS+"349483_vibrating-mobile-phone-2-x-1500ms_preview-hq.mp3",max(0,st-0.01),st+1.0)), ob)
# 문자 알림 (tri-tone 느낌: 빠른 세 음 위로)
G5,B5,D6,E6,C6,A5=783.99,987.77,1174.66,1318.5,1046.5,880.0
save("msg_A_synth_tritone", seq([(0,B5,1),(0.11,D6*1.0,0.95),(0.22,1567.98,0.9)],1.0,"sine",5), om)
save("msg_B_synth_note_marimba", seq([(0,E6,1),(0.09,1567.98,0.9)],1.0,"marimba",9), om)
save("msg_C_fs879785_marimba", fade(load(FS+"879785_marimba-notification_preview-hq.mp3")), om)
# 앱 알림 (notify): 짧은 두 음 차임
save("noti_A_synth_chime2", seq([(0,C6,1),(0.12,1567.98,0.85)],1.1,"sine",6), on)
save("noti_B_synth_marimba_note", seq([(0,G5,0.9),(0.08,D6,1)],1.1,"marimba",8), on)
save("noti_C_synth_single_ding", seq([(0,1396.9,1)],1.1,"sine",4), on)
# 벨소리 (Opening/Reflection 느낌 마림바 아르페지오, 루프)
def ringpat(notes,step,bars,dec):
    L=step*len(notes)*bars; out=np.zeros(int(L*SR)+1)
    for k in range(bars):
        for i,f in enumerate(notes):
            at=(k*len(notes)+i)*step; b=bell(f,min(0.6,L-at),dec,"marimba"); j=int(at*SR); out[j:j+len(b)]+=b[:len(out)-j]
    return out
save("ring_A_synth_marimba_opening", ringpat([E6/2,B5/1,E6,B5,G5*1.5/1.5*1.26,B5],0.18,4,7), orr)
save("ring_B_synth_reflection_arp", ringpat([C6/2,G5,C6,E6,G5*2,E6,C6,G5],0.135,4,6), orr)
save("ring_C_fs351284_marimba", fade(load(FS+"351284_incoming-call-marimba-ringtone-sound_preview-hq.mp3")), orr)
