using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicHarvestman(MeshData m)
    {
        // One fused oval instead of a separate head sphere. The short coxae
        // enter this envelope; long femora and fine curved tarsi read as limbs.
        // Smooth dome convergence stations eliminate anterior/posterior cap creases.
        double[][] profile = {
            new[]{.184,.177,.001,.001}, new[]{.172,.180,.027,.041}, new[]{.155,.184,.049,.075},
            new[]{.095,.198,.075,.112}, new[]{.010,.205,.083,.132},
            new[]{-.095,.202,.073,.117}, new[]{-.162,.198,.041,.066},
            new[]{-.178,.196,.022,.036}, new[]{-.187,.195,.001,.001}
        };
        var rings = new List<double[]>();
        for (int k=0;k<profile.Length-1;k++) for(int j=0;j<8;j++)
        {
            double t=j/8.0;var a=profile[Math.Max(0,k-1)];var b=profile[k];
            var c=profile[k+1];var d=profile[Math.Min(profile.Length-1,k+2)];
            var row=new double[4];
            for(int n=0;n<4;n++) row[n]=.5*(2*b[n]+(-a[n]+c[n])*t+
                (2*a[n]-5*b[n]+4*c[n]-d[n])*t*t+(-a[n]+3*b[n]-3*c[n]+d[n])*t*t*t);
            row[2]=Math.Max(.001,row[2]);row[3]=Math.Max(.001,row[3]);rings.Add(row);
        }
        rings.Add(profile[^1]);const int sides=32;int first=m.VertexCount;
        for(int i=0;i<rings.Count;i++) for(int j=0;j<=sides;j++)
        {
            var row=rings[i];double a=Math.Tau*j/sides;
            m.AddVertex(new Vec3(row[0],row[1]+row[2]*Math.Sin(a),row[3]*Math.Cos(a)),
                Vec3.Up,Body,0,(row[0]+.187)/.371,(double)j/sides,1,0);
        }
        for(int i=0;i<rings.Count-1;i++) for(int j=0;j<sides;j++)
        {
            int a=first+i*(sides+1)+j,b=a+sides+1;
            m.Indices.AddRange(new[]{a,a+1,b,a+1,b+1,b});
        }
        foreach(int i in new[]{0,rings.Count-1})
        {
            int centre=m.VertexCount;var row=rings[i];
            m.AddVertex(new Vec3(row[0],row[1],0),Vec3.Up,Body,0,i==0?1:0,.5,1,0);
            for(int j=0;j<sides;j++)
            {
                int a=first+i*(sides+1)+j;
                m.Indices.AddRange(i==0?new[]{centre,a+1,a}:new[]{centre,a,a+1});
            }
        }
        // Dorsal ocularium crowned as a twin-horned bronze turret (region 5)
        HarvestmanOval(m,new Vec3(.072,.274,0),new Vec3(.023,.019,.026),5,12,18);
        foreach(double side in new[]{-1.0,1.0})
        {
            HarvestmanOval(m,new Vec3(.073,.280,.023*side),new Vec3(.007,.006,.0035),2,10,14);
            // Twin curved bronze turret horns
            Primitives.Tube(m,new[]{new Vec3(.070,.284,.011*side),new Vec3(.075,.299,.016*side),new Vec3(.083,.316,.020*side)},
                new[]{.0055,.0035,.0010},8,(i,v)=>Region(i/2.0,v,5));
            for(int k=0;k<4;k++)
            {
                double x=.115-k*.075,sweep=(1.5-k)*.17,span=k==1?.74:k==2?.64:.56;
                var root=new Vec3(x,.191,.091*side);
                var knee=new Vec3(x+sweep*.56,.310,span*.46*side);
                var tarsus=new Vec3(x+sweep,.055,span*.83*side);
                var toe=new Vec3(x+sweep+.035,.006,span*side);
                DetailedTube(m,root,new[]{root,root+new Vec3(sweep*.12,.019,.032*side),
                    knee,tarsus,new Vec3(toe.X-.01,.010,(span-.025)*side),toe},
                    new[]{.0085,.008,.0052,.0026,.0018,.0011},sides:10);
                DetailedTube(m,root,new[]{toe,toe+new Vec3(.012,.003,.004*side),
                    toe+new Vec3(.018,.001,.002*side)},new[]{.0012,.0008,.0002},distal:true,sides:6);
            }
            // Held-forward articulated mantis/pseudoscorpion micro-pincers (role 3)
            var palp=new Vec3(.143,.165,.042*side);
            var palm=new Vec3(.278,.195,.055*side);
            DetailedTube(m,palp,new[]{palp,new Vec3(.195,.176,.070*side),
                new Vec3(.242,.191,.066*side),palm},
                new[]{.0085,.0070,.0065,.0095},role:3,sides:10);
            int palmFirst=m.VertexCount;
            BodySegment(m,palm,new Vec3(.016,.011,.010),8,12,(a,b)=>Region(a,b,5));
            AttachSpan(m,palmFirst,palp,3);
            DetailedTube(m,palp,new[]{palm,new Vec3(.302,.206,.048*side),new Vec3(.322,.203,.036*side)},
                new[]{.0055,.0038,.0012},region:5,role:3,sides:6);
            DetailedTube(m,palp,new[]{palm,new Vec3(.300,.184,.050*side),new Vec3(.318,.185,.038*side)},
                new[]{.0050,.0034,.0012},region:5,role:3,sides:6);
            var jaw=new Vec3(.161,.165,.018*side);
            DetailedTube(m,jaw,new[]{jaw,jaw+new Vec3(.026,-.022,0),jaw+new Vec3(.016,-.030,0)},
                new[]{.007,.005,.001},region:7,role:3,sides:8);
        }
        // Seed zero bypasses inherited morphology, so neutral and inherited
        // specimens must both begin on the same visible support plane.
        double lift=.002-m.Bounds().Min.Y;
        for(int i=0;i<m.VertexCount;i++) m.Positions[i*3+1]+=(float)lift;
        m.RecomputeNormals();
        // Weld j == 0 and j == sides seam normals on the soma to eliminate right-side highlight discontinuity
        for(int i=0;i<rings.Count;i++)
        {
            int idx0=first+i*(sides+1);
            int idxS=idx0+sides;
            var n=(m.NormalAt(idx0)+m.NormalAt(idxS)).Normalized();
            m.Normals[idx0*3]=m.Normals[idxS*3]=(float)n.X;
            m.Normals[idx0*3+1]=m.Normals[idxS*3+1]=(float)n.Y;
            m.Normals[idx0*3+2]=m.Normals[idxS*3+2]=(float)n.Z;
        }
    }

    private static void HarvestmanOval(MeshData m,Vec3 centre,Vec3 radii,int region,int rings,int sides)
    {
        BodySegment(m,centre,radii,rings,sides,(a,b)=>Region(a,b,region));
    }
}
