using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// All coordinates are in metres. Roads run through the square to the east ford.
public sealed class BriarLandscape : MonoBehaviour
{
    readonly List<NavMeshBuildSource> sources = new();
    readonly Dictionary<string, Material> paints = new();
    readonly Dictionary<string, GameObject> templates = new();
    readonly List<(Bounds bounds, Renderer[] parts)> roofs = new();
    NavMeshDataInstance navigation;
    NavMeshData data;
    Transform wizard;
    Camera eye;
    Mesh cube;
    readonly Dictionary<string,List<Matrix4x4>> details = new();
    static float Roll(float a,float b) => Random.Range(a,b);
    static Vector3 At(float x,float z,float height=0) => new(x,height,z);

    Material Paint(string hex)
    {
        if (paints.TryGetValue(hex,out var result)) return result;
        ColorUtility.TryParseHtmlString("#"+hex,out var dye);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=hex};
        m.SetColor("_BaseColor",dye);
        m.SetFloat("_Smoothness",.06f);
        if (hex=="FFE282")
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",dye*1.35f);
        }
        return paints[hex]=m;
    }

    // Explicit volumes keep decorative geometry, chimneys and roofs off the path network.
    void Footprint(float x,float z,float width,float depth,float angle=0,bool road=false)
    {
        sources.Add(new NavMeshBuildSource {
            shape=road?NavMeshBuildSourceShape.Box:NavMeshBuildSourceShape.ModifierBox, area=road?0:1,
            size=road?new Vector3(width,1,depth):new Vector3(width+.65f,3,depth+.65f),
            transform=Matrix4x4.TRS(At(x,z,road?-.5f:1),Quaternion.Euler(0,angle,0),Vector3.one)
        });
    }

    void Place(string id,float x,float z,float yaw=0,float width=0,float depth=0,float scale=1)
    {
        bool plant=id is "Pine" or "Maple" or "Oak" or "Bush" or "Rock";
        if (!templates.TryGetValue(id,out var src))
        {
            src=Resources.Load<GameObject>("Village/"+(plant?"Nature/":"Buildings/")+id);
            templates[id]=src;
        }
        if (!src) {Debug.LogError("Missing scenery "+id);return;}
        var obj=Instantiate(src,At(x,z),Quaternion.Euler(0,yaw,0),transform);
        obj.name=id;
        obj.transform.localScale*=scale;
        var parts=obj.GetComponentsInChildren<Renderer>();
        Bounds bounds=new(obj.transform.position,Vector3.zero);
        foreach(var part in parts)
        {
            var mats=part.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                var n=mats[i].name;
                int cut=n.LastIndexOf('_');
                if(cut>=0 && n.Length>=cut+7) mats[i]=Paint(n.Substring(cut+1,6));
            }
            part.sharedMaterials=mats;
            bounds.Encapsulate(part.bounds);
        }
        if(bounds.size.y>2.6f && Abs(x)<35 && Abs(z)<23) roofs.Add((bounds,parts));
        if(width>0) Footprint(x,z,width,depth,yaw);
    }

    void Block(string color,Vector3 center,Vector3 size,float yaw=0,float lean=0)
    {
        if(!details.TryGetValue(color,out var batch)) details[color]=batch=new();
        batch.Add(Matrix4x4.TRS(center,Quaternion.Euler(0,yaw,lean),size));
    }

    void FinishDetails()
    {
        foreach(var batch in details)
        {
            var pieces=batch.Value.ConvertAll(m=>new CombineInstance {mesh=cube, transform=m});
            var combined=new Mesh {indexFormat=IndexFormat.UInt32};
            combined.CombineMeshes(pieces.ToArray());
            var go=new GameObject("Details "+batch.Key);
            go.transform.SetParent(transform);
            go.AddComponent<MeshFilter>().sharedMesh=combined;
            go.AddComponent<MeshRenderer>().sharedMaterial=Paint(batch.Key);
        }
        details.Clear();
    }

    static float Lane(float x,float z)
    {
        float main=Abs(z-.42f*Sin(x*.48f))-1.58f;
        float side=Abs(x-.56f*Sin(z*.43f))-1.45f;
        return Min(Min(main,side),Sqrt(x*x+z*z)-5.5f);
    }

    void Meadow()
    {
        // Paint a continuous grass and gravel field; use one texture across both banks.
        const int n=768;
        var texture=new Texture2D(n,n,TextureFormat.RGBA32,true);
        var pixels=new Color32[n*n];
        Color moss=new Color32(73,126,77,255), grass=new Color32(171,191,82,255);
        Color clay=new Color32(185,133,81,255), dust=new Color32(242,207,142,255);
        for(int j=0;j<n;j++) for(int i=0;i<n;i++)
        {
            float x=(i+.5f)*96/n-48,z=(j+.5f)*96/n-48;
            float a=PerlinNoise(33+x*.21f,30+z*.21f), b=PerlinNoise(75+x*1.4f,38+z*1.4f);
            float path=Lane(x,z)+.7f*(b-.5f)+.6f*(a-.5f);
            float t=.17f*b+.83f*a;
            var c=Color.Lerp(moss,grass,t);
            var road=Color.Lerp(clay,dust,t-.18f*path);
            pixels[j*n+i]=Color.Lerp(road,c,Mathf.SmoothStep(0,1,(path+.12f)*1.7f))*Roll(.95f,1.05f);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        var mat=Paint("FFFFFF");
        mat.SetTexture("_BaseMap",texture);
        // UVs follow world XZ.
        void Bank(float left,float right)
        {
            var go=new GameObject("Meadow");
            go.transform.SetParent(transform);
            Vector3[] points={At(left,-48),At(left,48),At(right,48),At(right,-48)};
            var mesh=new Mesh {vertices=points,uv=System.Array.ConvertAll(points,v=>new Vector2(v.x/96+.5f,v.z/96+.5f)),triangles=new[]{0,1,2,0,2,3}};
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        Bank(-48,14); Bank(19,48);
        Footprint(-6,0,40,40,0,true);
        Footprint(26,0,14,40,0,true);
        Footprint(16.5f,0,5.4f,3.8f,0,true);
        Block("349A9F",At(16.5f,0,-.38f),new(5.1f,.5f,96));
        for(int i=0;i<220;i++)
        {
            float z=Roll(-29,29), x=Roll(14.1f,18.9f);
            Block(i%3==0?"91E2CC":"57BABA",At(x,z,-.12f),new(.05f,.012f,Roll(.15f,.88f)),Roll(-9,9));
        }
        for(int i=0;i<15;i++)
            Block(i%2==0?"99603A":"B97D4C",At(13.98f+i*.36f,0,-.035f),new(.341f,.12f,3.9f),Roll(-1,1));
        foreach(int sign in new[]{-1,1})
        {
            for(int i=0;i<4;i++)
                Block("643F32",At(14+1.67f*i,1.87f*sign,.3f),new(.23f,1.26f,.23f));
            Block("955230",At(16.5f,1.87f*sign,.69f),new(5.4f,.16f,.15f));
            for(float z=-25;z<25;z+=Roll(.7f,1.7f))
            {
                if(Abs(z)<2) continue;
                Place("Rock",16.5f+sign*Roll(2.3f,2.7f),z,Roll(0,360),0,0,Roll(.32f,.83f));
            }
        }
    }

    void Gardens()
    {
        for(int i=0;i<3600;i++)
        {
            float x=Roll(-27,34),z=Roll(-21,21);
            if(x>13.8f && x<19.2f) continue;
            float lane=Lane(x,z);
            if(lane<.1f)
            {
                if(i%2==0) Block(i%4==0?"C59360":"E3C18C",At(x,z,.008f),
                    new(Roll(.08f,.38f),Roll(.012f,.028f),Roll(.08f,.29f)),Roll(-30,30));
                continue;
            }
            if(PerlinNoise(x+43,z+60)<.43f) continue;
            float h=Roll(.09f,.32f);
            for(int j=-1;j<=1;j++)
                Block(j==0?"A1BC4E":"64934B",At(x+j*.067f,z,h*.4f),new(.044f,h,.055f),Roll(-60,60),-j*23);
            if(i%6==0)
                Block(i%18==0?"FFD143":i%18==6?"FFF1CC":"CE7AA3",At(x,z,h),new(.123f,.095f,.12f),Roll(0,90));
        }
        for(int i=0;i<290;i++)
        {
            float x=Roll(-35,40),z=Roll(-29,29);
            if(x>13 && x<20) continue;
            bool edge=Abs(z)>20 || x< -26 || x>33;
            if(!edge && (Lane(x,z)<2 || (x<19 && Abs(z)<14))) continue;
            bool tree=edge || i%3==0;
            string id=tree?(x>19 || i%3==0?"Pine":i%4==0?"Maple":"Oak"):i%2==0?"Bush":"Rock";
            Place(id,x,z,Roll(0,360),tree&&!edge?.84f:0,.84f,Roll(.7f,1.32f));
        }
        foreach(var p in new Vector2[]{new(-12,4),new(10,5),new(6,-6),new(-7,-6),new(-21,4),new(12,-10),new(-14,-9),new(-3,12)})
        {
            Place(p.x>0?"Oak":"Maple",p.x,p.y,Roll(0,360),1,1);
            Place("Bush",p.x-.9f,p.y-.35f);
            Place("Rock",p.x+.7f,p.y-.45f,42,0,0,.7f);
        }
    }

    void Town()
    {
        Place("Inn",-6,9,-9,7.7f,5.9f);
        Place("Cottage",5.6f,8.4f,11,5.8f,4.9f);
        Place("Tower",11,12,0,5,5);
        Place("Cottage",-17,8,-14,6,5);
        Place("Cottage",-11,-6,-64,6,5);
        Place("Cottage",10,-6,60,6,5);
        Place("Cottage",-4,-13,-160,6,5);
        Place("Well",2.65f,2.6f,20,2.2f,2);
        Place("Stall",-6,2.9f,-24,3.6f,2);
        Place("Cart",7.6f,2.8f,67,1.7f,2.8f);
        Place("Cart",-14,2,16,1.7f,2.8f);
        foreach(int sign in new[]{-1,1})
        {
            Place("Lantern",sign*2.3f,-5);
            Place("Lantern",sign*2,6);
            Place("Lantern",13.4f,sign*2);
            Place("Lantern",19.6f,sign*2);
            Place("Lantern",-10,sign*2);
        }
        for(int i=0;i<3;i++)
        {
            Place("Fence",-21+3*i,-10,0,3,.2f);
            if(i!=1) Place("Fence",-21+3*i,-3,0,3,.2f);
            Place("Fence",-22.5f,-3.5f-i*3,90,3,.2f);
        }
        // Drooping strings of festival bunting on both approaches.
        foreach(float x in new[]{-10f,13.4f})
        for(int i=0;i<=40;i++)
        {
            float t=i/40f,y=2.68f-1.9f*t*(1-t);
            Block("5A3B32",At(x,4*t-2,y),new(.027f,.036f,.12f));
            if(i%5!=0 || i==0 || i==40) continue;
            for(int j=0;j<5;j++)
                Block(i%10==0?"207886":"D95537",At(x,4*t-2,y-.045f-j*.076f),new(.035f,.08f,.34f-j*.063f));
        }
    }

    public void Build(Transform hero)
    {
        wizard=hero;eye=Camera.main;
        var state=Random.state;
        Random.InitState(9167);
        var shape=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube=shape.GetComponent<MeshFilter>().sharedMesh;
        shape.SetActive(false);Destroy(shape);
        Meadow(); Town(); Gardens(); FinishDetails();
        Random.state=state;
        data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,
            new Bounds(new Vector3(3,0,0),new Vector3(70,12,48)),Vector3.zero,Quaternion.identity);
        navigation=NavMesh.AddNavMeshData(data);
    }

    void LateUpdate()
    {
        // Hide the occluding roof while preserving the shadow on the road.
        var ray=new Ray(eye.transform.position,wizard.position+Vector3.up-eye.transform.position);
        float distance=Vector3.Distance(ray.origin,wizard.position+Vector3.up);
        foreach(var roof in roofs)
        {
            bool hide=roof.bounds.IntersectRay(ray,out float near) && near<distance;
            foreach(var r in roof.parts)
                r.shadowCastingMode=hide?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
        }
    }

    void OnDestroy()
    {
        if(navigation.valid) navigation.Remove();
        if(data) Destroy(data);
    }
}
