using System;
using Vivarium.Sim.Core;
using Vivarium.Sim.Geometry;

namespace Vivarium.Sim.Repr.Plant;

public static partial class PlantCompiler
{
    private static MeshData BuildRadialSurface(OrganShape shape,int detail)
    {
        if (shape.Name.StartsWith("emberfan_bracket_", StringComparison.Ordinal))
            return BuildEmberfanBracket(shape, detail);
        if (shape.Name.StartsWith("pondstars_star_", StringComparison.Ordinal))
            return BuildPondstarLeaf(shape);
        if (shape.SurfaceForm == OrganSurfaceForm.SucculentBlade)
            return BuildSucculentBlade(shape, detail);
        if (shape.SurfaceForm == OrganSurfaceForm.Disc)
            return BuildDisc(shape, detail);
        var mesh=new MeshData();
        bool pitcherVessel = shape.Name.StartsWith("pitcher_plant_curved_vessel_", StringComparison.Ordinal);
        bool puff = shape.Name.StartsWith("duskpuff_body_",StringComparison.Ordinal);
        bool sporeSac = shape.Name == "starsplit_spore_sac";
        bool ostioleCap = puff || sporeSac;
        bool bonnet = shape.Name is "ghostbonnet_cap" or "dewbonnet_cap" or "dewbonnet_cap_open" or "barrowbole_cap" or "barrowbole_cap_young";
        bool mushroomCap = shape.SurfaceForm == OrganSurfaceForm.MushroomCap;
        bool starsplit = shape.Name == "starsplit_open_body";
        bool burrWhorl = shape.Name == "burrflag_spiky_whorl";
        bool needle=shape.SurfaceForm==OrganSurfaceForm.Needle;
        bool open=shape.SurfaceForm is OrganSurfaceForm.Cup or OrganSurfaceForm.Trumpet or OrganSurfaceForm.MushroomCap or OrganSurfaceForm.Shelf;
        int radial=needle?(detail==0?6:detail==1?4:3):(detail==0?32:detail==1?16:8);
        int rows=needle?(detail==0?7:detail==1?4:2):(detail==0?14:detail==1?8:4);
        if (ostioleCap || bonnet || pitcherVessel) { radial=detail==0?36:detail==1?20:10; rows=detail==0?18:detail==1?10:5; }
        if (starsplit) { radial=detail==0?40:detail==1?20:10; rows=detail==0?20:detail==1?10:5; }
        if (burrWhorl) { radial=detail==0?42:detail==1?21:14; rows=detail==0?14:detail==1?8:4; }
        // Preserve exact topology of snaptrap_trumpet so PlantSheet17HabitSelfTest indices (400, 404) hold.
        if (shape.Name == "snaptrap_trumpet") { radial=detail==0?20:detail==1?12:8; rows=detail==0?10:detail==1?6:3; }
        if(shape.RadialPitDepth>0) { radial=detail==0?48:detail==1?24:12; rows=detail==0?32:detail==1?16:8; }
        if(shape.RadialLattice) { radial=detail==0?48:detail==1?24:12; rows=detail==0?18:detail==1?12:6; }
        // Ten longitudinal ribs need a radial count that samples them without aliasing.
        if(shape.Name=="carrion_bell_cap") radial=detail==0?30:detail==1?20:10;
        Vec3 Bend(double x,double y,double z)
        {
            double k=shape.MidribCurl;
            if(Math.Abs(k)<1e-5)return new Vec3(x,y,z);
            double angle=k*z;
            double aspect=Math.Max(.1,shape.LengthToWidth);
            return new Vec3(x,-(1-Math.Cos(angle))/k*aspect+y*Math.Cos(angle),Math.Sin(angle)/k+y*Math.Sin(angle)/aspect);
        }
        var color=EncRgb(shape.ColorAdaxial);var innerColor=EncRgb(shape.ColorAbaxial);
        double peak=ProfileMax(shape);
        double Radius(double t)
        {
            if(shape.WidthProfile.Length>0) return Math.Max(0,.5*ProfileAt(shape,t)/peak);
            return shape.SurfaceForm switch {
                OrganSurfaceForm.Cup or OrganSurfaceForm.Trumpet=>.12+.38*Math.Pow(t,.8),
                OrganSurfaceForm.MushroomCap or OrganSurfaceForm.Shelf=>.5*Math.Sqrt(Math.Max(0,1-t*t)),
                _=>.5*Math.Pow(Math.Max(0,Math.Sin(Math.PI*t)),needle?.4:.65) };
        }
        var outer=new int[rows+1,radial];var inner=open?new int[rows+1,radial]:null;
        var axialZ=new double[rows+1];
        var rimOuterR = pitcherVessel ? new double[radial] : null;
        var rimOuterZ = pitcherVessel ? new double[radial] : null;
        for(int i=0;i<=rows;i++)for(int j=0;j<radial;j++)
        {
            double t=i/(double)rows,theta=j*Math.Tau/radial;
            if(shape.Name=="reekhorn_veil") theta += .18*Math.Sin(t*Math.Tau)+.045*Math.Sin(j*3*Math.Tau/radial+t*7);
            double rim=starsplit ? Math.Pow(t,2.2) : shape.SurfaceForm is OrganSurfaceForm.MushroomCap or OrganSurfaceForm.Shelf?Math.Pow(1-t,4):
                shape.SurfaceForm is OrganSurfaceForm.Star or OrganSurfaceForm.Disc?1:Math.Pow(t,4);
            if(shape.Name=="carrion_bell_cap") rim=1; // longitudinal relief follows the complete head
            double wave=shape.LobeCount>0?Math.Cos(shape.LobeCount*theta):0;
            double radius=Math.Max(.00001,Radius(t)*(1+shape.LobeDepth*rim*wave));
            if (shape.Name is "emberbracken_runner" or "ringreed_ribbed_shaft" or "sootband_ribbed_shaft" or "rainshield_ribbed_stem")
                radius *= 1 + .08 * Math.Cos(10 * theta + .45 * Math.Sin(t * Math.Tau));
            if(shape.RadialPitDepth>0)
            {
                // Staggered cells with raised dividing ridges; angular seam remains periodic.
                double cellY=t*6+.22*Math.Sin(theta*3+2*t), row=Math.Floor(cellY), fy=cellY-row-.5;
                double cellX=j*8.0/radial + ((int)row%2)*.5 + .18*Math.Sin(t*8+theta*2);
                double fx=cellX-Math.Floor(cellX)-.5;
                double edge=Math.Max(Math.Abs(fx)*2, Math.Abs(fy)*2);
                double pit=1-Math.Clamp((edge-.62)/.26,0,1);
                radius*=1-Math.Clamp(shape.RadialPitDepth,0,.5f)*pit*Math.Sin(Math.PI*t);
            }
            // Broad unequal shoulders break lathed symmetry without adding facets or
            // independent noise. The inner wall follows the same outline and rim.
            if(shape.RadialAsymmetry!=0)
                radius*=1+Math.Clamp(shape.RadialAsymmetry,-.3f,.3f)
                    *(.6*Math.Sin(2*theta+.4)+.4*Math.Sin(3*theta-.7));
            if (puff)
            {
                // Pyriform silhouette: narrower lower body swelling into a fuller upper peridium,
                // tapering into a pleated mycelial stipe base (t < 0.22) with warty granular relief.
                radius *= 0.86 + 0.20 * Math.Sin(Math.PI * Math.Pow(t, 1.35));
                if (t < 0.22)
                {
                    double stipeT = t / 0.22;
                    double stipeSmooth = stipeT * stipeT * (3.0 - 2.0 * stipeT);
                    double pleat = 1.0 + 0.14 * (1.0 - stipeSmooth) * Math.Cos(9.0 * theta + 0.6 * Math.Sin(t * 12.0));
                    radius *= (0.36 + 0.64 * stipeSmooth) * pleat;
                }
                double wartEnv = Math.Clamp((t - 0.16) / 0.25, 0.0, 1.0) * (1.0 - Math.Clamp((t - 0.88) / 0.12, 0.0, 1.0));
                double w1 = 0.5 + 0.5 * Math.Sin(theta * 9.0 + t * 19.0) * Math.Cos(theta * 5.0 - t * 13.0);
                double w2 = 0.5 + 0.5 * Math.Cos(theta * 15.0 - t * 29.0 + 1.1);
                double warts = 0.095 * Math.Pow(w1, 2.2) + 0.055 * Math.Pow(w2, 2.5);
                radius *= 1.0 + wartEnv * (warts - 0.035);
            }
            if (starsplit) radius *= 1 + .045*Math.Sin(theta*7+t*9)*Math.Sin(Math.PI*t) + .022*Math.Cos(theta*11-t*16);
            if (burrWhorl)
            {
                double beak01 = Math.Pow(Math.Max(0.0, 0.5 + 0.5 * wave), 2.2);
                double spikeEnv = Math.Sin(Math.PI * t);
                double vertPinch = Math.Pow(Math.Max(0.0, spikeEnv), 0.55);
                double asymBeak = 1.0 + 0.18 * Math.Sin(2.0 * theta + 0.7) + 0.10 * Math.Cos(3.0 * theta - 1.1);
                double serr = 1.0 + 0.055 * Math.Sin(28.0 * theta + t * 12.0) * spikeEnv;
                radius = Math.Max(0.00001, Radius(t) * (0.36 + 0.88 * beak01 * asymBeak * serr) * (1.0 - 0.35 * beak01 * (1.0 - vertPinch)));
            }
            if (bonnet) radius *= 1 + .035*Math.Cos(9*theta+t)*Math.Pow(1-t,2);
            double peristome = pitcherVessel && t > .90 ? Math.Clamp((t - .90) / .10, 0.0, 1.0) : 0.0;
            double peristomeSmooth = peristome * peristome * (3.0 - 2.0 * peristome);
            if (pitcherVessel && peristome > 0.0)
                radius *= 1.0 + .13 * peristomeSmooth * (1.15 - .25 * peristome) + .016 * Math.Cos(24 * theta) * peristomeSmooth;
            double yScale=shape.SurfaceForm==OrganSurfaceForm.Shelf?.55:1;
            double lobeVar = 1 + .18 * Math.Sin(theta * 2 + .7);
            double z;
            if (starsplit)
            {
                double flare = Math.Clamp((t - .45) / .55, 0.0, 1.0);
                double flareS = flare * flare * (3.0 - 2.0 * flare);
                double lobe01 = .5 + .5 * wave;
                radius *= 1.0 + .52 * flareS * lobe01;
                double zLobe = t + .28 * Math.Sin(Math.PI * flare) - .18 * flare * flare;
                double zSinus = .45 + .12 * flare;
                z = flare <= 0.0 ? t : zSinus + (zLobe - zSinus) * (.18 + .82 * Math.Pow(lobe01, .75)) - .04 * flare * (1.0 - lobe01) * lobeVar;
            }
            else if (burrWhorl)
            {
                double beak01 = Math.Pow(Math.Max(0.0, 0.5 + 0.5 * wave), 2.2);
                double spikeEnv = Math.Sin(Math.PI * t);
                z = t + 0.14 * beak01 * Math.Sin(2.0 * theta + 0.4) * spikeEnv + 0.06 * beak01 * spikeEnv * spikeEnv;
            }
            else
            {
                z = t+shape.RimCurl*rim*(1-wave)*.08;
            }
            if (ostioleCap && t > .90)
            {
                double ostT = Math.Clamp((t - .90) / .10, 0.0, 1.0);
                double lipTeeth = puff ? 1.0 + 0.14 * Math.Cos(7.0 * theta) : 1.0;
                z += (puff ? .042 : .028) * lipTeeth * Math.Sin(Math.PI * Math.Clamp((t - .90) / .09, 0.0, 1.0));
                if (t > .92) radius = Math.Max(radius, (puff ? .054 : .032) + .016 * Math.Sin(Math.PI * ostT));
            }
            if (pitcherVessel && peristome > 0.0) z += .014 * Math.Sin(Math.PI * peristome);
            if(shape.Name=="reekhorn_veil") z += .025*Math.Sin(theta*7+t*9)*Math.Sin(Math.PI*t);
            if(j==0)axialZ[i]=z;
            if (rimOuterR != null && i == rows) { rimOuterR[j] = radius; rimOuterZ![j] = z; }
            var p=Bend(radius*Math.Cos(theta),radius*Math.Sin(theta)*yScale,z);
            double striation = shape.Name is "emberbracken_runner" or "ringreed_ribbed_shaft" or "sootband_ribbed_shaft" or "rainshield_ribbed_stem" ? .68 + .32 * (.5 + .5 * Math.Cos(10 * theta + .45 * Math.Sin(t * Math.Tau))) : 1;
            if (puff)
            {
                double wartEnv = Math.Clamp((t - 0.16) / 0.25, 0.0, 1.0) * (1.0 - Math.Clamp((t - 0.88) / 0.12, 0.0, 1.0));
                double w1 = 0.5 + 0.5 * Math.Sin(theta * 9.0 + t * 19.0) * Math.Cos(theta * 5.0 - t * 13.0);
                striation *= 1.0 + wartEnv * (0.24 * w1 - 0.12);
                if (t < 0.22) striation *= 0.65 + 0.35 * (t / 0.22);
            }
            if (starsplit) striation *= .90+.10*Math.Sin(theta*13+t*25)*Math.Cos(theta*5-t*17);
            if (burrWhorl)
            {
                double beak01 = Math.Pow(Math.Max(0.0, 0.5 + 0.5 * wave), 2.2);
                striation *= 0.78 + 0.26 * beak01 * Math.Sin(Math.PI * t) + 0.06 * Math.Sin(21.0 * theta + t * 9.0);
            }
            if (ostioleCap && t > .92) striation *= 1.0 - (puff ? .58 : .32) * Math.Clamp((t - .92) / .08, 0.0, 1.0);
            bool colonyUnderstory = shape.Name.EndsWith("_colony_understory", StringComparison.Ordinal);
            double outerU2x = colonyUnderstory ? -1.0 : mushroomCap ? 0.0 : shape.Type==OrganType.Fruit?.75:shape.Type==OrganType.Flower?1.45:0;
            outer[i,j]=mesh.AddVertex(p,new Vec3(Math.Cos(theta),Math.Sin(theta),0),(float)(color[0]*striation),(float)(color[1]*striation),(float)(color[2]*striation),1,t,j/(double)radial,
                outerU2x,pitcherVessel ? -2 : shape.Type==OrganType.Fruit?0:1);
            if(inner!=null)
            {
                double thickness=Math.Clamp(shape.ShellThickness,.002,.08);
                double rr=Math.Max(.000005,radius-thickness);
                double zInner = starsplit ? .10 * (1.0 - t) + z : z;
                double poreShade = 1.0;
                if (mushroomCap)
                {
                    if (shape.Name.StartsWith("barrowbole_cap", StringComparison.Ordinal))
                    {
                        double pore = (0.5 + 0.5 * Math.Sin(18 * theta + t * 24)) * (0.5 + 0.5 * Math.Cos(t * Math.PI * 14 - theta * 6));
                        double poreAmp = 0.010 * Math.Sin(Math.PI * t);
                        zInner -= poreAmp * pore;
                        rr = Math.Max(.000005, rr - poreAmp * 0.4 * pore);
                        poreShade = 0.90 + 0.10 * pore;
                    }
                    else
                    {
                        int gillCount = Math.Max(6, radial / 2);
                        double gillWave = 0.5 + 0.5 * Math.Cos(gillCount * theta);
                        double gillAmp = (bonnet ? 0.022 : 0.014) * Math.Sin(Math.PI * t);
                        zInner -= gillAmp * gillWave;
                    }
                }
                var q=Bend(rr*Math.Cos(theta),rr*Math.Sin(theta)*yScale,zInner);
                double iu = mushroomCap ? j / (double)radial : t;
                double iv = mushroomCap ? t : j / (double)radial;
                double innerU2x = colonyUnderstory ? -1.0 : mushroomCap ? 1.0 : shape.Type==OrganType.Fruit?.75:shape.Type==OrganType.Flower?1.45:0;
                inner[i,j]=mesh.AddVertex(q,new Vec3(-Math.Cos(theta),-Math.Sin(theta),0),(float)(innerColor[0]*poreShade),(float)(innerColor[1]*poreShade),(float)(innerColor[2]*poreShade),1,iu,iv,
                    innerU2x,pitcherVessel ? -3 : shape.Type==OrganType.Fruit?0:1);
            }
        }
        bool Hole(int row,int col)=>shape.RadialLattice&&row>=1&&row<rows-1
            &&row%3!=0&&((col+radial+(shape.Name=="reekhorn_veil" ? row/3 : 0))%radial)%3!=0
            &&!(shape.Name=="reekhorn_veil" && (row*5+col*3)%7==2);
        void Bridge(int rowA,int colA,int rowB,int colB)
        {
            if(inner==null)return;
            int a=outer[rowA,colA],b=outer[rowB,colB],c=inner[rowA,colA],d=inner[rowB,colB];
            mesh.AddTriangle(a,b,c);mesh.AddTriangle(b,d,c);
        }
        for(int i=0;i<rows;i++)for(int j=0;j<radial;j++)
        {
            int n=(j+1)%radial,a=outer[i,j],b=outer[i,n],c=outer[i+1,j],d=outer[i+1,n];
            if(Hole(i,j))
            {
                if(!Hole(i-1,j))Bridge(i,j,i,n);
                if(!Hole(i+1,j))Bridge(i+1,n,i+1,j);
                if(!Hole(i,j-1))Bridge(i+1,j,i,j);
                if(!Hole(i,j+1))Bridge(i,n,i+1,n);
                continue;
            }
            mesh.AddTriangle(a,c,b);mesh.AddTriangle(b,c,d);
            if(inner!=null){a=inner[i,j];b=inner[i,n];c=inner[i+1,j];d=inner[i+1,n];mesh.AddTriangle(a,b,c);mesh.AddTriangle(b,d,c);}
        }
        if(inner!=null)
        {
            foreach(int row in new[]{0,rows})
            {
                if (row == rows && pitcherVessel)
                {
                    double thickness = Math.Clamp(shape.ShellThickness, .002, .08);
                    var prevRing = new int[radial];
                    for (int j = 0; j < radial; j++) prevRing[j] = outer[rows, j];
                    for (int step = 1; step <= 3; step++)
                    {
                        double frac = step / 4.0;
                        double phi = frac * Math.PI;
                        var curRing = new int[radial];
                        for (int j = 0; j < radial; j++)
                        {
                            double theta = j * Math.Tau / radial;
                            double rOuter = rimOuterR![j];
                            double rInner = Math.Max(.000005, rOuter - thickness);
                            double rLip = rOuter * (1.0 - frac) + rInner * frac + thickness * 0.65 * Math.Sin(phi);
                            double zLip = rimOuterZ![j] + thickness * 1.45 * Math.Sin(phi);
                            var q = Bend(rLip * Math.Cos(theta), rLip * Math.Sin(theta), zLip);
                            var lipCol = Mix(color, innerColor, 0.25 + 0.55 * frac);
                            curRing[j] = mesh.AddVertex(q, new Vec3(Math.Cos(theta), Math.Sin(theta), 0),
                                lipCol[0], lipCol[1], lipCol[2], 1, 1.0, j / (double)radial, 0, step <= 2 ? -2 : -3);
                        }
                        for (int j = 0; j < radial; j++)
                        {
                            int n = (j + 1) % radial;
                            int a = prevRing[j], b = prevRing[n], c = curRing[j], d = curRing[n];
                            mesh.AddTriangle(a, c, b); mesh.AddTriangle(b, c, d);
                        }
                        prevRing = curRing;
                    }
                    for (int j = 0; j < radial; j++)
                    {
                        int n = (j + 1) % radial;
                        int a = prevRing[j], b = prevRing[n], c = inner[rows, j], d = inner[rows, n];
                        mesh.AddTriangle(a, c, b); mesh.AddTriangle(b, c, d);
                    }
                    continue;
                }
                for(int j=0;j<radial;j++)
                {
                    int n=(j+1)%radial,a=outer[row,j],b=outer[row,n],c=inner[row,j],d=inner[row,n];
                    if(row==0){mesh.AddTriangle(a,b,c);mesh.AddTriangle(b,d,c);}
                    else{mesh.AddTriangle(a,c,b);mesh.AddTriangle(b,c,d);}
                }
            }
        }
        else
        {
            foreach(int row in new[]{0,rows})
            {
                bool porePit = ostioleCap && row == rows;
                var centerPoint=Bend(0,0,porePit ? axialZ[row] - (puff ? .055 : .024) : axialZ[row]);
                double cShade = porePit ? (puff ? .14 : .38) : 1.0;
                bool colonyUnderstoryCenter = shape.Name.EndsWith("_colony_understory", StringComparison.Ordinal);
                int center=mesh.AddVertex(centerPoint,row==0?-Vec3.Forward:Vec3.Forward,color[0]*cShade,color[1]*cShade,color[2]*cShade,1,
                    row==0?0:1,0,colonyUnderstoryCenter ? -1.0 : shape.Type==OrganType.Fruit?.75:0,colonyUnderstoryCenter ? 1 : 0);
                for(int j=0;j<radial;j++)
                    if(row==0)mesh.AddTriangle(center,outer[row,j],outer[row,(j+1)%radial]);
                    else mesh.AddTriangle(center,outer[row,(j+1)%radial],outer[row,j]);
            }
        }
        mesh.RecomputeNormals();
        for(int i=0;i<mesh.Normals.Count;i++)mesh.Normals[i]=-mesh.Normals[i];
        for(int i=0;i<mesh.VertexCount;i++)if(mesh.NormalAt(i).LengthSq<.25)
        {
            var p=mesh.Position(i);var n=PlantMath.SafeNormal(new Vec3(p.X,p.Y,p.Z<.5?-1:1),Vec3.Up);
            mesh.Normals[i*3]=(float)n.X;mesh.Normals[i*3+1]=(float)n.Y;mesh.Normals[i*3+2]=(float)n.Z;
        }
        return mesh;
    }

