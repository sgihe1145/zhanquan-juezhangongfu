using UnityEngine;
using UnityEngine.Rendering;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        // The shared generic rig stores head and chest offsets in centimetres.
        // Keep the accessories in bone space so they also follow a lowered head.
        static void Pin(Transform accessory,Transform bone,Vector3 offset)
        {
            accessory.SetParent(bone,false);
            accessory.localPosition=offset*100;
            accessory.localRotation=Quaternion.identity;
            accessory.localScale=Vector3.one*100;
        }
        Material strands;
        void Hair(Extra a,int style)
        {
            if(!strands)
            {
                strands=new Material(Resources.Load<Shader>("StoryCharacter"));
                strands.EnableKeyword("CAST_HAIR");strands.mainTexture=Resources.Load<Texture2D>("StoryStrands");
            }
            const int rings=18,around=72;
            int total=(around+1)*(rings+1);
            var points=new Vector3[total];var uv=new Vector2[total];var mask=new Vector2[total];
            var faces=new int[around*rings*6];
            int index=0;
            for(int j=0;j<=around;j++)
            {
                float angle=j*(Mathf.PI*2/around);
                float front=Mathf.Cos(angle),side=Mathf.Sin(angle);
                float fringe=style==1?.075f:style==2?.13f:style==0?-.051f:0;
                float swept=style==2?.09f*side:style==1?-.092f*side:0;
                float edge=1.59f-.43f*front+.34f*Mathf.Max(0,-front)+
                    (fringe+swept)*Mathf.Max(0,front)+.028f*Mathf.Sin(7*angle+style)+.025f*Mathf.Sin(31*angle);
                float rough=.0014f*Mathf.Sin(27*angle)+.0015f*Mathf.Cos(16*angle);
                float volume=style==1?.008f:style==2?.011f:style==3?.003f:0;
                for(int k=0;k<=rings;k++)
                {
                    float f=(float)k/rings;
                    float u=edge*f,b=Mathf.Pow(Mathf.Sin(u),.78f),top=Mathf.Max(0,Mathf.Cos(u));
                    float width=.098f+rough+volume*.31f*top;
                    int n=k*(around+1)+j;
                    // Calibrated against StudentHead: the crown is 309 mm above
                    // the joint, the ear line 170 mm. Close the pole at one point.
                    points[n]=Pos(side*b*width+top*volume*(style==1?-.33f:.26f),
                        .172f+(.141f+rough*b)*Mathf.Cos(u)+volume*top,
                        .032f+front*b*(.125f+rough+volume*.21f)+volume*top);
                    uv[n]=new Vector2(7f*j/around+.24f*top,1-f);
                    mask[n]=k==rings?Vector2.zero:Vector2.right;
                    if(k==0 || j==0)continue;
                    faces[index++]=n-around-2;faces[index++]=n-1;faces[index++]=n;
                    faces[index++]=n-around-2;faces[index++]=n;faces[index++]=n-around-1;
                }
            }
            var mesh=new Mesh{name="Guard haircut "+style};
            mesh.vertices=points;mesh.uv=uv;mesh.uv2=mask;mesh.triangles=faces;mesh.RecalculateNormals();
            staticMeshes.Add(mesh);
            var hair=Anchor("Hair");Pin(hair,a.head,Vector3.zero);
            hair.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=hair.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=strands;renderer.shadowCastingMode=ShadowCastingMode.Off;
            var tint=new MaterialPropertyBlock();
            tint.SetFloat("_Silver",style==0?.21f:style==8?.35f:style==2?.036f:0);
            renderer.SetPropertyBlock(tint);
        }
        void Gear(Extra a,int index)
        {
            int fabric=index==4?0x32473e:0x635e49,trim=0x22292a;
            var hat=Anchor("Field helmet");int first=root.transform.childCount;
            Add(ball,Pos(0,.211f,.033f),Pos(.248f,.271f,.302f),Quaternion.identity,fabric);
            Add(drum,Pos(0,.211f,.036f),Pos(.249f,.024f,.295f),Quaternion.identity,trim);
            Add(drum,Pos(0,.226f,.036f),Pos(.25f,.009f,.297f),Quaternion.identity,fabric);
            for(int d=-1;d<=1;d+=2)
            {
                Add(ball,Pos(d*.107f,.15f,.034f),Pos(.049f,.103f,.086f),Quaternion.identity,trim);
                Part(d*.118f,.217f,.03f,.025f,.032f,.107f,Steel);
                Pipe(Pos(.1f*d,.17f,.067f),Pos(.061f*d,.066f,.096f),.012f,trim);
                Pipe(Pos(.061f*d,.066f,.096f),Pos(0,.04f,.127f),.014f,trim);
            }
            Part(0,.248f,.173f,.052f,.062f,.016f,trim);
            if(index!=4)
            {
                Add(ball,Pos(0,.109f,.104f),Pos(.184f,.152f,.137f),Quaternion.identity,trim);
                Part(0,.164f,.15f,.171f,.059f,.029f,Ink);
                Part(0,.181f,.164f,.15f,.007f,.006f,Metal);
            }
            Bundle(first,hat);Pin(hat,a.head,Vector3.zero);
            var vest=Anchor("Flak vest");first=root.transform.childCount;
            Add(ball,Pos(0,-.097f,.033f),Pos(.494f,.505f,.401f),Quaternion.identity,fabric);
            Part(0,-.094f,.197f,.356f,.358f,.067f,fabric);
            for(int d=-1;d<=1;d+=2)
            {
                Part(d*.132f,.067f,.059f,.068f,.064f,.29f,trim);
                Part(d*.132f,.024f,.19f,.07f,.145f,.045f,fabric);
                Part(d*.132f,.025f,.217f,.075f,.032f,.013f,trim);
            }
            for(int i=0;i<4;i++)
            {
                float x=-.137f+i*.0915f;
                Part(x,-.183f,.246f,.085f,.138f,.068f,trim);
                Part(x,-.209f,.257f,.09f,.107f,.081f,fabric);
                Part(x,-.186f,.302f,.018f,.072f,.009f,trim);
            }
            for(int i=0;i<3;i++)Part(0,-.094f+i*.034f,.238f,.326f,.017f,.016f,trim);
            if(index==4)Part(-.061f,.029f,.236f,.083f,.034f,.006f,Amber);
            Bundle(first,vest);Pin(vest,a.chest,Vector3.zero);
        }
    }
}
