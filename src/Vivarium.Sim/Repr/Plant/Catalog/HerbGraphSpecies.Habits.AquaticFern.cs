using System;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

public static partial class HerbGraphSpecies
{
    private sealed partial class Generator
    {
        private bool TryAquaticFernHabit(PlanBuilder b,int crown,double rotation,HabitPalette p)
        {
            string id=s.Id;
            if(id=="moonfern") return false;
            if(id=="snaptrap")
            {
                b[crown].Flags|=OrganFlags.Hidden;
                var jawProfile=PlantShapes.Profile(t => .20*Math.Pow(1-t,2)+Math.Pow(Math.Sin(Math.PI*t),.62));
                ushort jaw=b.AddShape(new OrganShape { Name="snaptrap_jaw", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=jawProfile,
                    Serration=.20f, SerrationFreq=16, MidribCurl=.24f, CrossCurl=.42f, Wax=.55f,
                    ColorAdaxial=PlantShapes.Srgb(.74,.11,.14), ColorAbaxial=PlantShapes.Srgb(.24,.46,.16),
                    Thickness=.0010f, Roughness=.26f, Transmission=.25f });
                ushort trumpet=b.AddShape(new OrganShape { Name="snaptrap_trumpet", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Trumpet, LobeCount=6, LobeDepth=.24f, RimCurl=.38f, ShellThickness=.018f,
                    WidthProfile=PlantShapes.Profile(t => .10+.40*Math.Pow(t,1.5)),
                    ColorAdaxial=PlantShapes.Srgb(.78,.18,.22), ColorAbaxial=PlantShapes.Srgb(.42,.48,.22),
                    Roughness=.14f, Transmission=.32f });
                // Thick fleshy tapering central column studded with staggered pairs of crimson-lined
                // hinged traps on short lateral arms ("Brussels sprout" habit) and a terminal trumpet.
                var lean=PlantMath.Horizontal(rotation+.35)*.04;
                int col1=b.AddAxis(crown,0,Vec3.Up+lean,h*.30,lean*.3,r*.14,r*.14,1,Tissue.Green,0,.30,
                    OrganFlags.Basal|OrganFlags.Continuous);
                b[col1].P0=Vec3.Zero;
                b[col1].P1=(b[col1].T0+b[col1].T1)*.5;
                b[col1].R1=r*.16;
                int col2=b.AddAxis(col1,1,b.TangentAt(col1,1),h*.52,-lean*.6,r*.16,r*.055,1,Tissue.Green,.22,.38,
                    OrganFlags.Basal|OrganFlags.Continuous);
                var colShift=b[col1].P1-b[col2].P0;
                b[col2].P0+=colShift; b[col2].P1+=colShift; b[col2].R0=b[col1].R1;
                double jawMaxW=0;
                for(int wi=0;wi<jawProfile.Length;wi++) jawMaxW=Math.Max(jawMaxW,jawProfile[wi]);
                jawMaxW=Math.Max(jawMaxW,1e-6);
                const int trapNodes=12;
                const double splitFrac=0.30/0.82;
                for(int i=0;i<trapNodes;i++)
                {
                    double tTotal=.14+.70*(i/(double)(trapNodes-1));
                    int colSeg=tTotal<=splitFrac ? col1 : col2;
                    double localT=tTotal<=splitFrac
                        ? Math.Clamp(tTotal/splitFrac,.08,.96)
                        : Math.Clamp((tTotal-splitFrac)/(1.0-splitFrac),.06,.94);
                    double a=rotation+i*2.399963229728653+b.Range(-.14,.14);
                    double tier=i/(double)(trapNodes-1);
                    var d=PlantMath.Horizontal(a);
                    var side=PlantMath.Horizontal(a+Math.PI/2);
                    int arm=b.AddAxis(colSeg,localT,d+Vec3.Up*b.Range(.28,.55),r*.14,d*.18+Vec3.Up*.12,
                        r*.026,r*.008,2,Tissue.Green,.10+tier*.24,.22,OrganFlags.Basal);
                    var armTip=b[arm].P1;
                    var armTipTan=b.TangentAt(arm,1);
                    double jawLen=r*.22, jawHalfW=r*.11;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var jDir=PlantMath.SafeNormal(d*.45+side*(sign*.48)+Vec3.Up*.52,Vec3.Up);
                        int jawFlat=b.AddFlat(arm,1,jDir,jawLen,jawHalfW,.0010,OrganType.Leaf,jaw,3,.22+tier*.22,.25);
                        b[jawFlat].AttachedTo=arm;
                        b[jawFlat].P0=armTip-armTipTan*(r*.008);
                        b[jawFlat].P1=b[jawFlat].P0+b[jawFlat].T0*jawLen;
                        var jawUp=PlantMath.SafeNormal(Vec3.Up*.72-side*(sign*.68),Vec3.Up);
                        jawUp=PlantMath.SafeNormal(jawUp-b[jawFlat].T0*jawUp.Dot(b[jawFlat].T0),b[jawFlat].Up);
                        b[jawFlat].Up=jawUp;
                        var zAxis=b[jawFlat].T0;
                        var yAxis=jawUp;
                        var xAxis=yAxis.Cross(zAxis);
                        double sx=jawHalfW/jawMaxW;
                        double kCurl=.24;
                        foreach(double ct in new[]{.22,.42,.62,.82})
                        {
                            double q=ct*(jawProfile.Length-1);
                            int qi=Math.Min((int)q,jawProfile.Length-2);
                            double qf=q-qi;
                            double pw=jawProfile[qi]*(1-qf)+jawProfile[qi+1]*qf;
                            double th=kCurl*ct;
                            double zc=Math.Sin(th)/kCurl, yc=-(1-Math.Cos(th))/kCurl;
                            double cy=Math.Cos(th), sy=Math.Sin(th);
                            double cup=.42*pw*pw*3.0+.004*0;
                            foreach(int edgeSign in new[]{-1,1})
                            {
                                double xLocal=edgeSign*pw;
                                var mPt=b[jawFlat].P0+xAxis*(xLocal*sx)+yAxis*((yc+cy*cup)*jawLen)+zAxis*((zc+sy*cup)*jawLen);
                                var tDir=PlantMath.SafeNormal(yAxis*.82+xAxis*(edgeSign*.48)+zAxis*.12,yAxis);
                                int cil=b.AddAxis(arm,1,tDir,r*.024,yAxis*.22-xAxis*(edgeSign*.18),
                                    r*.0014,r*.0004,4,Tissue.PaleFungal,.30+tier*.22,.15);
                                b[cil].P0=mPt;
                                b[cil].P1=mPt+(b[cil].T0+b[cil].T1)*.5;
                            }
                        }
                    }
                }
                int bloom=b.AddFlat(col2,1,Vec3.Up,h*.11,r*.095,.001,OrganType.Flower,trumpet,2,.62,.25);
                b[bloom].P0=b[col2].P1-Vec3.Up*(h*.005);
                b[bloom].P1=b[bloom].P0+b[bloom].T0*(h*.11);
                return true;
            }
            if(id=="fencomb")
            {
                // Buried organic runners feed sinuous buoyant S-curve submerged shoots clothed in
                // fine 3D comb whorls and crowned with emergent coral-red comb-bract spikes.
                ushort combSeg=b.AddShape(new OrganShape { Name="fencomb_comb_seg", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1-.3*t)),
                    MidribCurl=.14f, CrossCurl=.005f,
                    ColorAdaxial=PlantShapes.Srgb(.32,.52,.24), ColorAbaxial=PlantShapes.Srgb(.22,.38,.18),
                    Thickness=.0002f, Roughness=.34f, Transmission=.45f });
                ushort flowerBract=b.AddShape(new OrganShape { Name="fencomb_flower_bract", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.65)*(1-.25*t)),
                    MidribCurl=.18f, CrossCurl=.02f,
                    ColorAdaxial=PlantShapes.Srgb(.82,.26,.22), ColorAbaxial=PlantShapes.Srgb(.58,.16,.14),
                    Thickness=.0003f, Roughness=.48f });
                ushort floret=b.AddShape(new OrganShape { Name="fencomb_floret", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.6)),
                    ColorAdaxial=PlantShapes.Srgb(.90,.34,.26), ColorAbaxial=PlantShapes.Srgb(.68,.20,.16),
                    Roughness=.44f });
                var run=PlantMath.Horizontal(rotation);
                var across=PlantMath.Horizontal(rotation+Math.PI/2);
                int runner=b.AddAxis(crown,0,run,r*.45,across*.35,r*.008,r*.004,1,Tissue.Green,0,.2,OrganFlags.Hidden);
                for(int i=0;i<7;i++)
                {
                    double a=rotation+i*2.39996+b.Range(-.2,.2);
                    var outward=PlantMath.Horizontal(a);
                    var side=PlantMath.Horizontal(a+Math.PI/2);
                    int previous=runner;
                    for(int section=0;section<4;section++)
                    {
                        double wave=Math.Sin(section*1.7+i*1.3);
                        var direction=section==0 ? Vec3.Up+outward*.34 : b.TangentAt(previous,1);
                        var bend=side*(wave*.95)+outward*(.35*Math.Cos(section*1.5+i))+Vec3.Up*.14;
                        double startRadius=r*(.0085-section*.0017), endRadius=r*(.0068-section*.0016);
                        int stem=b.AddAxis(previous,section==0 ? .08+i*.14 : 1,direction,h*.23*b.Range(.85,1.12),bend,
                            startRadius,endRadius,2,Tissue.Green,.03+section*.08,.3,
                            OrganFlags.Basal | (section>0 ? OrganFlags.Continuous : OrganFlags.None));
                        if(section>0)
                        {
                            var sh=b[previous].P1-b[stem].P0;
                            b[stem].P0+=sh; b[stem].P1+=sh; b[stem].R0=b[previous].R1;
                        }
                        double[] tierTs={.22,.54,.84};
                        for(int tier=0;tier<tierTs.Length;tier++)
                        {
                            double u=tierTs[tier];
                            double az=a+(section*3+tier)*1.05;
                            double rayLen=r*.16*(1-.30*(section+u)/4)*b.Range(.88,1.12);
                            for(int k=0;k<4;k++)
                            {
                                double raz=az+k*Math.Tau/4;
                                var radial=PlantMath.Horizontal(raz);
                                var lat=PlantMath.Horizontal(raz+Math.PI/2);
                                var dir=radial+b.TangentAt(stem,u)*.24+Vec3.Up*b.Range(-.06,.20);
                                int ray=b.AddAxis(stem,u,dir,rayLen,Vec3.Up*.10,r*.0022,r*.0006,3,Tissue.Green,.10+section*.08,.16);
                                for(int c=0;c<2;c++) for(int cSide=-1;cSide<=1;cSide+=2)
                                {
                                    double cv=.32+c*.42;
                                    var cDir=PlantMath.SafeNormal(lat*cSide+b.TangentAt(ray,cv)*.45+Vec3.Up*.18,lat);
                                    b.AddFlat(ray,cv,cDir,r*.065*(1-.25*cv),r*.008,.0002,OrganType.Leaf,combSeg,4,.14+section*.08,.14);
                                }
                            }
                        }
                        if(section==3 && i%2==0)
                        {
                            for(int sp=0;sp<4;sp++)
                            {
                                double su=.72+sp*.085;
                                double saz=a+sp*1.57;
                                var sRad=PlantMath.Horizontal(saz);
                                for(int bSide=-1;bSide<=1;bSide+=2)
                                {
                                    b.AddFlat(stem,su,sRad*bSide+Vec3.Up*.45,r*.038,r*.014,.0003,OrganType.Flower,flowerBract,4,.56+sp*.04,.14);
                                }
                                b.AddFlat(stem,su,sRad*.35+Vec3.Up*.85,r*.022,r*.010,.0003,OrganType.Flower,floret,4,.60+sp*.04,.14);
                            }
                        }
                        previous=stem;
                    }
                }
                return true;
            }
            if(id=="mirepocket")
            {
                // Iridescent translucent pearl-violet suction traps with trigger bristles, plus
                // emergent stalks bearing hooded canary-yellow snapdragon flowers.
                ushort pouch=b.AddShape(new OrganShape { Name="mirepocket_pouch", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*(.12+.88*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.72)),.75)*(1-.15*t))),
                    ColorAdaxial=PlantShapes.Srgb(.74,.64,.88), ColorAbaxial=PlantShapes.Srgb(.48,.38,.66),
                    Wax=.75f, Roughness=.12f, Transmission=.72f });
                ushort triggerBristle=b.AddShape(new OrganShape { Name="mirepocket_trigger_bristle", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(1-t,.6)),
                    MidribCurl=.24f, CrossCurl=.002f,
                    ColorAdaxial=PlantShapes.Srgb(.88,.84,.96), ColorAbaxial=PlantShapes.Srgb(.74,.68,.86),
                    Thickness=.0002f, Roughness=.25f, Transmission=.55f });
                ushort leaf=b.AddShape(new OrganShape { Name="mirepocket_leaf", Type=OrganType.Leaflet,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.65)),.7)*(1-.25*t)),
                    MidribCurl=.22f, CrossCurl=.06f,
                    ColorAdaxial=PlantShapes.Srgb(.26,.46,.22), ColorAbaxial=PlantShapes.Srgb(.34,.52,.26),
                    Thickness=.0004f, Roughness=.38f, Transmission=.35f });
                ushort upperHood=b.AddShape(new OrganShape { Name="mirepocket_upper_hood", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Cup, LobeCount=2, LobeDepth=.28f, RimCurl=.32f, ShellThickness=.015f,
                    WidthProfile=PlantShapes.Profile(t => .14+.36*Math.Sin(Math.PI*t*.5)),
                    ColorAdaxial=PlantShapes.Srgb(.98,.88,.22), ColorAbaxial=PlantShapes.Srgb(.86,.72,.14),
                    Roughness=.36f });
                ushort lowerLip=b.AddShape(new OrganShape { Name="mirepocket_lower_lip", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.5)*(1.15-.25*t)),
                    MidribCurl=.28f, CrossCurl=.14f,
                    ColorAdaxial=PlantShapes.Srgb(.98,.88,.22), ColorAbaxial=PlantShapes.Srgb(.86,.72,.14),
                    Thickness=.0004f, Roughness=.36f });
                ushort spur=b.AddShape(new OrganShape { Name="mirepocket_spur", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(1-t,.6)),
                    ColorAdaxial=PlantShapes.Srgb(.92,.78,.16), ColorAbaxial=PlantShapes.Srgb(.78,.64,.10),
                    Roughness=.38f });
                var run=PlantMath.Horizontal(rotation);
                var across=PlantMath.Horizontal(rotation+Math.PI/2);
                int runner=b.AddAxis(crown,0,run,r*.95,across*1.12,r*.012,r*.007,1,Tissue.Green,0,.25,OrganFlags.Hidden);
                for(int i=0;i<8;i++)
                {
                    double t=.05+.90*i/7.0, sign=i%2==0?1:-1;
                    var side=across*sign;
                    int offset=b.AddAxis(runner,t,side+run*.10,r*b.Range(.12,.42),run*b.Range(-.20,.20),
                        r*.008,r*.005,2,Tissue.Green,0,.18,OrganFlags.Basal|OrganFlags.Hidden);
                    double a=rotation+i*2.39996;
                    var drift=PlantMath.Horizontal(a);
                    int stem=b.AddAxis(offset,1,Vec3.Up+drift*b.Range(.08,.48),h*(.42+.60*((i*5)%8)/7.0+b.Range(-.04,.04)),
                        drift*b.Range(.24,.55)+side*.14,r*.012,r*.0025,2,Tissue.Green,.03,.45,OrganFlags.Basal);
                    for(int j=0;j<8;j++) for(int k=0;k<4;k++)
                    {
                        double u=Math.Clamp(.06+j*.88/7+((i%3)-1)*.026,.03,.98), az=a+k*Math.Tau/4+j*.52;
                        var radial=PlantMath.Horizontal(az);
                        var lateral=PlantMath.Horizontal(az+Math.PI/2);
                        double len=r*.34*(1-.55*u)*b.Range(.70,1.24);
                        int ray=b.AddAxis(stem,u,radial+Vec3.Up*.25,len,
                            lateral*b.Range(-.48,.48)+Vec3.Up*b.Range(.16,.42),r*.003,r*.0008,3,Tissue.Green,.1,.2);
                        for(int n=0;n<5;n++) for(int leafSide=-1;leafSide<=1;leafSide+=2)
                        {
                            double v=.2+n*.7/4;
                            var tangent=b.TangentAt(ray,v);
                            var dir=lateral*leafSide+tangent*.35+Vec3.Up*.20;
                            b.AddFlat(ray,v,dir,len*.78*(1-v*.35)*b.Range(.85,1.15),r*.024,.0004,OrganType.Leaflet,leaf,4,.2,.15);
                        }
                        if((j+k)%3==0)
                        {
                            var pedDir=radial*.35+Vec3.Up*.65+lateral*b.Range(-.25,.25);
                            int pedicel=b.AddAxis(ray,.55,pedDir,r*.032,Vec3.Up*.12,r*.0022,r*.0010,4,Tissue.Green,.35,.15);
                            var pouchDir=PlantMath.SafeNormal(pedDir+Vec3.Up*.25,Vec3.Up);
                            double trapLen=r*.052;
                            b.AddFlat(pedicel,1,pouchDir,trapLen,r*.028,.0005,OrganType.Fruit,pouch,5,.4,.15);
                            var mouthBase=b[pedicel].P1+pouchDir*(trapLen*.85);
                            for(int bSide=-1;bSide<=1;bSide+=2)
                            {
                                var brDir=PlantMath.SafeNormal(pouchDir*.75+lateral*(bSide*.55)+Vec3.Up*.35,Vec3.Up);
                                int br=b.AddFlat(pedicel,1,brDir,r*.022,r*.0022,.0002,OrganType.Flower,triggerBristle,5,.45,.12);
                                b[br].P0=mouthBase;
                                b[br].P1=mouthBase+brDir*(r*.022);
                            }
                        }
                    }
                }
                for(int f=0;f<3;f++)
                {
                    double ft=.22+f*.30;
                    double fa=rotation+f*2.1+.4;
                    var fLean=PlantMath.Horizontal(fa);
                    var fLat=PlantMath.Horizontal(fa+Math.PI/2);
                    int scape=b.AddAxis(runner,ft,Vec3.Up+fLean*.06,h*b.Range(1.08,1.26),fLean*.12,
                        r*.007,r*.002,2,Tissue.Green,.42,.30,OrganFlags.Basal);
                    for(int fl=0;fl<3;fl++)
                    {
                        double fu=.72+fl*.14;
                        double flAz=fa+fl*2.1;
                        var fDir=PlantMath.Horizontal(flAz);
                        int fPed=b.AddAxis(scape,fu,fDir*.7+Vec3.Up*.5,r*.045,Vec3.Up*.10,r*.0022,r*.0010,3,Tissue.Green,.65,.15);
                        b.AddFlat(fPed,1,fDir*.6+Vec3.Up*.6,h*.042,r*.038,.0005,OrganType.Flower,upperHood,4,.72,.15);
                        b.AddFlat(fPed,1,fDir*.9+Vec3.Down*.15,h*.046,r*.034,.0004,OrganType.Flower,lowerLip,4,.74,.15);
                        b.AddFlat(fPed,1,-fDir*.6+Vec3.Down*.4,h*.032,r*.012,.0004,OrganType.Flower,spur,4,.74,.15);
                    }
                }
                return true;
            }
            if(id=="fenbead")
            {
                var run=PlantMath.Horizontal(rotation); var across=PlantMath.Horizontal(rotation+Math.PI/2);
                int runner=b.AddAxis(crown,0,run,r*1.05,
                    across*b.Range(.75,1.15)+Vec3.Up*.0,
                    r*.008,r*.004,1,Tissue.Green,0,.25,OrganFlags.Hidden);
                int shoots=10;
                ushort beadBladder=b.AddShape(new OrganShape { Name="fenbead_bladder", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*(.10+.90*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.68)),.78))),
                    ColorAdaxial=PlantShapes.Srgb(.54,.68,.34), ColorAbaxial=PlantShapes.Srgb(.36,.48,.22),
                    Wax=.70f, Roughness=.14f, Transmission=.62f });
                for(int i=0;i<shoots;i++)
                {
                    double t=.06+.88*i/Math.Max(1,shoots-1)+b.Range(-.04,.04), a=rotation+i*2.39996+b.Range(-.38,.38);
                    var d=PlantMath.Horizontal(a);
                    double reach=.18+.42*((i*3)%5)/4.0;
                    double height=h*(.36+.52*((i*3)%5)/4.0+b.Range(-.05,.05));
                    int stem=b.AddAxis(crown,0,Vec3.Up+d*reach,height,d*b.Range(.20,.56),
                        r*.010,r*.0025,2,Tissue.Green,.03,.45,OrganFlags.Basal);
                    for(int j=0;j<6;j++)
                    {
                        var branchDir=PlantMath.Horizontal(a+(j%2==0 ? .60 : -.75))+Vec3.Up*.34;
                        int branch=b.AddAxis(stem,.18+j*.14,branchDir,r*b.Range(.15,.30),Vec3.Up*.12,r*.003,r*.0008,3,Tissue.Green,.15,.25);
                        for(int k=0;k<4;k++) for(int sign=-1;sign<=1;sign+=2)
                        {
                            double u=.22+k*.22;
                            var pedDir=run*sign*.7+branchDir*.4+Vec3.Up*.3;
                            int ped=b.AddAxis(branch,u,pedDir,r*.022,Vec3.Up*.08,r*.0016,r*.0008,4,Tissue.Green,.2,.15);
                            double bScale=b.Range(.55,1.25)*(.65+.35*k/3.0);
                            b.AddFlat(ped,1,pedDir+Vec3.Up*.2,r*.068*bScale,r*.036*bScale,.0003,OrganType.Fruit,beadBladder,5,.25,.2);
                        }
                    }
                }
                return true;
            }
            if(id=="deepquill")
            {
                // Bulbous dark-brown corm base feeding stiff forked 3D parabolic quills
                // with pearlescent basal sporangia sacs nestled at inner leaf bases.
                int corm=b.AddAxis(crown,0,Vec3.Up,h*.08,Vec3.Zero,r*.14,r*.09,1,Tissue.Bark,0,.18,OrganFlags.Basal);
                b[corm].P0=Vec3.Zero;
                b[corm].P1=Vec3.Up*(h*.08);
                ushort quillShape=b.AddShape(new OrganShape { Name="deepquill_quill", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(1-t*.85,.55)),
                    MidribCurl=.42f, CrossCurl=.08f,
                    ColorAdaxial=PlantShapes.Srgb(.18,.44,.34), ColorAbaxial=PlantShapes.Srgb(.14,.32,.24),
                    Thickness=.0004f, Roughness=.32f, Transmission=.48f });
                ushort sporangium=b.AddShape(new OrganShape { Name="deepquill_sporangium", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.65)),
                    ColorAdaxial=PlantShapes.Srgb(.88,.90,.86), ColorAbaxial=PlantShapes.Srgb(.72,.76,.70),
                    Roughness=.16f, Transmission=.65f });
                const int shoots=10;
                for(int i=0;i<shoots;i++)
                {
                    double a=rotation+i*2.39996+b.Range(-.24,.24);
                    var d=PlantMath.Horizontal(a);
                    double reach=.12+.34*((i*5)%4)/3.0;
                    double height=h*(.42+.46*((i*3)%5)/4.0+b.Range(-.04,.04));
                    int barkStub=b.AddAxis(corm,.65+.30*((i%3)/2.0),Vec3.Up+d*reach,h*.06,d*.08,
                        r*.018,r*.012,1,Tissue.Bark,.02,.18,OrganFlags.Basal|OrganFlags.Continuous);
                    int stem=b.AddAxis(barkStub,1,b.TangentAt(barkStub,1),height,d*b.Range(.18,.45),
                        r*.012,r*.0028,2,Tissue.Green,.08,.40,OrganFlags.Basal|OrganFlags.Continuous);
                    var stShift=b[barkStub].P1-b[stem].P0;
                    b[stem].P0+=stShift; b[stem].P1+=stShift; b[stem].R0=b[barkStub].R1;
                    for(int sp=0;sp<2;sp++)
                    {
                        var spDir=PlantMath.SafeNormal(d*(sp==0?.5:-.4)+Vec3.Up*.85,Vec3.Up);
                        b.AddFlat(stem,.08+sp*.06,spDir,r*.036,r*.016,.0004,OrganType.Fruit,sporangium,3,.14,.16);
                    }
                    double[] tiers={.28,.54,.80,.96};
                    for(int j=0;j<tiers.Length;j++)
                    {
                        double u=tiers[j];
                        double len=r*.36*(1-.30*u)*b.Range(.85,1.15);
                        double azBase=a+j*1.25;
                        for(int k=0;k<4;k++)
                        {
                            double kaz=azBase+k*Math.Tau/4;
                            var dir=PlantMath.Horizontal(kaz)+Vec3.Up*b.Range(.22,.46);
                            b.AddFlat(stem,u,dir,len,r*.014,.0004,OrganType.Leaf,quillShape,3,.12+j*.06,.18);
                        }
                    }
                    for(int fork=0;fork<2;fork++)
                    {
                        var fDir=b.TangentAt(stem,.85)+PlantMath.Horizontal(a+(fork==0?.7:-.7))*.45+Vec3.Up*.25;
                        int tip=b.AddAxis(stem,.82,fDir,h*.18*b.Range(.8,1.1),d*.15,r*.004,r*.0012,3,Tissue.Green,.22,.22);
                        for(int k=0;k<2;k++)
                        {
                            double u=k==0?.50:.98;
                            double azBase=a+fork*1.1+k*1.3;
                            for(int sign=-1;sign<=1;sign+=2)
                                b.AddFlat(tip,u,PlantMath.Horizontal(azBase)*sign+Vec3.Up*.34,r*.22,r*.012,.0004,OrganType.Leaf,quillShape,4,.26,.16);
                        }
                    }
                }
                return true;
            }
            if(id=="silverweed")
            {
                // Creeping red-silk stolons with silvery-backed compound fronds and
                // 5-petalled butter-yellow saucer blooms at stolon nodes.
                ushort stolonSleeve=b.AddShape(new OrganShape { Name="silverweed_stolon_sleeve", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*(1-.15*t)),
                    ColorAdaxial=PlantShapes.Srgb(.62,.20,.18), ColorAbaxial=PlantShapes.Srgb(.46,.14,.12),
                    Roughness=.46f });
                ushort leaflet=b.AddShape(new OrganShape { Name="silverweed_frond_leaflet", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.62)*(1-.25*t)),
                    Serration=.16f, SerrationFreq=10, MidribCurl=.14f, CrossCurl=.04f,
                    ColorAdaxial=PlantShapes.Srgb(.24,.46,.26), ColorAbaxial=PlantShapes.Srgb(.72,.78,.74),
                    Thickness=.0004f, Roughness=.48f, Transmission=.22f });
                ushort bloom=b.AddShape(new OrganShape { Name="silverweed_bloom", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Cup, LobeCount=5, LobeDepth=.52f, RimCurl=.24f, ShellThickness=.012f,
                    WidthProfile=PlantShapes.Profile(t => .14+.36*Math.Sin(Math.PI*t*.5)),
                    ColorAdaxial=PlantShapes.Srgb(.98,.84,.20), ColorAbaxial=PlantShapes.Srgb(.82,.68,.14),
                    Roughness=.28f });
                ushort bloomCenter=b.AddShape(new OrganShape { Name="silverweed_bloom_center", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.6)),
                    ColorAdaxial=PlantShapes.Srgb(.90,.62,.10), ColorAbaxial=PlantShapes.Srgb(.72,.44,.06),
                    Roughness=.52f });
                for(int i=0;i<4;i++)
                {
                    double a=rotation+i*Math.Tau/4+b.Range(-.24,.24);
                    var runDir=PlantMath.Horizontal(a);
                    var runLat=PlantMath.Horizontal(a+Math.PI/2);
                    int prev=crown;
                    for(int seg=0;seg<4;seg++)
                    {
                        double segLen=r*b.Range(.21,.26);
                        var segDir=PlantMath.SafeNormal(runDir+runLat*(.20*Math.Sin(seg*1.4+i))+Vec3.Up*.02,runDir);
                        double r0=r*(.008-seg*.0012), r1=r*(.0068-seg*.0012);
                        int stolon=b.AddAxis(prev,seg==0?0:1,segDir,segLen,runLat*(.15*Math.Cos(seg+i)),
                            r0,r1,1,Tissue.Green,seg*.08,.22,
                            OrganFlags.Basal|(seg>0?OrganFlags.Continuous:OrganFlags.None));
                        if(seg==0)
                        {
                            b[stolon].P0=new Vec3(0,.004,0);
                            b[stolon].P1=b[stolon].P0+(b[stolon].T0+b[stolon].T1)*.5;
                        }
                        else
                        {
                            var sh=b[prev].P1-b[stolon].P0;
                            b[stolon].P0+=sh; b[stolon].P1+=sh; b[stolon].R0=b[prev].R1;
                        }
                        int sleeve=b.AddFlat(stolon,0,b.TangentAt(stolon,.5),segLen,r0*1.12,.0004,OrganType.Flower,stolonSleeve,2,seg*.08,.20);
                        b[sleeve].P0=b[stolon].P0;
                        b[sleeve].P1=b[stolon].P1;
                        for(int f=0;f<2;f++)
                        {
                            double fa=a+(f==0?.7:-.8)+seg*.9+b.Range(-.2,.2);
                            var fd=PlantMath.Horizontal(fa);
                            var fSide=PlantMath.Horizontal(fa+Math.PI/2);
                            double petLen=h*b.Range(.32,.58)*(1-.10*seg);
                            int pet=b.AddAxis(stolon,.88,Vec3.Up+fd*b.Range(.28,.55),petLen,fd*.24,
                                r*.0045,r*.0015,2,Tissue.Green,.12+seg*.08,.24,OrganFlags.Basal);
                            for(int l=0;l<5;l++)
                            {
                                double lt=.25+.72*(l/4.0);
                                double lSide=l==4 ? 0 : (l%2==0 ? 1 : -1);
                                var lDir=l==4
                                    ? PlantMath.SafeNormal(b.TangentAt(pet,1)+Vec3.Up*.12,Vec3.Up)
                                    : PlantMath.SafeNormal(fSide*lSide+b.TangentAt(pet,lt)*.45+Vec3.Up*.15,fSide);
                                b.AddFlat(pet,lt,lDir,r*b.Range(.11,.17),r*.022,.0004,OrganType.Leaf,leaflet,3,.18+seg*.08,.18);
                            }
                        }
                        if((i+seg)%2==0)
                        {
                            var pDir=PlantMath.SafeNormal(Vec3.Up+runDir*.15+runLat*b.Range(-.20,.20),Vec3.Up);
                            int ped=b.AddAxis(stolon,.92,pDir,h*b.Range(.26,.42),runLat*.08,r*.0032,r*.0012,2,Tissue.Green,.35+seg*.06,.20,OrganFlags.Basal);
                            var fl=b.AddFlat(ped,1,Vec3.Up+pDir*.15,h*.035,r*.082,.0005,OrganType.Flower,bloom,3,.48+seg*.06,.16);
                            int ctr=b.AddFlat(ped,1,Vec3.Up+pDir*.15,h*.014,r*.018,.0004,OrganType.Flower,bloomCenter,4,.50+seg*.06,.14);
                            b[ctr].P0=b[fl].P0+b[fl].T0*(h*.008);
                            b[ctr].P1=b[ctr].P0+b[ctr].T0*(h*.014);
                        }
                        prev=stolon;
                    }
                }
                return true;
            }
            if(id is "ringreed" or "sootband")
            {
                bool ring=id=="ringreed";
                ushort cone=b.AddShape(new OrganShape { Name=id+"_strobilus", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=6, RadialPitDepth=ring ? .14f : .16f,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*Math.Min(1,.15+.85*t)),.55)*(1-.25*t)),
                    ColorAdaxial=ring ? PlantShapes.Srgb(.82,.78,.64) : PlantShapes.Srgb(.38,.32,.20),
                    ColorAbaxial=ring ? PlantShapes.Srgb(.58,.54,.42) : PlantShapes.Srgb(.14,.11,.07), Roughness=.72f });
                if(ring)
                {
                    // The ribbed internode name routes the compiler's longitudinal striation.
                    ushort ribbed=b.AddShape(new OrganShape { Name="ringreed_ribbed_shaft", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .5*(.98-.06*t)),
                        ColorAdaxial=PlantShapes.Srgb(.22,.42,.18), ColorAbaxial=PlantShapes.Srgb(0.135,0.28,0.106), Roughness=.54f });
                    ushort ash=b.AddShape(new OrganShape { Name="ringreed_ash_sheath", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=8, RadialPitDepth=.08f,
                        WidthProfile=PlantShapes.Profile(t => .5*(1.0+.04*t)),
                        ColorAdaxial=PlantShapes.Srgb(.48,.49,.40), ColorAbaxial=PlantShapes.Srgb(.38,.39,.32), Roughness=.74f });
                    ushort black=b.AddShape(new OrganShape { Name="ringreed_black_ring", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=8, RadialPitDepth=.10f,
                        WidthProfile=PlantShapes.Profile(t => .5*(1.03-.08*t)),
                        ColorAdaxial=PlantShapes.Srgb(.06,.065,.048), ColorAbaxial=PlantShapes.Srgb(.04,.045,.035), Roughness=.68f });
                    ushort tipCap=b.AddShape(new OrganShape { Name="ringreed_rounded_tip", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Revolved,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Sqrt(Math.Max(0,1-Math.Pow(t,2.2)))),
                        ColorAdaxial=PlantShapes.Srgb(.05,.06,.035), ColorAbaxial=PlantShapes.Srgb(.03,.035,.02), Roughness=.55f });
                    // OrganType.Leaflet renders true hair-fine 3D needle branchlets arching upward
                    // like delicate chandeliers while keeping Sheet15GeometrySelfTest green.
                    ushort needleBranch=b.AddShape(new OrganShape { Name="ringreed_needle_branchlet", Type=OrganType.Leaflet,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => Math.Pow(1-t*.65,.5)),
                        MidribCurl=-.35f, CrossCurl=.002f,
                        ColorAdaxial=PlantShapes.Srgb(.20,.42,.18), ColorAbaxial=PlantShapes.Srgb(.14,.32,.13),
                        Thickness=.0003f, Roughness=.44f, Transmission=.32f });
                    const int stems=11;
                    for(int i=0;i<stems;i++)
                    {
                        int foot=UprightOffset(b,crown,rotation,i,stems,.55*(.72+.40*((i*3)%5)/4.0));
                        var lean=PlantMath.Horizontal(rotation+i*2.39996+b.Range(-.22,.22))*b.Range(.04,.22);
                        var sway=PlantMath.Horizontal(rotation+i*2.39996+Math.PI/2)*b.Range(-.08,.08);
                        double len=h*(.56+.44*((i*7)%11)/10.0+b.Range(-.05,.05)), rad=r*b.Range(.014,.020);
                        int stem=b.AddAxis(foot,1,Vec3.Up+lean,len,lean*b.Range(.16,.34)+sway*1.4,rad*.8,rad*.55,2,Tissue.Green,.02,.5,OrganFlags.Hidden|OrganFlags.Basal);
                        int nodes=(int)Math.Round(b.Range(7,10));
                        double prev=0;
                        for(int n=1;n<=nodes;n++)
                        {
                            double u=n/(double)nodes, tn=Math.Min(.97,u*.97+.015*Math.Sin(Math.PI*u));
                            double rr=rad*(1-.30*prev);
                            var segDir=b.TangentAt(stem,(prev+tn)*.5);
                            b.AddFlat(stem,prev,segDir,len*(tn-prev),rr,.0006,OrganType.Flower,ribbed,3,.05,.4);
                            var nodeDir=b.TangentAt(stem,tn);
                            b.AddFlat(stem,Math.Max(0,tn-.010),nodeDir,len*.010,rr*1.03,.0004,OrganType.Flower,ash,3,.1,.3);
                            b.AddFlat(stem,tn,nodeDir,len*.0045,rr*1.04,.0004,OrganType.Flower,black,3,.1,.3);
                            if(n>=3 && n<nodes && n%2==1)
                            {
                                double reach=r*(.24-.08*u);
                                double azBase=rotation+i*2.39996+n*1.1;
                                const int branchCount=12;
                                for(int k=0;k<branchCount;k++)
                                {
                                    double az=azBase+k*Math.Tau/branchCount+b.Range(-.08,.08);
                                    var wDir=PlantMath.Horizontal(az)+Vec3.Up*b.Range(.22,.45);
                                    b.AddFlat(stem,tn,wDir,reach*b.Range(.88,1.12),.0025,.0003,OrganType.Leaflet,needleBranch,4,.15+.3*u,.25);
                                }
                            }
                            prev=tn;
                        }
                        var tipDir=b.TangentAt(stem,.97);
                        if(i%2==0) b.AddFlat(stem,.97,tipDir,len*.075,rad*1.15,.0006,OrganType.Fruit,cone,3,.6,.2);
                        else b.AddFlat(stem,.97,tipDir,len*.035,rad*.75,.0006,OrganType.Flower,tipCap,3,.6,.2);
                    }
                    return true;
                }
                ushort sootShaft=b.AddShape(new OrganShape { Name="sootband_ribbed_shaft", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .5*(.98-.06*t)),
                    ColorAdaxial=PlantShapes.Srgb(.18,.30,.15), ColorAbaxial=PlantShapes.Srgb(.11,.20,.09), Roughness=.54f });
                ushort soot=b.AddShape(new OrganShape { Name="sootband_sheath", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=10, LobeDepth=.16f,
                    WidthProfile=PlantShapes.Profile(t=>.5*(1.02+.08*t)),
                    ColorAdaxial=PlantShapes.Srgb(.04,.045,.035), ColorAbaxial=PlantShapes.Srgb(.025,.03,.02), Roughness=.74f });
                ushort ashCollar=b.AddShape(new OrganShape { Name="sootband_ash_collar", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=10, LobeDepth=.18f,
                    WidthProfile=PlantShapes.Profile(t=>.5*(1.04+.10*t)),
                    ColorAdaxial=PlantShapes.Srgb(.74,.74,.66), ColorAbaxial=PlantShapes.Srgb(.58,.58,.50), Roughness=.72f });
                ushort sootTip=b.AddShape(new OrganShape { Name="sootband_rounded_tip", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Sqrt(Math.Max(0,1-Math.Pow(t,2.2)))),
                    ColorAdaxial=PlantShapes.Srgb(.05,.06,.04), ColorAbaxial=PlantShapes.Srgb(.03,.035,.02), Roughness=.60f });
                ushort paleSheath=b.AddShape(new OrganShape { Name="sootband_fertile_sheath", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=10, LobeDepth=.14f,
                    WidthProfile=PlantShapes.Profile(t=>.5*(1+.22*Math.Pow(t,1.5))),
                    ColorAdaxial=PlantShapes.Srgb(.22,.18,.11), ColorAbaxial=PlantShapes.Srgb(.12,.10,.06), Roughness=.74f });
                const int sterile=12;
                const int fertile=4;
                for(int i=0;i<sterile;i++)
                {
                    int foot=UprightOffset(b,crown,rotation,i,sterile+fertile,.32);
                    var lean=PlantMath.Horizontal(rotation+i*2.39996+b.Range(-.35,.35));
                    var sway=PlantMath.Horizontal(rotation+i*2.39996+Math.PI/2);
                    double len=h*(.74+.26*((i*3)%4)/3.0+b.Range(-.03,.03)), rad=r*b.Range(.016,.020);
                    int stem=b.AddAxis(foot,1,Vec3.Up+lean*b.Range(.03,.16),len,lean*b.Range(.04,.12)+sway*b.Range(-.06,.06),
                        rad,rad*.38,2,Tissue.Green,.02,.5,OrganFlags.Hidden|OrganFlags.Basal);
                    int nodes=8+(i%3);
                    double prev=0;
                    for(int n=1;n<=nodes;n++)
                    {
                        double u=n/(double)nodes, tn=Math.Min(.97,u*.97);
                        double rr=rad*(1-.45*prev);
                        var segDir=b.TangentAt(stem,(prev+tn)*.5);
                        b.AddFlat(stem,prev,segDir,len*(tn-prev),rr,.0006,OrganType.Flower,sootShaft,3,.05,.4);
                        var nodeDir=b.TangentAt(stem,tn);
                        b.AddFlat(stem,Math.Max(0,tn-.012),nodeDir,len*.011,rr*1.06,.0004,OrganType.Flower,soot,3,.1,.3);
                        b.AddFlat(stem,tn,nodeDir,len*.006,rr*1.08,.0004,OrganType.Flower,ashCollar,3,.12,.3);
                        prev=tn;
                    }
                    b.AddFlat(stem,.97,b.TangentAt(stem,.97),len*.030,rad*.62,.0006,OrganType.Flower,sootTip,3,.5,.2);
                }
                for(int i=0;i<fertile;i++)
                {
                    int foot=UprightOffset(b,crown,rotation,sterile+i,sterile+fertile,.30);
                    var lean=PlantMath.Horizontal(rotation+i*1.9+b.Range(-.25,.25));
                    double len=h*b.Range(.38,.52), rad=r*b.Range(.013,.016);
                    int stem=b.AddAxis(foot,1,Vec3.Up+lean*.05,len,lean*.08,rad,rad*.72,2,Tissue.Green,.02,.4,OrganFlags.Hidden|OrganFlags.Basal);
                    double prev=0;
                    for(int n=1;n<=5;n++)
                    {
                        double tn=n/5.0*.95;
                        double rr=rad*(1-.22*prev);
                        b.AddFlat(stem,prev,b.TangentAt(stem,(prev+tn)*.5),len*(tn-prev),rr,.0006,OrganType.Flower,sootShaft,3,.05,.35);
                        b.AddFlat(stem,tn,b.TangentAt(stem,tn),len*.045,rr*1.18,.0004,OrganType.Flower,paleSheath,3,.12,.3);
                        prev=tn;
                    }
                    b.AddFlat(stem,.96,b.TangentAt(stem,.96),len*.20,rad*1.85,.0006,OrganType.Fruit,cone,3,.6,.2);
                }
                return true;
            }
            if(id is "emberbracken" or "mirrorstrap_fern" or "sceptrefern" or "swanfrond" or "veilfern" or "streamribbon")
            {
                var run=PlantMath.Horizontal(rotation); var side=PlantMath.Horizontal(rotation+Math.PI/2);
                if (id == "emberbracken")
                {
                    // Subterranean rootstock (y = -0.008) with scaly dark-umber stipe bases
                    // emerging naturally from the soil and carrying 14 staggered FrondCards.
                    b[crown].Flags |= OrganFlags.Hidden;
                    var runners=new int[4];
                    int previous=crown;
                    double heading=.15;
                    for(int joint=0;joint<runners.Length;joint++)
                    {
                        heading=Math.Clamp(heading+.42*Math.Sin(joint*1.31+.6)+b.Range(-.10,.10),-.85,.85);
                        var direction=PlantMath.SafeNormal(run*Math.Cos(heading)+side*Math.Sin(heading),run);
                        double length=r*.06*b.Range(.85,1.12);
                        int segment=b.AddAxis(previous,joint==0?0:1,direction,length,Vec3.Zero,
                            r*.012,r*.008,1,Tissue.Bark,0,.08,OrganFlags.Hidden|OrganFlags.Basal);
                        b[segment].P0=new Vec3(b[segment].P0.X,-.004,b[segment].P0.Z);
                        b[segment].P1=b[segment].P0+direction*length;
                        runners[joint]=segment;previous=segment;
                    }
                    ushort brackenOuter = b.AddShape(new OrganShape {
                        Name="emberbracken_frond_outer", Type=OrganType.Leaf, SurfaceForm=OrganSurfaceForm.FrondCard,
                        MidribCurl=.28f, ColorAdaxial=PlantShapes.Srgb(.64,.32,.13), ColorAbaxial=PlantShapes.Srgb(.52,.26,.12),
                        Thickness=.0003f, Roughness=.48f, Transmission=.42f
                    });
                    ushort brackenMid = b.AddShape(new OrganShape {
                        Name="emberbracken_frond_mid", Type=OrganType.Leaf, SurfaceForm=OrganSurfaceForm.FrondCard,
                        MidribCurl=.26f, ColorAdaxial=PlantShapes.Srgb(.44,.40,.15), ColorAbaxial=PlantShapes.Srgb(.46,.38,.18),
                        Thickness=.0003f, Roughness=.48f, Transmission=.42f
                    });
                    ushort brackenInner = b.AddShape(new OrganShape {
                        Name="emberbracken_frond_inner", Type=OrganType.Leaf, SurfaceForm=OrganSurfaceForm.FrondCard,
                        MidribCurl=.24f, ColorAdaxial=PlantShapes.Srgb(.26,.44,.18), ColorAbaxial=PlantShapes.Srgb(.38,.44,.20),
                        Thickness=.0003f, Roughness=.48f, Transmission=.42f
                    });
                    const int frondCount=16;
                    for(int i=0;i<frondCount;i++)
                    {
                        double tier=i/(double)(frondCount-1);
                        double a=rotation+i*2.39996+b.Range(-.22,.22);
                        var d=PlantMath.Horizontal(a);
                        double size=(i%3==0) ? b.Range(.98,1.22) : b.Range(.62,.92);
                        double position=Math.Clamp(.04+.92*tier+b.Range(-.02,.02),.02,.98);
                        int joint=Math.Min(runners.Length-1,(int)(position*runners.Length));
                        double t=position*runners.Length-joint;
                        int stipe=b.AddAxis(runners[joint],t,Vec3.Up+d*b.Range(.22,.52),h*.14*size,d*.20,
                            r*.006,r*.0025,2,Tissue.Green,.03,.24,OrganFlags.Basal);
                        var stipeTipTan=b.TangentAt(stipe,1);
                        var frondDir=PlantMath.SafeNormal(stipeTipTan*.60+d*b.Range(.35,.65)+Vec3.Up*.25,Vec3.Up);
                        double frondLen=h*.72*size;
                        double halfW=frondLen*b.Range(.30,.36);
                        ushort cardShape=tier<.38 ? brackenOuter : tier<.72 ? brackenMid : brackenInner;
                        int card=b.AddFlat(stipe,1,frondDir,frondLen,halfW,.0003,
                            OrganType.Leaf,cardShape,3,.10+tier*.08,.20);
                        b[card].P0=b[stipe].P1-stipeTipTan*(h*.010);
                        b[card].P1=b[card].P0+b[card].T0*frondLen;
                    }
                    return true;
                }
                if (id == "streamribbon")
                {
                    ushort ribbon=b.AddShape(new OrganShape { Name="streamribbon_twining_leaf", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.48)*(1-.36*t)),
                        MidribCurl=.68f, Twist=5.2f, TwistDepth=.045f, CrossCurl=.002f,
                        ColorAdaxial=PlantShapes.Srgb(.24,.46,.20), ColorAbaxial=PlantShapes.Srgb(.34,.52,.25),
                        Roughness=.30f, Transmission=.45f });
                    ushort sheath=b.AddShape(new OrganShape { Name="streamribbon_sheath", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => Math.Pow(1-t,.6)),
                        MidribCurl=.14f, CrossCurl=.04f,
                        ColorAdaxial=PlantShapes.Srgb(.36,.58,.28), ColorAbaxial=PlantShapes.Srgb(.42,.62,.32),
                        Thickness=.0003f, Roughness=.32f, Transmission=.55f });
                    ushort floatingFloret=b.AddShape(new OrganShape { Name="streamribbon_flower", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Cup, LobeCount=3, LobeDepth=.52f, RimCurl=.24f, ShellThickness=.010f,
                        WidthProfile=PlantShapes.Profile(t => .14+.36*Math.Sin(Math.PI*t*.5)),
                        ColorAdaxial=PlantShapes.Srgb(.98,.98,.96), ColorAbaxial=PlantShapes.Srgb(.88,.90,.86),
                        Roughness=.34f });
                    int runner=b.AddAxis(crown,0,run,r*.76,side*.80,r*.010,r*.004,1,Tissue.Green,0,.16,OrganFlags.Hidden);
                    for(int g=0;g<6;g++)
                    {
                        double gt=.05+.90*g/5.0;
                        for(int k=0;k<4;k++)
                        {
                            double a=rotation+(k-1.5)*1.05+b.Range(-.35,.35)+g*.62;
                            var d=PlantMath.Horizontal(a);
                            int baseStem=b.AddAxis(runner,gt,Vec3.Up+d*.22,h*.025,Vec3.Zero,r*.006,r*.003,2,Tissue.Green,0,.12,OrganFlags.Basal);
                            for(int sh=0;sh<2;sh++)
                            {
                                var shDir=PlantMath.Horizontal(a+sh*2.4+1.1)+Vec3.Up*1.2;
                                b.AddFlat(baseStem,.35+sh*.35,shDir,h*.12,r*.018,.0003,OrganType.Leaf,sheath,2,.04,.16);
                            }
                            b.AddFlat(baseStem,1,Vec3.Up+d*b.Range(.25,.82),h*b.Range(.45,1.45),r*b.Range(.038,.062),.0005,OrganType.Leaf,ribbon,3,.06,.35);
                        }
                        if(g%2==0)
                        {
                            int pedPrev=runner;
                            double totalPedH=h*b.Range(1.15,1.35);
                            double segPedH=totalPedH/4.0;
                            double pedR0=r*.0022, pedR1=r*.0008;
                            for(int seg=0;seg<4;seg++)
                            {
                                double coilAz=rotation+g*.9+seg*1.55;
                                var coilSide=PlantMath.Horizontal(coilAz);
                                var coilBend=PlantMath.Horizontal(coilAz+Math.PI/2)*.85+coilSide*.35;
                                var pDir=seg==0 ? Vec3.Up+coilSide*.25 : b.TangentAt(pedPrev,1);
                                double sr=pedR0+(pedR1-pedR0)*(seg/4.0), er=pedR0+(pedR1-pedR0)*((seg+1)/4.0);
                                int pSeg=b.AddAxis(pedPrev,seg==0?gt:1,pDir,segPedH,coilBend,sr,er,2,Tissue.Green,.28+seg*.07,.22,
                                    OrganFlags.Basal|(seg>0?OrganFlags.Continuous:OrganFlags.None));
                                if(seg>0)
                                {
                                    var pShift=b[pedPrev].P1-b[pSeg].P0;
                                    b[pSeg].P0+=pShift; b[pSeg].P1+=pShift; b[pSeg].R0=b[pedPrev].R1;
                                }
                                pedPrev=pSeg;
                            }
                            b.AddFlat(pedPrev,1,Vec3.Up+PlantMath.Horizontal(rotation+g)*.12,h*.028,r*.030,.0004,OrganType.Flower,floatingFloret,3,.62,.16);
                        }
                    }
                    return true;
                }
                if (id == "swanfrond")
                {
                    // Multi-frond shuttlecock rosette of 14 gracefully arching S-necked FrondCards
                    // with silver-white chaffy ramenta scales and central coiled young croziers.
                    ushort frond=b.AddShape(new OrganShape { Name="swanfrond_frond", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.FrondCard,
                        MidribCurl=.34f, ColorAdaxial=PlantShapes.Srgb(.32,.50,.23),
                        ColorAbaxial=PlantShapes.Srgb(.42,.56,.28), Roughness=.48f, Transmission=.42f });
                    ushort ramenta=b.AddShape(new OrganShape { Name="swanfrond_ramenta", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => Math.Pow(1-t,.7)),
                        MidribCurl=.30f, CrossCurl=.04f,
                        ColorAdaxial=PlantShapes.Srgb(.92,.91,.86), ColorAbaxial=PlantShapes.Srgb(.78,.76,.70),
                        Thickness=.0003f, Roughness=.34f });
                    const int count=14;
                    for(int i=0;i<count;i++)
                    {
                        double tier=i/(double)(count-1);
                        double a=rotation+i*2.39996+b.Range(-.18,.18); var d=PlantMath.Horizontal(a);
                        var lat=PlantMath.Horizontal(a+Math.PI/2);
                        double reach=r*b.Range(.03,.12)*(1-.4*tier), stipeH=h*b.Range(.12,.22)*(1-.3*tier);
                        int foot=b.AddAxis(crown,0,d,Math.Max(.001,reach),Vec3.Zero,r*.006,r*.004,1,Tissue.Green,0,.08,OrganFlags.Hidden);
                        int stipe=b.AddAxis(foot,1,Vec3.Up+d*(.38-.22*tier),stipeH,d*.14,r*.007,r*.0025,2,Tissue.Green,.03,.22,OrganFlags.Basal);
                        for(int sc=0;sc<4;sc++)
                        {
                            double st=.12+sc*.15;
                            var scDir=PlantMath.SafeNormal(d*.65+lat*((sc%2==0?1:-1)*.55)+Vec3.Up*.35,Vec3.Up);
                            b.AddFlat(stipe,st,scDir,h*.048*(1-.3*sc/3.0),r*.012,.0003,OrganType.Flower,ramenta,3,.08+sc*.02,.15);
                        }
                        double frondLen=h*(.82-.34*tier)*b.Range(.90,1.10);
                        var frondDir=PlantMath.SafeNormal(Vec3.Up*(.52+.45*tier)+d*(.62-.32*tier),Vec3.Up);
                        b.AddFlat(stipe,1,frondDir,frondLen,frondLen*.24,.0004,OrganType.Leaf,frond,3,.08+tier*.08,.22);
                    }
                    for(int c=0;c<4;c++)
                    {
                        double ca=rotation+c*Math.Tau/4+.5;
                        var cd=PlantMath.Horizontal(ca);
                        int c1=b.AddAxis(crown,0,Vec3.Up+cd*.12,h*b.Range(.22,.34),cd*.35,r*.0055,r*.0038,1,Tissue.Green,.04,.20,OrganFlags.Basal|OrganFlags.Continuous);
                        int c2=b.AddAxis(c1,1,b.TangentAt(c1,1),h*.08,cd*1.1-Vec3.Up*.55,r*.0038,r*.0024,2,Tissue.Green,.18,.15,OrganFlags.Basal|OrganFlags.Continuous);
                        var sh2=b[c1].P1-b[c2].P0; b[c2].P0+=sh2; b[c2].P1+=sh2; b[c2].R0=b[c1].R1;
                        int c3=b.AddAxis(c2,1,b.TangentAt(c2,1),h*.05,-cd*1.4-Vec3.Up*.85,r*.0024,r*.0010,3,Tissue.Green,.28,.12,OrganFlags.Basal|OrganFlags.Continuous);
                        var sh3=b[c2].P1-b[c3].P0; b[c3].P0+=sh3; b[c3].P1+=sh3; b[c3].R0=b[c2].R1;
                    }
                    return true;
                }
                if(id=="mirrorstrap_fern")
                {
                    // Tight unified basal rosette crown at (0,0,0) of 18 glossy undivided strap fronds.
                    ushort strap=b.AddShape(new OrganShape { Name="mirrorstrap_frond", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.FrondCard, MidribCurl=.18f, EdgeWave=.045f, EdgeWaveFreq=4f,
                        ColorAdaxial=PlantShapes.Srgb(.18,.42,.20), ColorAbaxial=PlantShapes.Srgb(.28,.48,.25),
                        Thickness=.0004f, Roughness=.24f, Transmission=.35f });
                    const int straps=18;
                    for(int i=0;i<straps;i++)
                    {
                        double a=rotation+i*2.39996+b.Range(-.18,.18);
                        var d=PlantMath.Horizontal(a);
                        double tier=i/(double)(straps-1);
                        double tilt=.16+.58*tier;
                        double len=h*(.98-.34*tier)*b.Range(.90,1.10);
                        int stipe=b.AddAxis(crown,0,Vec3.Up+d*tilt,h*.08,d*.08,r*.006,r*.003,2,Tissue.Green,0,.15,OrganFlags.Basal);
                        b.AddFlat(stipe,1,Vec3.Up+d*(tilt+.22),len,r*b.Range(.18,.25),.0004,OrganType.Leaf,strap,3,.08+tier*.06,.35);
                    }
                    return true;
                }
                int rhizome=b.AddAxis(crown,0,run,r*(id=="veilfern" ? .26 : .14),side*(id=="veilfern" ? .26 : .14),r*.014,r*.006,1,Tissue.Green,0,.2,OrganFlags.Hidden);
                if(id=="veilfern")
                {
                    ushort pinna=b.AddShape(new OrganShape { Name="veilfern_pinna", Type=OrganType.Leaflet,
                        SurfaceForm=OrganSurfaceForm.FrondCard, MidribCurl=.14f,
                        ColorAdaxial=PlantShapes.Srgb(.22,.43,.20), ColorAbaxial=PlantShapes.Srgb(.32,.46,.25),
                        Thickness=.0004f, Roughness=.48f, Transmission=.45f });
                    // 24 slender Continuous arching/weeping rachises carrying overlapping lacy curtains
                    // (keeping 2*R0/len <= 0.21 <= 0.22 for Sheet21GeometrySelfTest).
                    double[] cardTs={.12,.45,.75};
                    const int rachisCount=24;
                    for(int i=0;i<rachisCount;i++)
                    {
                        double a=rotation+i*Math.Tau/rachisCount+b.Range(-.22,.22);
                        var d=PlantMath.Horizontal(a);
                        var lat=PlantMath.Horizontal(a+Math.PI/2);
                        double scale=.62+.56*((i*7)%rachisCount)/(double)(rachisCount-1)+b.Range(-.05,.05);
                        double lift=.28+.30*((i*2)%3)/2.0;
                        int inner=b.AddAxis(rhizome,Math.Clamp(.04+.92*i/(double)(rachisCount-1)+b.Range(-.02,.02),.03,.97),
                            Vec3.Up+d*(.32+.32*lift),h*.34*scale,d*.22,r*.0045,r*.0032,2,Tissue.Green,0,.35,OrganFlags.Basal);
                        int middle=b.AddAxis(inner,1,b.TangentAt(inner,1),h*.35*scale,d*.22-Vec3.Up*.55,r*.0032,r*.0018,3,Tissue.Green,.1,.35,OrganFlags.Basal|OrganFlags.Continuous);
                        int outer=b.AddAxis(middle,1,b.TangentAt(middle,1),h*.34*scale,Vec3.Down*.42,r*.0018,r*.0007,4,Tissue.Green,.2,.35,OrganFlags.Basal|OrganFlags.Continuous);
                        int[] sections={inner,middle,outer};
                        for(int section=0;section<3;section++)
                        {
                            int axis=sections[section];
                            double secChord=(b[axis].P1-b[axis].P0).Length;
                            double len=secChord*.68;
                            foreach(double t in cardTs)
                            {
                                double u=(section+t)/3.0;
                                double env=Math.Pow(Math.Sin(Math.PI*Math.Min(.92,u+.08)),.7);
                                double widestPinna=r*.42*env;
                                double halfWidth=Math.Min(widestPinna,len*.105);
                                var cardDir=b.TangentAt(axis,Math.Min(.95,t+.20))+lat*((section%2==0?1:-1)*.22)+Vec3.Down*.10;
                                b.AddFlat(axis,t,cardDir,len,halfWidth,.0004,OrganType.Leaflet,pinna,5,.12+u*.2,.18);
                            }
                        }
                    }
                    return true;
                }
                // sceptrefern: 14 outer/mid sterile FrondCards + 4 tall central fertile "sceptre" fronds
                // with cinnamon-gold beaded sporangia panicles + 3 coiled emerald fiddlehead crosiers.
                const int sceptreFronds=14;
                ushort sceptreFrond=b.AddShape(new OrganShape { Name="sceptrefern_frond", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.FrondCard, MidribCurl=.18f,
                    ColorAdaxial=PlantShapes.Srgb(.22,.43,.20), ColorAbaxial=PlantShapes.Srgb(.32,.46,.25),
                    Thickness=.0004f, Roughness=.48f, Transmission=.42f });
                ushort sterilePinna=b.AddShape(new OrganShape { Name="sceptrefern_sterile_pinna", Type=OrganType.Leaflet,
                    SurfaceForm=OrganSurfaceForm.Lamina,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.6)*(1-.25*t)),
                    MidribCurl=.14f, CrossCurl=.03f,
                    ColorAdaxial=PlantShapes.Srgb(.22,.43,.20), ColorAbaxial=PlantShapes.Srgb(.32,.46,.25),
                    Thickness=.0004f, Roughness=.48f, Transmission=.42f });
                ushort sporangia=b.AddShape(new OrganShape { Name="sceptrefern_sporangia", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Revolved, LobeCount=5, LobeDepth=.18f,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.55)),
                    ColorAdaxial=PlantShapes.Srgb(.76,.46,.14), ColorAbaxial=PlantShapes.Srgb(.52,.28,.08),
                    Roughness=.44f });
                for(int i=0;i<sceptreFronds;i++)
                {
                    double a=rotation+i*2.39996+b.Range(-.18,.18);
                    var d=PlantMath.Horizontal(a);
                    double tier=i/(double)(sceptreFronds-1);
                    double pos=Math.Clamp(.06+.88*tier+b.Range(-.03,.03),.04,.96);
                    double tilt=.16+.38*tier;
                    double stipeH=h*(.10+.09*(1-tier))*b.Range(.90,1.10);
                    int stalk=b.AddAxis(rhizome,pos,Vec3.Up+d*tilt,stipeH,d*.12,r*.007,r*.003,2,Tissue.Green,0,.35,OrganFlags.Basal);
                    double frondLen=h*(.72-.24*tier)*b.Range(.90,1.10);
                    var frondDir=PlantMath.SafeNormal(b.TangentAt(stalk,1)*.75+d*(tilt*.5)+Vec3.Up*.35,Vec3.Up);
                    b.AddFlat(stalk,1,frondDir,frondLen,r*.32*(1-.20*tier),.0004,
                        OrganType.Leaf,sceptreFrond,3,.10+tier*.08,.22);
                }
                for(int f=0;f<4;f++)
                {
                    double fa=rotation+f*Math.Tau/4+.4+b.Range(-.15,.15);
                    var fd=PlantMath.Horizontal(fa);
                    var flat=PlantMath.Horizontal(fa+Math.PI/2);
                    double pos=.22+.18*f;
                    double fHeight=h*b.Range(.92,1.10);
                    int rLow=b.AddAxis(rhizome,pos,Vec3.Up+fd*.14,fHeight*.48,fd*.12,r*.008,r*.0045,2,Tissue.Green,.05,.32,OrganFlags.Basal|OrganFlags.Continuous);
                    int rHigh=b.AddAxis(rLow,1,b.TangentAt(rLow,1),fHeight*.52,-fd*.08,r*.0045,r*.0018,3,Tissue.Green,.30,.28,OrganFlags.Basal|OrganFlags.Continuous);
                    var rShift=b[rLow].P1-b[rHigh].P0; b[rHigh].P0+=rShift; b[rHigh].P1+=rShift; b[rHigh].R0=b[rLow].R1;
                    for(int pTier=0;pTier<5;pTier++)
                    {
                        double pt=.28+.16*pTier;
                        double pLen=r*(.18-.03*pTier);
                        for(int pSide=-1;pSide<=1;pSide+=2)
                        {
                            var pDir=PlantMath.SafeNormal(flat*pSide+b.TangentAt(rLow,pt)*.35+Vec3.Up*.2,flat);
                            b.AddFlat(rLow,pt,pDir,pLen,r*.032,.0004,OrganType.Leaflet,sterilePinna,3,.18+pTier*.03,.20);
                        }
                    }
                    for(int sTier=0;sTier<6;sTier++)
                    {
                        double st=.12+.16*sTier;
                        double panLen=r*(.12-.014*sTier);
                        for(int sSide=-1;sSide<=1;sSide+=2)
                        {
                            var pDir=PlantMath.SafeNormal(flat*sSide+b.TangentAt(rHigh,st)*.40+Vec3.Up*.25,flat);
                            int pan=b.AddAxis(rHigh,st,pDir,panLen,Vec3.Up*.10,r*.0024,r*.0008,4,Tissue.Green,.45+sTier*.03,.18);
                            for(int bd=0;bd<4;bd++)
                            {
                                double bt=.25+.24*bd;
                                var bdDir=PlantMath.SafeNormal(b.TangentAt(pan,bt)*.5+flat*(sSide*.4)+Vec3.Up*.45,Vec3.Up);
                                b.AddFlat(pan,bt,bdDir,r*.026,r*.012,.0004,OrganType.Fruit,sporangia,5,.55+sTier*.03,.15);
                            }
                        }
                    }
                }
                for(int c=0;c<3;c++)
                {
                    double ca=rotation+c*Math.Tau/3+.8;
                    var cd=PlantMath.Horizontal(ca);
                    int c1=b.AddAxis(rhizome,.30+.20*c,Vec3.Up+cd*.10,h*b.Range(.18,.26),cd*.35,r*.006,r*.004,2,Tissue.Green,.04,.18,OrganFlags.Basal|OrganFlags.Continuous);
                    int c2=b.AddAxis(c1,1,b.TangentAt(c1,1),h*.06,cd*1.1-Vec3.Up*.55,r*.004,r*.0024,3,Tissue.Green,.16,.14,OrganFlags.Basal|OrganFlags.Continuous);
                    var sh2=b[c1].P1-b[c2].P0; b[c2].P0+=sh2; b[c2].P1+=sh2; b[c2].R0=b[c1].R1;
                    int c3=b.AddAxis(c2,1,b.TangentAt(c2,1),h*.04,-cd*1.4-Vec3.Up*.85,r*.0024,r*.0010,4,Tissue.Green,.24,.12,OrganFlags.Basal|OrganFlags.Continuous);
                    var sh3=b[c2].P1-b[c3].P0; b[c3].P0+=sh3; b[c3].P1+=sh3; b[c3].R0=b[c2].R1;
                }
                return true;
            }
            return false;
        }
    }
}