    // Smooth C1 undulating floating pad / disc with planar circular UVs and analytical normals
    // (zero pole-spoke creasing at the center vertex).
    private static MeshData BuildDisc(OrganShape shape, int detail)
    {
        var mesh = new MeshData();
        int rings = detail == 0 ? 12 : detail == 1 ? 6 : 3;
        int radial = detail == 0 ? 40 : detail == 1 ? 20 : 10;
        var cTop = EncRgb(shape.ColorAdaxial);
        var cBot = EncRgb(shape.ColorAbaxial);
        double roughAlpha = ShapeRoughAlpha(shape);
        double u2xTop = shape.Type == OrganType.Flower ? 1.45 : 0.0;
        double u2xBot = shape.Type == OrganType.Flower ? 1.45 : shape.Type == OrganType.Leaf ? 1.0 : 0.0;
        double thick = Math.Max(0.08, shape.ShellThickness * 2.5);
        double asymScale = Math.Clamp(shape.RadialAsymmetry, -0.3f, 0.3f);
        double uvScale = 1.0 / (1.0 + Math.Abs(asymScale) + Math.Abs(shape.LobeDepth));

        bool isLeafPad = shape.Type == OrganType.Leaf;
        bool hasLilySinus = isLeafPad && (shape.Name.StartsWith("glasslily", StringComparison.Ordinal) || shape.Name.StartsWith("mirrorleaf", StringComparison.Ordinal));

        double EvalZ(double r01, double theta)
        {
            double undulEnv = r01 * r01 * r01;
            double wave = 0.60 * Math.Sin(5.0 * theta + 0.8) + 0.40 * Math.Cos(3.0 * theta - 0.5);
            if (isLeafPad)
                return 0.25 + 0.06 * r01 * r01 * r01 + 0.03 * Math.Pow(r01, 5.0) + 0.045 * undulEnv * wave;
            return 0.25 + 0.52 * r01 * r01 + 0.22 * undulEnv * wave;
        }

        double EvalRad(double r01, double theta)
        {
            double s = r01 * r01 * (3.0 - 2.0 * r01);
            double asym = asymScale * (0.6 * Math.Sin(2.0 * theta + 0.4) + 0.4 * Math.Sin(3.0 * theta - 0.7));
            double lobe = shape.LobeCount > 0 ? shape.LobeDepth * Math.Cos(shape.LobeCount * theta) : 0.0;
            double sinus = 0.0;
            if (hasLilySinus)
            {
                double dTheta = Math.Atan2(Math.Sin(theta), Math.Cos(theta));
                sinus = -0.24 * Math.Exp(-Math.Pow(dTheta / 0.17, 2.0));
            }
            return 0.5 * r01 * (1.0 + (asym + lobe + sinus) * s);
        }

        (Vec3 pos, Vec3 norm, double u, double v) EvalPoint(double r01, double theta, bool bottom)
        {
            double rOut = EvalRad(r01, theta);
            double x = rOut * Math.Cos(theta);
            double y = rOut * Math.Sin(theta);
            double z = EvalZ(r01, theta) - (bottom ? thick : 0.0);
            var p = new Vec3(x, y, z);
            double u = 0.5 + x * uvScale;
            double v = 0.5 + y * uvScale;

            Vec3 n;
            if (r01 < 1e-6)
            {
                n = bottom ? -Vec3.Forward : Vec3.Forward;
            }
            else
            {
                const double dr = 1e-4, dth = 1e-4;
                double r1 = Math.Min(1.0, r01 + dr), r0 = Math.Max(0.0, r01 - dr);
                double rOut1 = EvalRad(r1, theta), rOut0 = EvalRad(r0, theta);
                var dpDr = new Vec3((rOut1 - rOut0) * Math.Cos(theta), (rOut1 - rOut0) * Math.Sin(theta), EvalZ(r1, theta) - EvalZ(r0, theta));

                double th1 = theta + dth, th0 = theta - dth;
                double ro1 = EvalRad(r01, th1), ro0 = EvalRad(r01, th0);
                var dpDth = new Vec3(ro1 * Math.Cos(th1) - ro0 * Math.Cos(th0), ro1 * Math.Sin(th1) - ro0 * Math.Sin(th0), EvalZ(r01, th1) - EvalZ(r01, th0));

                var rawN = PlantMath.SafeNormal(dpDr.Cross(dpDth), Vec3.Forward);
                double centerBlend = Math.Clamp(r01 / 0.15, 0.0, 1.0);
                n = PlantMath.SafeNormal(Vec3.Forward * (1.0 - centerBlend) + rawN * centerBlend, Vec3.Forward);
                if (bottom) n = -n;
            }
            return (p, n, u, v);
        }

        int topCenter = mesh.AddVertex(new Vec3(0, 0, 0.25), Vec3.Forward, cTop[0], cTop[1], cTop[2], roughAlpha, 0.5, 0.5, u2xTop, 1.0);
        int botCenter = mesh.AddVertex(new Vec3(0, 0, 0.25 - thick), -Vec3.Forward, cBot[0], cBot[1], cBot[2], roughAlpha, 0.5, 0.5, u2xBot, 1.0);
        var top = new int[rings + 1, radial];
        var bot = new int[rings + 1, radial];
        for (int i = 1; i <= rings; i++)
        {
            double r01 = i / (double)rings;
            for (int j = 0; j < radial; j++)
            {
                double theta = j * Math.Tau / radial;
                var tp = EvalPoint(r01, theta, false);
                var bp = EvalPoint(r01, theta, true);
                top[i, j] = mesh.AddVertex(tp.pos, tp.norm, cTop[0], cTop[1], cTop[2], roughAlpha, tp.u, tp.v, u2xTop, 1.0);
                bot[i, j] = mesh.AddVertex(bp.pos, bp.norm, cBot[0], cBot[1], cBot[2], roughAlpha, bp.u, bp.v, u2xBot, 1.0);
            }
        }

        for (int j = 0; j < radial; j++)
        {
            int n = (j + 1) % radial;
            mesh.AddTriangle(topCenter, top[1, n], top[1, j]);
            mesh.AddTriangle(botCenter, bot[1, j], bot[1, n]);
        }
        for (int i = 1; i < rings; i++)
        for (int j = 0; j < radial; j++)
        {
            int n = (j + 1) % radial;
            mesh.AddTriangle(top[i, j], top[i, n], top[i + 1, j]);
            mesh.AddTriangle(top[i, n], top[i + 1, n], top[i + 1, j]);
            mesh.AddTriangle(bot[i, j], bot[i + 1, j], bot[i, n]);
            mesh.AddTriangle(bot[i, n], bot[i + 1, j], bot[i + 1, n]);
        }
        for (int j = 0; j < radial; j++)
        {
            int n = (j + 1) % radial;
            mesh.AddTriangle(top[rings, j], top[rings, n], bot[rings, j]);
            mesh.AddTriangle(top[rings, n], bot[rings, n], bot[rings, j]);
        }
        return mesh;
    }

