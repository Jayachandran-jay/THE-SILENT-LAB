using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;

public sealed partial class Courtyard
{
    void BrokenPane(float x,float y,Surface pane)
    {
        var state=R.state;
        Block(black,x,y,19.46f,1.21f,1.43f,.04f);
        V centre=new(x,y,19.33f);
        V impact=centre+new V(Rand(-.22f,.22f),Rand(-.25f,.25f),0);
        V[] corners={new(-.60f,-.71f,0),new(-.60f,.71f,0),new(.60f,.71f,0),new(.60f,-.71f,0)};
        for(int edge=0;edge<4;edge++){
            V a=centre+corners[edge],b=centre+corners[(edge+1)%4];
            V last=a;
            for(int k=1;k<=7;k++){
                V next=V.Lerp(a,b,k/7f);
                V tip=V.Lerp((last+next)/2,impact,Rand(.05f,.69f));
                pane.Quad(last,next,tip,tip);
                V glint=V.Lerp(next,last,.065f)-V.forward*.002f;
                stone.Quad(next,tip,glint,glint);
                last=next;
            }
        }
        R.state=state;
    }

    void Weathering()
    {
        var damp=Make("Water damage","645F4C",.16f,"plastered_wall_02");
        var chip=Make("Spalled cement","81776B",.15f,"concrete_floor_02");
        void Crack(V p,V step,int segments,float width){
            V cross=new(-step.y,step.x,0);
            V offset=cross.normalized*width;
            for(int i=0;i<segments;i++){
                V q=p+step+cross*Rand(-.81f,.81f);
                V end=offset*(1-(i+.8f)/segments);
                steel.Quad(p-offset,p+offset,q+end,q-end);
                if(i==segments/2 && segments>5)
                    Crack(q,step*.4f+cross*.8f,4,width*.44f);
                p=q;
            }
        }
        Crack(new(7.7f,10.93f,18.48f),new(-.094f,-.16f,0),17,.036f);
        Crack(new(-3.91f,4.32f,16.50f),new(.026f,-.115f,0),13,.019f);
        Crack(new(1.8f,4.74f,15.63f),new(.104f,-.027f,0),11,.022f);
        Crack(new(-7.36f,11.96f,17.785f),new(-.012f,-.15f,0),16,.024f);
        for(int j=0;j<120;j++){
            float x=Rand(-4.95f,4.95f);
            float h=Rand(.02f,.32f)*(.3f+.7f*Pow(Abs(x)/5,2));
            V p=new(x,4.746f,15.64f);
            V w=V.right*Rand(.009f,.068f);
            damp.Quad(p-w,p+w,p+V.down*h,p+V.down*h);
        }
        // Broken conduit hangs from the left corner of the canopy.
        V Cable(float t)=>new(-4.81f+1.41f*t,4.31f-1.07f*Sin(PI*t)-.29f*t,15.84f+.21f*t);
        for(int j=0;j<20;j++)Branch(Cable(j/20f),Cable((j+1)/20f),.017f,black);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<65;j++){
                float x=side*Rand(3.15f,5.65f),z=Rand(14.6f,17.38f);
                float y=Abs(x)>4.5f?0:.18f*Clamp(1+Floor((z-15.79f)/.42f),0,4);
                float size=Rand(.025f,.185f);
                V p=new(x,y+.004f,z);
                V apex=p+V.up*size*Rand(.23f,.86f);
                V last=p+V.right*size;
                var mat=j%3==0?stone:chip;
                for(int k=1;k<=6;k++){
                    float a=k*PI/3;
                    V next=p+new V(Cos(a),0,Sin(a))*size*(k==6?1:Rand(.45f,1.12f));
                    mat.Quad(last,apex,next,next);
                    last=next;
                }
            }
            for(int j=0;j<110;j++){
                V p=new(side*Rand(4.6f,5.85f),0,Rand(15,18.8f));
                RegisterGrass(p);
                Leaf(p,new(Rand(-.18f,.18f),Rand(.15f,.52f),Rand(-.17f,.17f)),.028f,foliage[j%4]);
            }
        }
    }
}
