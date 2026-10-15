"""Measure only cream sleeve-root/circular-shoulder patches, excluding hand/robe.

The broad overlap must persist across twelve original texture rows, rejecting
the old tiny apex/whole-arm intersections. No Unity or source image mutation.
"""
import math
import numpy as np

def inverse(m):
    d=m[0]*m[4]-m[1]*m[3]
    return (m[4]/d,-m[1]/d,(m[1]*m[5]-m[4]*m[2])/d,-m[3]/d,m[0]/d,(m[3]*m[2]-m[0]*m[5])/d)

ROOT_PATCHES={'ArmLeft':(902,194,1042,270),'ArmRight':(1277,185,1387,260)}
CAP_PATCHES={'ArmLeft':(477,141,558,229),'ArmRight':(693,117,745,212)}

class SeamMeasure:
    def __init__(self,rig):
        self.rig=rig;self.atlas=np.asarray(rig.atlas);self.points={}
        for part,(left,top,right,bottom)in ROOT_PATCHES.items():
            yy,xx=np.mgrid[top:bottom,left:right];src=self.atlas[yy,xx]
            white=(src[:,:,3]>=192)&(src[:,:,0]>170)&(src[:,:,1]>150)&(src[:,:,2]>135)
            visual=rig.visuals[rig.policy['partVisualPaths'][part]];x,y,w,h=visual['rect'];px,py=visual['pivot']
            self.points[part]=((xx+.5-x-px*w)/1024,((rig.atlas.height-yy-.5)-y-py*h)/1024,white)
    def sample(self,matrices,part):
        lx,ly,white=self.points[part];m=matrices[self.rig.policy['partVisualPaths'][part]]
        wx=m[0]*lx+m[1]*ly+m[2];wy=m[3]*lx+m[4]*ly+m[5]
        torso=self.rig.visuals[self.rig.policy['partVisualPaths']['Torso']];x,y,w,h=torso['rect'];px,py=torso['pivot']
        inv=inverse(matrices[self.rig.policy['partVisualPaths']['Torso']])
        tx=np.floor(x+px*w+(inv[0]*wx+inv[1]*wy+inv[2])*1024).astype(int)
        ty=np.floor(self.rig.atlas.height-(y+py*h+(inv[3]*wx+inv[4]*wy+inv[5])*1024)).astype(int)
        cap=self.atlas[np.clip(ty,0,self.rig.atlas.height-1),np.clip(tx,0,self.rig.atlas.width-1)]
        l,t,r,b=CAP_PATCHES[part]
        covered=white&(tx>=l)&(tx<r)&(ty>=t)&(ty<b)&(cap[:,:,3]>=192)&(cap[:,:,0]>170)&(cap[:,:,1]>150)&(cap[:,:,2]>135)
        widths=[]
        for row in covered:
            edges=np.diff(np.concatenate(([False],row,[False])).astype(int));runs=np.flatnonzero(edges==-1)-np.flatnonzero(edges==1)
            widths.append((max(runs)if len(runs)else 0)*math.hypot(m[0],m[3])/1024)
        # A broad face must stay covered over 12 actual texture rows, not one tip
        # pixel or a stray overlap of the hand with the robe.
        broad=max(min(widths[i:i+12])for i in range(len(widths)-11))
        return float(broad)