    // One star is one gently cupped leaf, with alternating pointed tips and recessed sinuses.
    // Rim vertices remain at local y=0 (preserving Sheet14 outline invariants) while MakeInstance lifts
    // pondstars instances cleanly above the y=0 water/soil plane.
    private static MeshData BuildPondstarLeaf(OrganShape shape)
    {
        var mesh = new MeshData();
        var color = EncRgb(shape.ColorAdaxial);
        int points = Math.Clamp(shape.LobeCount, 4, 6);
        mesh.AddVertex(new Vec3(0, -0.032, 0.5), Vec3.Up, color[0], color[1], color[2], ShapeRoughAlpha(shape), 0.5, 0.5, 0, 1);
        for (int i = 0; i < points * 2; i++)
        {
            double angle = i * Math.PI / points;
            double radius = (i % 2 == 0 ? 0.5 : 0.23);
            double x = radius * Math.Sin(angle), z = 0.5 + radius * Math.Cos(angle);
            var n = new Vec3(-0.24 * x, 1.0, -0.24 * (z - 0.5)).Normalized();
            mesh.AddVertex(new Vec3(x, 0.0, z), n, color[0], color[1], color[2], ShapeRoughAlpha(shape), z, x + 0.5, 0, 1);
        }
        for (int i = 0; i < points * 2; i++)
            mesh.AddTriangle(0, 1 + (i + 1) % (points * 2), 1 + i);
        return mesh;
    }

