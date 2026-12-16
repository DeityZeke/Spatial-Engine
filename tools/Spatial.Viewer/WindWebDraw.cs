using Godot;
using SpatialLab.Scaling;
using SpatialLab.Flow;
using V=Godot.Vector3;
using P=System.Numerics.Vector3;
using Clock=System.Diagnostics.Stopwatch;

internal sealed partial class WindWebLab
{
    private sealed class Batch
    {
        private readonly List<V> vertices=[];
        private readonly List<Color> colors=[];
        public void Line(V a,V b,Color c)
        {
            vertices.Add(a);vertices.Add(b);colors.Add(c);colors.Add(c);
        }
        public void Dot(V a,float r,Color c)
        {
            Line(a-V.Right*r,a+V.Right*r,c);
            Line(a-V.Up*r,a+V.Up*r,c);
            Line(a-V.Back*r,a+V.Back*r,c);
        }
        public void Arrow(V a,V b,Color c)
        {
            Line(a,b,c);
            var d=b-a;
            if(d.LengthSquared()<.0001f) return;
            V n=d.Normalized(),side=n.Cross(Mathf.Abs(n.Y)>.8f?V.Right:V.Up).Normalized();
            float r=Math.Min(d.Length()*.35f,.24f);
            Line(b,b+(-n+side*.55f)*r,c);
            Line(b,b+(-n-side*.55f)*r,c);
        }
        public void Face(V a,V u,V v,Color c)
        {
            vertices.AddRange([a,a+u,a+u+v,a,a+u+v,a+v]);
            for(int i=0;i<6;i++) colors.Add(c);
        }
        public void Puff(V p,V x,V y,float opacity)
        {
            for(int n=0;n<12;n++)
            {
                V Rim(int i)=>p+x*Mathf.Cos(i*Mathf.Tau/12)+y*Mathf.Sin(i*Mathf.Tau/12);
                vertices.AddRange([p,Rim(n),Rim(n+1)]);
                colors.AddRange([new Color(new Color("bbdadd"),opacity),new Color(new Color("abc8cf"),0),new Color(new Color("abc8cf"),0)]);
            }
        }
        public void Upload(MeshInstance3D node,bool faces=false)
        {
            var prior=node.Mesh;
            var mesh=new ArrayMesh();
            if(vertices.Count>0)
            {
                using var data=new Godot.Collections.Array();
                data.Resize((int)Mesh.ArrayType.Max);
                data[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
                data[(int)Mesh.ArrayType.Color]=colors.ToArray();
                mesh.AddSurfaceFromArrays(faces?Mesh.PrimitiveType.Triangles:Mesh.PrimitiveType.Lines,data);
            }
            node.Mesh=mesh;prior?.Dispose();
        }
    }
    private int faces,qualifying;
    private void Geometry(Batch mesh)
    {
        faces=0;
        if(mode==1) return;
        var b=B;
        bool Solid(int x,int y,int k)=>x>=0 && x<b.Width && y>=0 && y<b.Height && k>=0 && k<b.Length &&
            source.Data[k*b.Area+y*b.Width+x].State==AirState.Solid;
        float alpha=mode==0?.54f:1;
        for(int k=0;k<b.Length;k++) for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++)
        {
            if(!Solid(x,y,k)) continue;
            V p=new(k,y,x);
            void Face(V a,V u,V v,string hex)
            {
                if(++faces>60000) return;
                mesh.Face(a,u,v,new Color(new Color(hex),alpha));
            }
            if(!Solid(x,y+1,k)) Face(p+V.Up,V.Right,V.Back,"99b2c4");
            if(!Solid(x,y-1,k)) Face(p,V.Right,V.Back,"354965");
            if(!Solid(x+1,y,k)) Face(p+V.Back,V.Right,V.Up,"577995");
            if(!Solid(x-1,y,k)) Face(p,V.Right,V.Up,"496b87");
            if(!Solid(x,y,k+1)) Face(p+V.Right,V.Back,V.Up,"7391a9");
            if(!Solid(x,y,k-1)) Face(p,V.Back,V.Up,"7492ac");
        }
    }
    private Color Tint(Site a,Site b)
    {
        if(color==1) return Blue.Lerp(Coral,Math.Clamp(web.At(a.X,a.Y,a.K).Velocity.Length()/3,0,1));
        if(color==2) return Mint.Lerp(Gold,Math.Min(1,(b.K-a.K)/16f));
        if(color==3) return web.At(a.X,a.Y,a.K).State switch{AirState.Still=>Soft,AirState.Modified=>Gold,_=>Blue};
        return a.Side switch{1=>new("e1a458"),2=>new("42b9b7"),4=>new("69a5ee"),_=>new("7779ec")};
    }
    private void DrawScene()
    {
        long t=Clock.GetTimestamp();
        visible.Clear();qualifying=0;
        Batch frameLines=new(),surface=new(),bright=new();
        Geometry(surface);
        surface.Upload(solids,true);
        // Bound the amount of GPU data. Only filtered records are pickable.
        for(int j=0;j<web.Edges && mode!=2;j++)
        {
            var e=web.Edge(j);
            Site a=web.Point(e.A),z=web.Point(e.B);
            bool neighbor=incoming.Contains(j)||outgoing.Contains(j);
            bool chosen=j==selected;
            Mark role=web.Roles[j];
            if(!chosen && !neighbor)
            {
                if(isolate || a.K>=step || depth!=0 && a.Side!=1<<(depth-1) ||
                    slice>=0 && (a.Y>slice || slice>=a.Y+a.Side)) continue;
                if(role==Mark.Exchange && !layers[9] || role==Mark.Send && !layers[10] ||
                    role==Mark.Solid && !layers[8] || role==Mark.Split && !layers[3] && !layers[4] ||
                    role==Mark.Merge && !layers[3] && !layers[5]) continue;
            }
            var from=PositionOf(a);
            var to=PositionOf(z);
            bool span=j<web.Spans;
            if(span && z.K>step && !chosen && !neighbor) to.X=step;
            Color c=role switch{
                Mark.Merge=>Green,Mark.Split=>Pink,Mark.Send=>Mint,Mark.Exchange=>new("bba2ff"),
                Mark.Solid or Mark.Stop=>Coral,Mark.Interrupt when layers[6]=>Coral,_=>Tint(a,z)};
            bool route=role is Mark.Send or Mark.Exchange;
            bool joint=role is Mark.Split or Mark.Merge;
            bool blocked=role is Mark.Stop or Mark.Solid;
            bool changed=span && (web.Flags[e.A]&(1<<(int)Mark.Restore))!=0;
            if(span && !layers[0] && !layers[1] && !layers[2] && !layers[11] && !(layers[7] && changed) &&
                !(layers[6] && role==Mark.Interrupt) && !(layers[8] && blocked) && !chosen && !neighbor) continue;
            qualifying++;
            if(visible.Count>=12000 && !chosen && !neighbor) continue;
            visible.Add(j);
            if(chosen || neighbor)
            {
                var ink=chosen?Colors.White:incoming.Contains(j)?Pink:Mint;
                bright.Arrow(from,to,ink);
                bright.Dot(from,.16f,ink);bright.Dot(to,.16f,ink);
            }
            if(span && layers[0] || joint && layers[3]) frameLines.Line(from,to,c);
            if(route) frameLines.Arrow(from,to,c);
            if(layers[1]){frameLines.Dot(from,.07f,Ink);frameLines.Dot(to,.07f,Ink);}
            if(role==Mark.Split && layers[4]) frameLines.Dot(from,.22f,Pink);
            if(role==Mark.Merge && layers[5]) frameLines.Dot(to,.22f,Green);
            if(role==Mark.Interrupt && layers[6] || blocked && layers[8]) frameLines.Dot(from,.17f,Coral);
            if(layers[7] && changed) frameLines.Dot(from,.16f,Gold);
            if(span && layers[2])
            {
                V u=V.Up*a.Side*.48f,v=V.Back*a.Side*.48f;
                frameLines.Line(from-u-v,from-u+v,c);frameLines.Line(from-u+v,from+u+v,c);
                frameLines.Line(from+u+v,from+u-v,c);frameLines.Line(from+u-v,from-u-v,c);
            }
            if(span && layers[11] && !normalized)
            {
                var q=B.Local(web.At(a.X,a.Y,a.K).Velocity);
                var p=new V(a.K+.5f,a.Y+.5f,a.X+.5f);
                frameLines.Arrow(p,p+new V(q.Z,q.Y,q.X)*.55f,Ink);
            }
        }
        frameLines.Upload(lines);bright.Upload(highlight);
        particles.Visible=directional || normalized || layers[12] && mode!=2 && !isolate;
        drawMs=Clock.GetElapsedTime(t).TotalMilliseconds;
        QueueRedraw();
    }

