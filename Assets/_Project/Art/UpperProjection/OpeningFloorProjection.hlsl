// Both the stationary type and the fragments lifting from it sample this projection.
static const float MatrixVanishingX = .22;

float2 OpeningGroundAt(float2 screen)
{
    float zoom = max(.035,(_OpeningHorizon-screen.y)/7.66);
    return float2((screen.x-MatrixVanishingX)/(2.16*zoom),(rcp(zoom)-1)/7.2);
}

float2 FloorTypeUV(float2 p, out float2 continuous, out float light)
{
    float2 ground = OpeningGroundAt(p);
    float depth = ground.y;
    float perspective = max(.035,(_OpeningHorizon-p.y)/7.66);
    float textDepth = depth*8.4-.025+(_OpeningFlow.y-.444)*1.06;
    float row = floor(textDepth*6);
    float2 cell = float2(ground.x*.364+.5+depth*.056,textDepth);
    float2 layout = max(1,_OpeningFloorLayout.xy);
    float lane = floor(cell.x);
    float count = layout.x*layout.y;
    float bank = lane-floor(lane/count)*count;
    float2 tile = float2(fmod(bank,layout.x),floor(bank/layout.x));
    continuous = cell/layout;
    light = smoothstep(-.045,.02,depth)*(1-smoothstep(1.85,3.84,depth))
          * lerp(.34,1,saturate(perspective*2.55))
          * (1-.89*smoothstep(.58,2.24,depth));
    float2 page = float2(frac(cell.x),frac(cell.y + bank/6));
    page.x += .027*sin(row*1.91+bank);
    return (tile+saturate(page))/layout;
}