    // A sessile fan grows out from one narrow bark attachment, with a thick
    // cream pore face and concentric rust bands. It is not a tilted mushroom.
    private static MeshData BuildEmberfanBracket(OrganShape shape, int detail)
    {
        var mesh = new MeshData();
        int rings = detail == 0 ? 12 : detail == 1 ? 8 : 5;
        int spans = detail == 0 ? 28 : detail == 1 ? 18 : 12;
        var top = new int[rings + 1, spans + 1];
        var bottom = new int[rings + 1, spans + 1];
        var rust = EncRgb(shape.ColorAdaxial); var cream = EncRgb(shape.ColorAbaxial);
        for (int i = 0; i <= rings; i++) for (int j = 0; j <= spans; j++)
        {
            double u = i / (double)rings, angle = (j / (double)spans - .5) * Math.PI * 1.16;
            double phase = shape.RadialAsymmetry * 30;
            double irregular = 1 + shape.RadialAsymmetry * (.55 * Math.Sin(angle * 3 + phase) + .45 * Math.Sin(angle * 5 - phase));
            double radius = u * irregular;
            double x = .5 * radius * Math.Sin(angle), z = radius * Math.Cos(angle);
            double curl = .035 * u * u + .055 * Math.Sin(angle * 5 + phase) * Math.Pow(u, 2.5) + .022 * Math.Cos(angle * 3 - phase * .7) * u * u;
            double collar = Math.Pow(Math.Clamp(1.0 - u / 0.25, 0.0, 1.0), 1.5);
            double taper = 0.28 + 0.72 * Math.Pow(1.0 - u, 0.75);
            double thickness = .026 * (taper + 0.85 * collar);
            double band = .5 + .5 * Math.Cos(u * Math.PI * 10 + .45 * Math.Sin(angle * 3));
            double margin = .15 + .065 * Math.Sin(angle * 3 + phase) + .035 * Math.Cos(angle * 5 - phase);
            double edge = Math.Pow(Math.Clamp((u - (1 - margin)) / margin, 0, 1), 1.8) * 0.65;
            float C(int k) => (float)((rust[k] * (.70 + .30 * band)) * (1 - edge) + cream[k] * edge);
            top[i, j] = mesh.AddVertex(new Vec3(x, curl + thickness * 1.10, z), Vec3.Up,
                C(0), C(1), C(2), 1, u, j / (double)spans, 0.0, 1);
            bottom[i, j] = mesh.AddVertex(new Vec3(x, curl - thickness * (0.85 + 0.65 * collar), z), Vec3.Down,
                cream[0], cream[1], cream[2], 1, u, j / (double)spans, 1.0, 1);
        }
        for (int i = 0; i < rings; i++) for (int j = 0; j < spans; j++)
        {
            int a=top[i,j],b=top[i,j+1],c=top[i+1,j],d=top[i+1,j+1];
            mesh.AddTriangle(a,c,b); mesh.AddTriangle(b,c,d);
            a=bottom[i,j];b=bottom[i,j+1];c=bottom[i+1,j];d=bottom[i+1,j+1];
            mesh.AddTriangle(a,b,c); mesh.AddTriangle(b,d,c);
        }
        for (int j = 0; j < spans; j++)
        {
            int a=top[rings,j],b=top[rings,j+1],c=bottom[rings,j],d=bottom[rings,j+1];
            mesh.AddTriangle(a,b,c); mesh.AddTriangle(b,d,c);
        }
        for (int i = 0; i < rings; i++) foreach (int j in new[] {0, spans})
        {
            int a=top[i,j],b=top[i+1,j],c=bottom[i,j],d=bottom[i+1,j];
            if (j==0) { mesh.AddTriangle(a,c,b); mesh.AddTriangle(b,c,d); }
            else { mesh.AddTriangle(a,b,c); mesh.AddTriangle(b,d,c); }
        }
        mesh.RecomputeNormals();
        for (int i = 0; i < mesh.VertexCount; i++) if (mesh.NormalAt(i).LengthSq < .25)
        {
            mesh.Normals[i*3]=0; mesh.Normals[i*3+1]=mesh.Position(i).Y >= 0 ? 1 : -1; mesh.Normals[i*3+2]=0;
        }
        return mesh;
    }

