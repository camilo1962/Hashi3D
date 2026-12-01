using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Conserva las posiciones originales del prefab para permitir cambios repetidos.
public sealed class Hashi3DNodeLayout : MonoBehaviour
{
    private struct LabelPose
    {
        public Transform transform;
        public Vector3 position, scale, normal;
        public Quaternion rotation;
        public bool active;
    }
    private readonly List<LabelPose> labels=new List<LabelPose>();
    private Vector3 originalScale;
    private bool captured;
    private void Capture()
    {
        if(captured) return; captured=true; originalScale=transform.localScale;
        foreach(Transform child in transform)
        {
            if(child.GetComponent<TextMeshPro>()==null) continue;
            Vector3 p=child.localPosition;
            // En el prefab TextMeshPro mira hacia -Z local. La rotación, no la
            // posición anclada del RectTransform, identifica su cara original.
            Vector3 outward=-(child.localRotation*Vector3.forward);
            labels.Add(new LabelPose { transform=child, position=p, scale=child.localScale, rotation=child.localRotation, normal=outward.normalized, active=child.gameObject.activeSelf });
        }
    }
    // Números planos tangentes a la esfera, caras de prismas y lados del cono.
    public void Apply(int shape,float size,float labelSize,bool showConeTop,float offset)
    {
        Capture(); transform.localScale=originalScale*Mathf.Clamp(size,1f,2f);
        foreach(var label in labels)
        {
            if(label.transform==null) continue;
            Vector3 normal=label.normal, targetNormal=normal, pos=label.position;
            bool top=normal.y>0.7f, bottom=normal.y<-.7f;
            bool visible=label.active && !(shape==4 && top && !showConeTop);
            label.transform.gameObject.SetActive(visible);
            label.transform.localScale=label.scale*Mathf.Clamp(labelSize,.2f,1f);
            label.transform.localRotation=label.rotation;
            if(shape==0 || shape==1)
            {
                // Cubo y esfera tienen una superficie a radio 0.5 en los seis ejes.
                pos=normal*(.5f+offset);
            }
            else if((shape==2 || shape==3) && !top && !bottom)
            {
                int sides=shape==2 ? 5 : 6; float best=-2f; Vector3 faceNormal=normal;
                for(int i=0;i<sides;i++)
                {
                    float angle=2f*Mathf.PI*(i+.5f)/sides;
                    var n=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    float dot=Vector3.Dot(n,normal);
                    if(dot>best) { best=dot; faceNormal=n; }
                }
                targetNormal=faceNormal;
                pos=faceNormal*(.5f*Mathf.Cos(Mathf.PI/sides)+offset);
                label.transform.localRotation=Quaternion.FromToRotation(normal,targetNormal)*label.rotation;
            }
            else if(shape==4 && !top && !bottom)
            {
                var radial=new Vector3(normal.x,0,normal.z).normalized;
                float y=-.17f, radius=.5f*(.5f-y);
                targetNormal=(radial+Vector3.up*.5f).normalized;
                pos=radial*radius+Vector3.up*y+targetNormal*offset;
                label.transform.localRotation=Quaternion.FromToRotation(normal,targetNormal)*label.rotation;
            }
            else pos=normal*(.5f+offset);
            label.transform.localPosition=pos;
        }
    }
}