    private readonly P[] tracers=new P[80];
    private readonly P[,] trails=new P[80,16];
    private int tick;
    private void Seed(int i)
    {
        var p=new P(B.X+(.5f+i%10)*B.Width/10,B.Y+(.5f+i/10)*B.Height/8,
            B.Inlet+.33f+(i*37%80)*B.Length/90f);
        tracers[i]=p;
        for(int j=0;j<16;j++) trails[i,j]=p;
    }
    private void ResetTracers()
    {
        tick=0;
        for(int i=0;i<tracers.Length;i++) Seed(i);
        Advance();
    }
    private void Advance()
    {
        if(directional){AdvanceDirections();return;}
        if(normalized){AdvanceWeather();return;}
        Batch tracer=new();
        V Project(P p)=>new(p.Z-B.Inlet,p.Y-B.Y,p.X-B.X);
        tick=(tick+1)%16;
        for(int i=0;i<tracers.Length;i++)
        {
            var p=tracers[i];
            var v=B.Local(web.Sample(B.World(p)).Velocity);
            var next=p+v/30;
            if(web.Sample(B.World(next)).State<=AirState.Solid){Seed(i);continue;}
            trails[i,tick]=tracers[i]=next;
            if(slice>=0 && (int)Math.Floor(next.Y-B.Y)!=slice) continue;
            tracer.Line(Project(trails[i,(tick+1)%16]),Project(next),Ink);
            tracer.Dot(Project(next),.08f,Ink);
        }
        tracer.Upload(particles);
        QueueRedraw();
    }
}