    // Closed 3D spatulate/triangular fleshy succulent leaf solid with gently cupped adaxial face,
    // thick water-storing parenchyma boat keel underneath, tapered mucronate apex, and basal AO.
    private static MeshData BuildSucculentBlade(OrganShape shape, int detail)
    {
        var mesh = new MeshData();
        int rows = detail == 0 ? 16 : detail == 1 ? 9 : 4;
        int radial = detail == 0 ? 20 : detail == 1 ? 12 : 8;
        double peak = shape.WidthProfile.Length > 0 ? ProfileMax(shape) : 0.5;
        double WidthAt(double t)
        {
            if (shape.WidthProfile.Length > 0) return Math.Max(0.02 * (1.0 - t), 0.5 * ProfileAt(shape, t) / peak);
            return Math.Max(0.02 * (1.0 - t), 0.5 * Math.Pow(Math.Max(0.0, Math.Sin(Math.PI * t)), 0.65));
        }

        var cTop = EncRgb(shape.ColorAdaxial);
        var cBot = EncRgb(shape.ColorAbaxial);
        double roughAlpha = ShapeRoughAlpha(shape);
        double k = shape.MidribCurl;
        double thickScale = Math.Clamp(shape.LengthToWidth > 0 ? 0.26 : 0.26, 0.14, 0.36);

        var rings = new int[rows + 1, radial];
        var axial = new Vec3[rows + 1];
        Vec3 tipTangent = Vec3.Forward;
        for (int i = 0; i <= rows; i++)
        {
            double t = i / (double)rows;
            double angle = k * t;
            double zc = Math.Abs(k) < 1e-4 ? t : Math.Sin(angle) / k;
            double yc = Math.Abs(k) < 1e-4 ? 0.0 : (1.0 - Math.Cos(angle)) / k * 0.22; // upturned rosette blade curve
            if (i == rows)
                tipTangent = new Vec3(0, Math.Abs(k) < 1e-4 ? 0.0 : Math.Sin(angle) * 0.22, Math.Cos(angle)).Normalized();
            double tipBlend = Math.Clamp((t - 0.74) / 0.26, 0.0, 1.0);
            double apexTaper = 1.0 - 0.42 * tipBlend * tipBlend;
            double w = WidthAt(t) * apexTaper;
            if (i == 0) w = Math.Max(w, 0.18);
            w = Math.Max(0.002, w);
            if (i == rows) w = 0.002;
            // Fleshy basal parenchyma thickening smoothly toward a turgid rounded/mucronate apex.
            double th = thickScale * Math.Max(0.04, Math.Sin(Math.PI * Math.Pow(t, 0.68)) * (1.0 - 0.35 * t)) * (1.0 - 0.25 * tipBlend * tipBlend);
            if (i == 0) th = thickScale * 0.42;
            if (i == rows) th = 0.002;
            axial[i] = i == rows ? new Vec3(0, yc, zc) + tipTangent * 0.005 : new Vec3(0, yc, zc);

            double basalAo = 0.52 + 0.48 * Math.Pow(t, 0.55);
            double tipFlush = Math.Pow(Math.Clamp((t - 0.55) / 0.45, 0.0, 1.0), 1.4) * 0.60;

            for (int j = 0; j < radial; j++)
            {
                // Start at -PI/2 (abaxial keel) so adaxial centerline (PI/2) sits on an exact smooth vertex with zero seam.
                double theta = -Math.PI * 0.5 + j * Math.Tau / radial;
                double cx = Math.Cos(theta);
                double sx = Math.Sin(theta);
                double x = w * cx;
                // Smooth C1 cross-section: gently dished adaxial face blending continuously into deep abaxial keel.
                double topWeight = 0.5 + 0.5 * sx;
                double yThicknessScale = 0.94 - 0.44 * topWeight;
                double adaxialSmooth = Math.Max(0.0, sx);
                double cupY = -shape.CrossCurl * 0.24 * adaxialSmooth * adaxialSmooth * (1.0 - cx * cx);
                double y = yc + cupY + th * yThicknessScale * sx;
                double marginTint = Math.Pow(Math.Abs(cx), 2.2) * 0.35;
                double abMix = Math.Max(Math.Max(tipFlush, marginTint), Math.Pow(Math.Clamp(-sx, 0.0, 1.0), 1.2) * 0.65);
                var col = Mix(cTop, cBot, abMix);
                col[0] *= basalAo; col[1] *= basalAo; col[2] *= basalAo;
                rings[i, j] = mesh.AddVertex(new Vec3(x, y, zc), new Vec3(cx, sx, 0),
                    col[0], col[1], col[2], roughAlpha, t, 0.5 + 0.5 * cx, 0, 1);
            }
        }

        for (int i = 0; i < rows; i++)
        for (int j = 0; j < radial; j++)
        {
            int n = (j + 1) % radial;
            int a = rings[i, j], b = rings[i, n], c = rings[i + 1, j], d = rings[i + 1, n];
            mesh.AddTriangle(a, c, b);
            mesh.AddTriangle(b, c, d);
        }

        foreach (int row in new[] { 0, rows })
        {
            double ao = row == 0 ? 0.52 : 1.0;
            var col = row == 0 ? cTop : Mix(cTop, cBot, 0.65);
            int center = mesh.AddVertex(axial[row], row == 0 ? -Vec3.Forward : Vec3.Forward,
                col[0] * ao, col[1] * ao, col[2] * ao, roughAlpha, row == 0 ? 0.0 : 1.0, 0.5, 0, 1);
            for (int j = 0; j < radial; j++)
            {
                int n = (j + 1) % radial;
                if (row == 0) mesh.AddTriangle(center, rings[row, j], rings[row, n]);
                else mesh.AddTriangle(center, rings[row, n], rings[row, j]);
            }
        }

        mesh.RecomputeNormals();
        for (int i = 0; i < mesh.Normals.Count; i++) mesh.Normals[i] = -mesh.Normals[i];
        for (int i = 0; i < mesh.VertexCount; i++)
        {
            if (mesh.NormalAt(i).LengthSq < 0.25)
            {
                var p = mesh.Position(i);
                var fallback = PlantMath.SafeNormal(new Vec3(p.X, p.Y, p.Z < 0.5 ? -1 : 1), Vec3.Up);
                mesh.Normals[i * 3] = (float)fallback.X;
                mesh.Normals[i * 3 + 1] = (float)fallback.Y;
                mesh.Normals[i * 3 + 2] = (float)fallback.Z;
            }
        }
        return mesh;
    }

