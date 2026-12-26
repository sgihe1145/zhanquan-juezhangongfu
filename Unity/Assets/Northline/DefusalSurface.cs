using UnityEngine;

namespace Northline
{
    // The generated district and all of its original renderers stay in the scene.
    // Only meshes intersecting the entrances are swapped for pre-cut versions.
    public sealed class DefusalSurface : MonoBehaviour
    {
        public MeshFilter[] floors;
        public Mesh[] original,cut;
        public bool Active {get; private set;}
        Vector3 home;

        public void Enter(Texture2D shade)
        {
            if(Active)return;
            home=transform.position;
            // The old 215 colliders remain at home for other modes. The game layer
            // has its own simulation coordinates, including in remote matches.
            transform.position=DefusalHall.At(0,-.046f,0);
            for(int i=0;i<floors.Length;i++)floors[i].sharedMesh=cut[i];
            Shader.SetGlobalTexture("_NLOverlayMap",shade);
            Shader.SetGlobalVector("_NLOverlay",new Vector4(DefusalHall.Origin,1,0,0));
            Active=true;
        }
        public void Leave()
        {
            if(!Active)return;
            transform.position=home;
            for(int i=0;i<floors.Length;i++)floors[i].sharedMesh=original[i];
            Shader.SetGlobalVector("_NLOverlay",Vector4.zero);
            Shader.SetGlobalTexture("_NLOverlayMap",Texture2D.whiteTexture);
            Active=false;
        }
        void OnDisable()=>Leave();
    }
}
