using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Northline
{
    // Stable order of the tiles in StoryPortraits. No player identity is assigned.
    public static class StoryRoster
    {
        public readonly struct Role
        {
            public readonly string name, resource;
            public readonly float scale;
            public Role(string name,string resource,float scale)
            {
                this.name=name; this.resource=resource; this.scale=scale;
            }
        }

        public static readonly Role[] Roles =
        {
            new Role("王越",  "StoryYue",  .916f),
            new Role("黄梓轩","StoryHuang",.963f),
            new Role("王鸣谦","StoryMing", .986f),
            new Role("刘浩翔","StoryLiu",  .954f),
            new Role("才盛杰","StoryCai",  .914f),
            new Role("李佳铮","StoryLi",   .954f),
            new Role("樊宗希","StoryFan",  .965f),
            new Role("曲以达","StoryQu",  1.026f)
        };

        public static int Speaker(string name)
        {
            for(int i=0;i<Roles.Length;i++)
                if(name==Roles[i].name || (i==0 && name.StartsWith(Roles[0].name)))return i;
            return -1;
        }

        public static Rect Portrait(int i)
        {
            const float inset=.002f;
            return new Rect(i%4*.25f+inset, (i<4?.5f:0)+inset, .25f-2*inset,.5f-2*inset);
        }
    }

    // One set per active stage or viewer. Textures belong to Resources and are shared.
    // Only these runtime materials are released here. Never edit prefab materials.
    internal sealed class StoryWardrobe : System.IDisposable
    {
        readonly Dictionary<string,Material> fabrics=new Dictionary<string,Material>();
        readonly Shader shader=Resources.Load<Shader>("StoryCharacter");

        Material Fabric(Material source)
        {
            if(!source || !shader)return source;
            string id=source.name;
            if(fabrics.TryGetValue(id,out var shared))return shared;
            Texture map=null;
            string feature=null;
            switch(id)
            {
                case "CampusUniform":map=Resources.Load<Texture2D>("StoryUniform");feature="CAST_CLOTH";break;
                case "NightHair":
                case "SilverHair":map=Resources.Load<Texture2D>("StoryStrands");feature="CAST_HAIR";break;
                case "StoryFace":map=Resources.Load<Texture2D>("StoryFaces");break;
                case "CrewSkin":map=Resources.Load<Texture2D>("StoryCast");break;
                case "LiuSkin":map=Resources.Load<Texture2D>("StoryLiuSkin");break;
                case "Trainers":feature="CAST_SHOE";break;
                default:return source;
            }
            if(!map && feature!="CAST_SHOE")return source;
            var mat=new Material(shader){name=id};
            if(feature!=null)mat.EnableKeyword(feature);
            if(map)mat.mainTexture=map;
            mat.SetFloat("_Silver",id=="SilverHair"?1:0);
            fabrics.Add(id,mat);
            return mat;
        }

        public void Fit(GameObject model)
        {
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)materials[i]=Fabric(materials[i]);
                renderer.sharedMaterials=materials;
            }
        }

        public void Weather(float ash,float fire,float flash)
        {
            var response=new Vector4(ash,fire,flash,0);
            foreach(var m in fabrics.Values)m.SetVector("_Weather",response);
        }

        public void Dispose()
        {
            foreach(var material in fabrics.Values)Object.Destroy(material);
            fabrics.Clear();
        }
    }
}