    // 3D folded foliage macro-card mesh for ShootCard, FrondCard, RosetteTierCard, TussockWedgeCard,
    // and ClusterHeadCard. Unit space: X in [-0.5, 0.5], Z in [0, 1], adaxial +Y.
    private static MeshData BuildFolCard(OrganShape s, int detail)
    {
        detail = Math.Clamp(detail, 0, 2);
        float u2x = s.SurfaceForm switch
        {
            OrganSurfaceForm.ShootCard => 3.0f,
            OrganSurfaceForm.FrondCard => 3.25f,
            OrganSurfaceForm.RosetteTierCard => 3.50f,
            OrganSurfaceForm.TussockWedgeCard => 3.75f,
            OrganSurfaceForm.ClusterHeadCard => 4.25f,
            _ => 3.0f,
        };

        var cA = EncRgb(s.ColorAdaxial);
        double roughAlpha = ShapeRoughAlpha(s);
        var m = new MeshData();

        switch (s.SurfaceForm)
        {
            case OrganSurfaceForm.ShootCard:
            {
                if (detail == 0)
                {
                    AppendFolCardSheet(m, s, 5, 3, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                    AppendFolCardSheet(m, s, 4, 3, u2x, cA, roughAlpha, 36.0 * Math.PI / 180.0, 0.032, -0.08);
                }
                else if (detail == 1)
                {
                    AppendFolCardSheet(m, s, 2, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                }
                else
                {
                    AppendFolCardSheet(m, s, 1, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                }
                break;
            }
            case OrganSurfaceForm.TussockWedgeCard:
            {
                if (detail == 0)
                {
                    if (s.LengthToWidth > 4.0f)
                    {
                        // Narrow single grass-blade cards: avoid 36-deg roll because unit-Y scales by len >> 2*halfW.
                        AppendFolCardSheet(m, s, 6, 3, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                    }
                    else
                    {
                        AppendFolCardSheet(m, s, 5, 3, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                        AppendFolCardSheet(m, s, 4, 3, u2x, cA, roughAlpha, 36.0 * Math.PI / 180.0, 0.032, -0.08);
                    }
                }
                else if (detail == 1)
                {
                    AppendFolCardSheet(m, s, 2, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                }
                else
                {
                    AppendFolCardSheet(m, s, 1, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                }
                break;
            }
            case OrganSurfaceForm.FrondCard:
            {
                (int nz, int nx) = detail == 0 ? (8, 4) : detail == 1 ? (4, 2) : (1, 2);
                AppendFolCardSheet(m, s, nz, nx, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                break;
            }
            case OrganSurfaceForm.RosetteTierCard:
            {
                (int nz, int nx) = detail == 0 ? (5, 4) : detail == 1 ? (2, 2) : (1, 2);
                AppendFolCardSheet(m, s, nz, nx, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                break;
            }
            case OrganSurfaceForm.ClusterHeadCard:
            {
                if (detail == 0)
                {
                    AppendFolCardSheet(m, s, 3, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                    AppendFolCardSheet(m, s, 3, 2, u2x, cA, roughAlpha, 58.0 * Math.PI / 180.0, -0.015, 0.04);
                    AppendFolCardSheet(m, s, 3, 2, u2x, cA, roughAlpha, -58.0 * Math.PI / 180.0, 0.015, 0.04);
                }
                else if (detail == 1)
                {
                    AppendFolCardSheet(m, s, 2, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                    AppendFolCardSheet(m, s, 2, 2, u2x, cA, roughAlpha, 65.0 * Math.PI / 180.0, 0.0, 0.03);
                }
                else
                {
                    AppendFolCardSheet(m, s, 1, 2, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                }
                break;
            }
            default:
            {
                (int nz, int nx) = detail == 0 ? (4, 2) : detail == 1 ? (2, 2) : (1, 2);
                AppendFolCardSheet(m, s, nz, nx, u2x, cA, roughAlpha, 0.0, 0.0, 0.0);
                break;
            }
        }

        return m;
    }

    private static void AppendFolCardSheet(MeshData m, OrganShape s, int nz, int nx, float u2x, double[] cA,
        double roughAlpha, double rollRad, double archOffset, double crossArchOffset)
    {
        var idx = new int[nz + 1, nx + 1];
        var localPos = new Vec3[nz + 1, nx + 1];
        double cr = Math.Cos(rollRad), sr = Math.Sin(rollRad);

        for (int i = 0; i <= nz; i++)
        {
            double z = i / (double)nz;
            for (int j = 0; j <= nx; j++)
            {
                double w01 = j / (double)nx;
                double w = w01 - 0.5;
                var p0 = EvaluateFolCardPoint(s, z, w);
                if (archOffset != 0.0 || crossArchOffset != 0.0)
                    p0 = new Vec3(p0.X, p0.Y + archOffset * Math.Sin(Math.PI * z) + crossArchOffset * (0.25 - w * w), p0.Z);
                localPos[i, j] = p0;
                var pos = new Vec3(p0.X * cr - p0.Y * sr, p0.X * sr + p0.Y * cr, p0.Z);
                idx[i, j] = m.AddVertex(pos, new Vec3(-sr, cr, 0.0), cA[0], cA[1], cA[2], roughAlpha, z, w01, u2x, 1.0f);
            }
        }

        for (int i = 0; i < nz; i++)
        {
            for (int j = 0; j < nx; j++)
            {
                int a = idx[i, j], b = idx[i, j + 1], c = idx[i + 1, j], d = idx[i + 1, j + 1];
                // Match BuildLamina front-face winding (clockwise from +Y, cross.Y < 0).
                m.AddTriangle(a, b, c);
                m.AddTriangle(b, d, c);
            }
        }

        for (int i = 0; i <= nz; i++)
        {
            for (int j = 0; j <= nx; j++)
            {
                var p0 = localPos[i, j];
                var along = m.Position(idx[Math.Min(nz, i + 1), j]) - m.Position(idx[Math.Max(0, i - 1), j]);
                var across = m.Position(idx[i, Math.Min(nx, j + 1)]) - m.Position(idx[i, Math.Max(0, j - 1)]);
                var geomN = along.Cross(across);
                var domeLocal = new Vec3(p0.X * 0.65, 1.0, (p0.Z - 0.35) * 0.55).Normalized();
                var domeN = new Vec3(domeLocal.X * cr - domeLocal.Y * sr, domeLocal.X * sr + domeLocal.Y * cr, domeLocal.Z);
                var n = geomN.LengthSq > 1e-18 ? geomN.Normalized() * 0.38 + domeN * 0.62 : domeN;
                n = n.LengthSq > 1e-18 ? n.Normalized() : new Vec3(-sr, cr, 0.0);
                int v = idx[i, j] * 3;
                m.Normals[v] = (float)n.X;
                m.Normals[v + 1] = (float)n.Y;
                m.Normals[v + 2] = (float)n.Z;
            }
        }
    }

    private static Vec3 EvaluateFolCardPoint(OrganShape s, double z, double w)
    {
        switch (s.SurfaceForm)
        {
            case OrganSurfaceForm.ShootCard:
            {
                double py = Math.Abs(w) * 0.14 + 0.022 * Math.Sin(Math.PI * z) - z * z * Math.Max(0.08, s.MidribCurl);
                return new Vec3(w, py, z);
            }
            case OrganSurfaceForm.FrondCard:
            {
                if (s.Name == "swanfrond_frond")
                {
                    double sNeck = Math.Pow(Math.Max(0.0, (z - 0.35) / 0.65), 2.1) * Math.Max(0.24, s.MidribCurl);
                    double swanPy = 0.06 * Math.Sin(Math.PI * z) - sNeck + Math.Abs(w) * 0.08;
                    return new Vec3(w, swanPy, z);
                }
                double py = -z * z * Math.Max(0.18, s.MidribCurl) + Math.Abs(w) * 0.08;
                return new Vec3(w, py, z);
            }
            case OrganSurfaceForm.RosetteTierCard:
            {
                double py = 0.008 + 0.12 * z * (1.0 - 0.32 * z * z) + 0.08 * (w * w * 4.0) + 0.015 * Math.Sin(w * 6.0 * Math.PI) * z - 0.03 * z * z * z;
                return new Vec3(w, py, z);
            }
            case OrganSurfaceForm.TussockWedgeCard:
            {
                double py = 0.010 + (0.25 - w * w) * 0.12 + 0.10 * z - 0.22 * z * z;
                return new Vec3(w, py, z);
            }
            case OrganSurfaceForm.ClusterHeadCard:
            {
                double py = 0.14 * Math.Sin(Math.PI * z) + (0.25 - w * w) * 0.12;
                return new Vec3(w, py, z);
            }
            default:
                return new Vec3(w, 0.0, z);
        }
    }
}
