shader_type canvas_item;
render_mode unshaded;
uniform vec3 eye;
uniform vec3 forward_dir;
uniform vec3 right_dir;
uniform vec3 up_dir;
uniform float phase;
uniform bool walls;
uniform bool roof;
uniform vec3 source;
uniform bool emitting;
uniform float extinction;
uniform bool workshop;
uniform bool wall_ports;
uniform bool chimney;
uniform float light_gain;
uniform vec4 port_a;
uniform vec4 port_b;

vec3 marker(vec3 c,vec3 ray,vec4 port) {
    if(port.w==0.)return c;
    bool top=abs(port.w)<1.5;
    float t=top?(4.-eye.y)/(ray.y+.000001):((abs(port.w)>2.5?-4.:4.)-eye.x)/(ray.x+.000001);
    vec3 p=eye+t*ray;
    vec2 st=top?p.xz:vec2(p.y+4.,p.z);
    vec2 ed=abs(st-port.xy-port.z*.5);
    float d=max(ed.x,ed.y)-port.z*.5;
    if(t<=0.||d>.025)return c;
    if(d>-.015)return vec3(.02,.10,.13);
    return mix(c,port.w>0.?vec3(.15,.98,.76):vec3(1.,.58,.15),d>-.085?.98:port.w>0.?.23:.58);
}

float density(sampler2D atlas, vec3 p) {
    vec3 v = clamp((p+4.)*4.-.5, vec3(0.), vec3(31.));
    if(workshop && p.y>=4.)v.y=clamp((p.y+4.)*4.-.5,32.,47.);
    vec2 uv=(v.xy+.5+vec2(0.,48.*floor(v.z)))/vec2(32.,1536.);
    return mix(texture(atlas,uv).r,texture(atlas,uv+vec2(0.,1./32.)).r,fract(v.z));
}

vec3 room(vec3 p) {
    vec3 edge = abs(p);
    bool floor_hit = p.y < -3.999;
    bool visible = floor_hit || (p.y>3.999 ? roof : walls);
    vec3 base = mix(vec3(.069,.112,.164),vec3(.16,.235,.302),.5+p.y*.093);
    if (visible) {
        vec2 st=edge.y>3.999?p.xz:(edge.z>3.999?p.xy:p.zy);
        vec2 lines = abs(fract(st+.5)-.5);
        float grid=1.-smoothstep(.004,.022,min(lines.x,lines.y));
        base += .033+grid*.062;
        if(max(abs(st.x),abs(st.y))>3.97)base+=vec3(.11,.21,.22);
        if(floor_hit && emitting)base+=vec3(.95,.48,.10)*exp(-2.*length(p.xz-source.xz));
    }
    return base;
}
void fragment(){
    vec3 ray=normalize(forward_dir+.455*((2.*UV.x-1.)*right_dir+(1.-2.*UV.y)*up_dir));
    vec3 inv=1./(ray+vec3(.000001));
    vec3 a=(-4.-eye)*inv;
    vec3 b=(vec3(4.,workshop?8.:4.,4.)-eye)*inv;
    vec3 near_v=min(a,b),far_v=max(a,b);
    float start=max(0.,max(near_v.x,max(near_v.y,near_v.z)));
    float end=min(far_v.x,min(far_v.y,far_v.z));
    vec3 color=mix(vec3(.091,.15,.21),vec3(.045,.082,.125),UV.y);
    if(end>start){
        vec3 far_wall=eye+ray*end;
        vec3 backdrop=far_wall.y>4.001?color:room(far_wall);
        float dt=(end-start)/80.;
        float trans=1.;
        vec3 light=vec3(0.);
        for(int i=0;i<80;i++){
            vec3 p=eye+ray*(start+(float(i)+.5)*dt);
            float c=density(TEXTURE,p);
            if(c>.000001){
                float w=sin(4.*p.x+2.*p.z+phase*.42)*cos(3.*p.y-phase*1.3+p.x);
                float grain=sin(9.*p.y+4.*p.z+w*3.-phase*2.)*sin(6.*p.x-3.*p.z+phase);
                float alpha=1.-exp(-extinction*c*dt*(1.+.18*w+.11*grain));
                vec3 smoke=mix(vec3(.35,.44,.53),vec3(.92,.95,.98),
                    clamp(.64+.09*p.y-.04*p.x+.1*w+.06*grain-.12*log(1.+c),0.,1.));
                light+=smoke*alpha*trans;
                trans*=1.-alpha;
            }
            if(trans<.004)break;
        }
        color=light+trans*backdrop;
        if(chimney){
            vec2 side=(vec2(1.)-eye.xz)*inv.xz;
            vec2 other=(vec2(-1.)-eye.xz)*inv.xz;
            vec2 near_s=min(side,other);
            float t=max(near_s.x,near_s.y);
            vec3 q=eye+t*ray;
            if(t>0.&&t<=min(max(side.x,other.x),max(side.y,other.y))&&q.y<1.&&q.y>=-4.)
                color=mix(color,vec3(.35,.62,.71),q.y>.92?.92:.16);
        }
        if(emitting){
            float d=length(eye+ray*clamp(dot(source-eye,ray),start,end)-source);
            color+=vec3(1.,.52,.11)*exp(-12.*d)*(.4+.6*trans);
        }
    }
    if(!workshop)color*=light_gain;
    if(workshop){
        color*=light_gain;
        float t=(4.-eye.y)*inv.y;
        vec2 st=abs((eye+ray*t).xz);
        float rim=max(st.x,st.y);
        if(roof&&t>0.&&rim<=4.&&rim>3.955)color=mix(color,vec3(.42,.69,.79),.82);
        color=marker(marker(color,ray,port_a),ray,port_b);
    }
    if(wall_ports)color=marker(marker(color,ray,port_a),ray,port_b);
    COLOR=vec4(color,1.);
}
