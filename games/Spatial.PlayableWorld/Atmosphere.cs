using Godot;
using Env=Godot.Environment;
using static Godot.RenderingServer;
namespace Windward;

// Original captures the 0A environment and the renderer defaults on this project.
internal sealed class Look
{
    public float Azimuth=-51,Elevation=40,Sun=1.64f,Softness=0,Distance=85,Bias=.08f,Ambient=1.05f;
    public Color Day=new("ffe5ba"),Shade=new("adc8ef"),Mist=new("badfed");
    public int Filter=2,Occlusion=2,Tone=(int)Env.ToneMapper.Filmic,AA=(int)Viewport.Msaa.Msaa4X;
    public bool Sky=false,AO=true,Indirect=false,GI=false,Fog=true,Depth=false,Glow=false,Surfaces=false;
    public float Radius=1.3f,Intensity=2.2f,Sharpness=.98f,Direct=0,Reach=4,Bounce=1,GIAmount=1;
    public float Exposure=1.07f,White=4.5f,Brightness=1,Contrast=1,Saturation=1;
    public float Density=.0028f,Start=12,End=170,Curve=1,GlowAmount=.18f;

    public static readonly string[] Names=["Original","Vibrant","Soft natural","Stylized depth","Indirect lighting"];
    public static Look Preset(int index)
    {
        if(index==0)return new();
        var p=new Look
        {
            Ambient=.70f,Shade=new("b5cef6"),Sun=1.82f,Day=new("ffe9c6"),
            Softness=0,Filter=4,Bias=.055f,Radius=.72f,Intensity=1.85f,Direct=.21f,
            Sharpness=.94f,Occlusion=3,Tone=(int)Env.ToneMapper.Aces,Exposure=.96f,
            Contrast=1.025f,Saturation=1.01f,Depth=true,Start=13,End=185,Density=.74f,
            Curve=1.23f,Surfaces=true
        };
        switch(index)
        {
            case 1:p.Saturation=1.13f;p.Ambient=.81f;p.Direct=.12f;p.Softness=0;break;
            case 2:p.Sky=true;p.Ambient=.78f;p.Sun=1.58f;p.Softness=1.25f;
                p.Contrast=1.01f;p.Saturation=1.02f;p.Direct=.05f;p.Tone=(int)Env.ToneMapper.Filmic;break;
            case 4:p.Indirect=true;p.Reach=3;p.Bounce=1.6f;break;
        }
        return p;
    }

    public void Apply(Landscape island,Outfitter scout,Viewport viewport)
    {
        var sun=island.Sun;var e=island.SkyLight;
        sun.RotationDegrees=new(-Elevation,Azimuth,0);
        sun.LightColor=Day;sun.LightEnergy=Sun;sun.LightAngularDistance=Softness;
        sun.ShadowBias=Bias;sun.DirectionalShadowMaxDistance=Distance;
        DirectionalSoftShadowFilterSetQuality((ShadowQuality)Filter);
        e.AmbientLightSource=Sky?Env.AmbientSource.Sky:Env.AmbientSource.Color;
        e.AmbientLightColor=Shade;e.AmbientLightEnergy=Ambient;
        e.AmbientLightSkyContribution=Sky?.82f:1;
        EnvironmentSetSsaoQuality((EnvironmentSsaoQuality)Occlusion,true,.5f,2,50,300);
        e.SsaoEnabled=AO;e.SsaoRadius=Radius;e.SsaoIntensity=Intensity;
        e.SsaoSharpness=Sharpness;e.SsaoLightAffect=Direct;
        e.SsilEnabled=Indirect;e.SsilRadius=Reach;e.SsilIntensity=Bounce;
        e.SdfgiEnabled=GI;e.SdfgiEnergy=GIAmount;
        e.TonemapMode=(Env.ToneMapper)Tone;e.TonemapExposure=Exposure;e.TonemapWhite=White;
        e.AdjustmentEnabled=Brightness!=1||Contrast!=1||Saturation!=1;
        e.AdjustmentBrightness=Brightness;e.AdjustmentContrast=Contrast;e.AdjustmentSaturation=Saturation;
        e.FogEnabled=Fog;e.FogLightColor=Mist;
        e.FogMode=Depth?Env.FogModeEnum.Depth:Env.FogModeEnum.Exponential;
        e.FogDepthEnd=End;e.FogDepthBegin=Start;e.FogDepthCurve=Curve;e.FogDensity=Density;
        e.GlowEnabled=Glow;e.GlowIntensity=GlowAmount;
        viewport.Msaa3D=(Viewport.Msaa)AA;
        island.Finishes(Surfaces);scout.Finishes(Surfaces);
    }
}
