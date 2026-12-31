using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 进阶法术与传奇符文图案
    /// </summary>
    public sealed partial class TowerHud
    {
        /// <summary>
        /// 使用统一的局部坐标绘制图标
        /// </summary>
        private void AdvancedIcon(Rune rune, float x, float y, float scale, Color c)
        {
            float X(float v) => x+v*scale;
            float Y(float v) => y+v*scale;
            void L(float a,float b,float u,float v,float w=5) => Line(X(a),Y(b),X(u),Y(v),w*scale,c);
            void D(float a,float b,float r) => Diamond(X(a),Y(b),r*scale,c);
            void O(float a,float b,float r,int n=16) => Circle(X(a),Y(b),r*scale,4*scale,c,n);
            void Ray(float a,float r,float length)
            {
                float u = Mathf.Sin(a), v = Mathf.Cos(a);
                L(u*r,v*r,u*(r+length),v*(r+length),4);
            }
            switch (rune)
            {
                case Rune.Well: O(0,0,22); O(0,0,14); L(-36,14,36,-14); break;
                case Rune.Boomerang: L(-34,19,0,-21,10); L(0,-21,34,19,10); L(-18,23,0,2,3); break;
                case Rune.Eye: L(-36,0,0,-22); L(0,-22,36,0); L(36,0,0,22); L(0,22,-36,0); D(0,0,14); break;
                case Rune.Snake: D(17,-21,12); L(16,-21,-19,-14,8); L(-19,-14,16,12,7); L(16,12,-20,27); break;
                case Rune.Mine: O(0,0,18,8); D(0,0,9); for(int i=0;i<8;i++) Ray(i*.7854f,16,17); break;
                case Rune.Bat:
                    D(0,0,13);
                    for(int i=-1;i<=1;i+=2){L(0,0,34*i,-22,8); L(34*i,-22,22*i,12,5); L(22*i,12,9*i,4);}
                    break;
                case Rune.Crystal: L(0,-35,-17,1); L(-17,1,0,34); L(0,34,17,1); L(17,1,0,-35); L(0,-32,0,32,3); break;
                case Rune.Boulder: O(0,0,28,7); L(-19,-17,4,-7); L(4,-7,16,23); L(4,-7,25,-15); break;
                case Rune.Sun: O(0,0,16); D(0,0,11); for(int i=0;i<9;i++) Ray(i*.698f,23,12); break;
                case Rune.Tornado: for(int i=0;i<5;i++) L(-32+i*8,-24+i*13,32-i*6,-31+i*13); break;
                case Rune.Orbit: O(0,0,28); D(0,0,9); D(-20,-20,10); D(20,20,10); break;
                case Rune.Spiral:
                    for(int i=0;i<40;i++)
                    {
                        float a=i*.31f,b=a+.31f;
                        L(i*.8f*Mathf.Cos(a),i*.8f*Mathf.Sin(a),(i+1)*.8f*Mathf.Cos(b),(i+1)*.8f*Mathf.Sin(b),4);
                    }
                    break;
                case Rune.Return: L(-26,-14,22,-14); L(22,-14,22,19); L(22,19,-19,19); L(-26,-14,-9,-30); L(-26,-14,-9,2); break;
                case Rune.Wave: L(-33,0,-16,-18); L(-16,-18,16,18); L(16,18,33,0); D(16,18,8); break;
                case Rune.Bounce: L(-31,9,-12,-23); L(-12,-23,10,23); L(10,23,31,-10); D(-12,-23,8); D(10,23,8); break;
                case Rune.Slow: L(-26,-28,26,-28); L(-22,-28,22,28); L(22,-28,-22,28); L(-26,28,26,28); D(0,17,8); break;
                case Rune.Hover: D(0,-10,19); L(-32,17,32,17); L(-17,28,17,28,3); break;
                case Rune.Split: D(0,21,11); L(0,10,-25,-21); L(0,10,25,-21); D(-25,-21,8); D(25,-21,8); break;
                case Rune.Growth: D(-25,18,6); D(-6,2,10); D(20,-17,16); break;
                case Rune.Ghost: O(0,-9,21); L(-21,-9,-21,26); L(21,-9,21,26); L(-21,26,0,13); L(21,26,0,13); D(0,-8,7); break;
                case Rune.Kill: O(0,0,29,6); L(-14,-14,14,14); L(-14,14,14,-14); break;
                case Rune.Distance: L(-28,0,28,0); for(int i=-1;i<=1;i++) L(i*28,-13,i*28,13); break;
                case Rune.Returned: O(0,0,30); L(-15,0,16,0); L(-15,0,0,-14); L(-15,0,0,14); break;
                case Rune.Near: O(0,0,31); D(0,-14,8); D(-13,9,8); D(13,9,8); break;
                case Rune.Delay: O(0,0,28); L(-7,-13,-7,13); L(7,-13,7,13); break;
                case Rune.RandomPair: O(0,0,34,4); D(0,-14,6); D(-14,0,6); D(14,0,6); D(0,14,6); break;
                case Rune.Chance: L(-23,28,23,-28); O(-16,-15,9); O(16,15,9); break;
                case Rune.Mirror: L(0,-30,0,30); for(int i=-1;i<=1;i+=2){L(11*i,-20,31*i,0);L(31*i,0,11*i,20);} break;
                case Rune.Alternate: L(-27,-10,27,-10); L(27,-10,9,-26); L(27,10,-27,10); L(-27,10,-9,26); break;
                case Rune.Charge: for(int i=0;i<3;i++) L(-21+i*21,24,-21+i*21,3-i*15,12); break;
                case Rune.Stop: O(0,0,32,8); O(0,0,19,4); D(0,0,8); break;
                case Rune.Gravity: D(0,0,9); for(int i=0;i<4;i++){Ray(i*1.57f,14,21);D(Mathf.Sin(i*1.57f)*17,Mathf.Cos(i*1.57f)*17,6);} break;
                case Rune.Devour: O(0,0,29,8); O(0,0,16,6); for(int i=0;i<6;i++) Ray(i*1.047f,16,9); break;
                case Rune.Rewind: for(int i=0;i<2;i++){L(-31+26*i,0,-7+26*i,-22);L(-31+26*i,0,-7+26*i,22);} break;
                case Rune.Parasite: O(0,0,19,6); D(0,0,10); for(int i=-1;i<=1;i++) { L(-32,i*21,-15,i*10);L(32,i*21,15,i*10); } break;
                case Rune.Copy: O(-10,-8,24,4); O(10,8,24,4); break;
                case Rune.Overload: D(0,0,19); for(int i=0;i<8;i++) Ray(i*.7854f,19,17); break;
                case Rune.Recursive: O(-15,0,17,6); O(15,0,17,6); D(0,0,7); D(-15,0,6); D(15,0,6); break;
            }
        }
    }
}
