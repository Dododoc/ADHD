"""Articulation masks in generated-image coordinates (origin at top left).
The packed vectors are screen-UV displacements or pivot-relative radii.
"""
import numpy as np


def action_rig(name,x,y,sx,sy):
    role=np.full(x.shape,132,dtype=np.uint32)
    dx=np.zeros_like(x)
    dy=np.zeros_like(y)

    def put(mask,kind,vx,vy):
        role[mask]=kind
        dx[mask]=np.broadcast_to(vx,x.shape)[mask]*sx
        dy[mask]=-np.broadcast_to(vy,y.shape)[mask]*sy

    def ellipse(cx,cy,rx,ry):
        return ((x-cx)/rx)**2+((y-cy)/ry)**2 < 1

    if name=='Bricks':
        for cx,cy,rx,ry in [(.158,.709,.058,.091),(.485,.786,.060,.098)]:
            put(ellipse(cx,cy,rx,ry),133,x-cx,y-cy)
    elif name=='Ramen':
        lift=np.clip((.58-y)/.36,0,1)
        bundle=((x>.38)&(x<.61)&(y<.575)) | (y<.38)
        put(bundle,134,.025*lift,-.22*lift)
    elif name=='Memo':
        # Pencil travels from the page margin to the empty checkbox.
        dist=np.abs((x-.621)*.79+(y-.602)*.613)
        pencil=(dist<.025)&(x>.62)&(y<.61)&(x<.99)
        put(pencil,135,-.082,.038)
    elif name=='Calendar':
        for cx,cy,sgn in [(.326,.246,-1),(.682,.247,1)]:
            put(ellipse(cx,cy,.125,.099),136,sgn*.035,-.029)
    elif name=='Music':
        cx,cy=.449,.421
        disk=ellipse(cx,cy,.308,.092)
        stylus=(x>.49)&(np.abs(y-(.53-.41*(x-.50)))<.034)
        put(disk&~stylus,137,x-cx,y-cy)
    elif name=='Tent':
        flap=(x>.36)&(x<.65)&(y>.23)&(y<.74)
        loose=np.clip((y-.24)/.49,0,1)*np.clip((x-.36)/.14,0,1)
        put(flap,138,-.105*loose,-.038*loose)
    elif name=='Table':
        # Kettle tips at its spout over the adjacent enamel cup.
        kettle=(x>.44)&(x<.735)&(y<.315)
        put(kettle,139,x-.46,y-.18)
    elif name=='Phone':
        put(np.ones(x.shape,dtype=bool),140,.017,-.040)
    elif name=='Meat':
        steak=ellipse(.44,.515,.318,.177)
        tongs=(x>.61)&(y<.47)&(np.abs(y-(.455-.77*(x-.63)))<.084)
        put(steak|tongs,141,x-.80,y-.32)
    elif name in ('Fire','Smoke'):
        top=.66 if name=='Smoke' else .61
        flow=np.clip((top-y)/.40,0,1)
        put(y<top,142,.101*flow,-.13*flow)
    elif name=='Solitude':
        head=np.clip((.64-y)/.36,0,1)
        put(y<.64,143,.054*head,-.094*head)
    elif name=='Family':
        # Spoon and the adult's serving hand move toward the child.
        hand=ellipse(.64,.355,.092,.048)
        reach=np.clip((.737-x)/.09,0,1)
        put(hand,144,-.067*reach,-.037*reach)
    elif name=='Sale':
        paper=(x>.25)&(x<.75)&(y>.65)
        put(paper,145,.017,.052)

    def encode(v):
        return np.uint32(np.clip(np.rint(v*8192),-2047,2047)+2048)
    return role | (encode(dx)<<8) | (encode(dy)<<20)
