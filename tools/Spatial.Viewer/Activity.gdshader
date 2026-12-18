shader_type canvas_item;
render_mode unshaded;
uniform vec3 eye;
uniform vec3 front;
uniform vec3 right_dir;
uniform vec3 up_dir;
uniform float aspect;
uniform float cut;
uniform bool clean;
uniform float pitch;
uniform vec3 emitter;
uniform vec3 second;

vec4 sample_volume(sampler2D atlas, vec3 p){
    vec3 a=clamp(p*4.-.5,vec3(0.),vec3(39.,51.,39.));
    vec2 uv=(a.xy+.5+vec2(0.,52.*floor(a.z)))/vec2(40.,2080.);
    return mix(texture(atlas,uv),texture(atlas,uv+vec2(0.,1./40.)),fract(a.z));
}
void fragment(){
    vec3 ray=normalize(front+.51*((2.*UV.x-1.)*aspect*right_dir+(1.-2.*UV.y)*up_dir));
    vec3 inv=1./(ray+vec3(.000001));
    vec3 a=-eye*inv;
    vec3 b=(vec3(10.,13.,cut)-eye)*inv;
    vec3 lo=min(a,b), hi=max(a,b);
    float t=max(0.,max(lo.x,max(lo.y,lo.z)));
    float end=min(hi.x,min(hi.y,hi.z));
    vec3 bg=mix(vec3(.047,.100,.158),vec3(.022,.044,.083),UV.y);
    vec3 acc=vec3(0.);
    float tr=1.;
    if(end>t){
        vec3 back=eye+end*ray;
        vec2 g=abs(fract(back.xz+.5)-.5);
        if(back.y<.002)bg=vec3(.084,.15,.197)+.075*(1.-smoothstep(.0,.024,min(g.x,g.y)));
        float dt=(end-t)/116.;
        for(int i=0;i<116;i++){
            vec3 p=eye+ray*(t+dt*(float(i)+.5));
            vec4 v=sample_volume(TEXTURE,p);
            vec3 tint=v.rgb;
            float alpha=v.a;
            if(clean){
                float c=v.r;
                tint=mix(vec3(.36,.5,.62),vec3(.98,.92,.78),clamp(.12+p.y*.074+.17*c,0.,1.));
                alpha=c*1.5;
                if(v.g>.3){
                    tint=vec3(.24,.53,.68);
                    alpha=.15;
                }
            }else{
                vec3 line=abs(fract(p/pitch+.5)-.5);
                float edge=1.-smoothstep(.015,.075,min(line.x,min(line.y,line.z)));
                alpha*=.3+edge*1.8;
            }
            if(min(distance(p,emitter),distance(p,second))<.18){tint=vec3(1.,.58,.12);alpha=14.;}
            float weight=1.-exp(-alpha*dt);
            acc+=tr*weight*tint;
            tr*=1.-weight;
            if(tr<.006)break;
        }
    }
    COLOR=vec4(acc+tr*bg,1.);
}
