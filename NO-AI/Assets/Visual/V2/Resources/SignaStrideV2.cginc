#ifndef SIGNA_STRIDE_V2_INCLUDED
#define SIGNA_STRIDE_V2_INCLUDED

// Time, sole height and contact shadow must have identical phase across the 60 m loop.
// The heel is stationary for the first 56% of a cycle. The knee then leads the toe.
struct NorthStep
{
    float z, cycle, leg, lift, reach, visibility;
};
NorthStep northStep(float first,float h,float side)
{
    NorthStep s;
    float t = _Time.y*.88;
    s.z = frac((first+t)/60)*60;
    float stride = 1.155*h;
    s.cycle = frac(t/stride+first*1.372+h*9.12);
    s.leg = frac(s.cycle+(side<0 ? .5 : 0));
    float swing = saturate((s.leg-.56)/.44);
    s.lift = sin(swing*3.14159265);
    s.reach = stride*(.28-min(s.leg,.56)+.56*smoothstep(0,1,swing));
    s.visibility = smoothstep(0,.42,s.z)*(1-smoothstep(47,60,s.z));
    return s;
}
#endif
