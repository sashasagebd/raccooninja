namespace UnityEngine {
  public struct Vector2Int : System.IEquatable<Vector2Int> {
    public int x, y; public Vector2Int(int x,int y){this.x=x;this.y=y;}
    public static Vector2Int zero=>new(0,0); public static Vector2Int one=>new(1,1); public static Vector2Int up=>new(0,1);
    public static Vector2Int operator+(Vector2Int a,Vector2Int b)=>new(a.x+b.x,a.y+b.y);
    public static Vector2Int operator-(Vector2Int a,Vector2Int b)=>new(a.x-b.x,a.y-b.y);
    public static bool operator==(Vector2Int a,Vector2Int b)=>a.x==b.x&&a.y==b.y;
    public static bool operator!=(Vector2Int a,Vector2Int b)=>!(a==b);
    public bool Equals(Vector2Int o)=>this==o; public override bool Equals(object o)=>o is Vector2Int v&&this==v;
    public override int GetHashCode()=>x*397^y; public override string ToString()=>$"({x},{y})";
  }
  public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} }
  public struct Rect { public float x,y,width,height; public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;} }
  public static class Mathf { public static int Max(int a,int b)=>System.Math.Max(a,b); public static int Min(int a,int b)=>System.Math.Min(a,b);
    public static float Max(float a,float b)=>System.Math.Max(a,b); public static int Clamp(int v,int a,int b)=>System.Math.Max(a,System.Math.Min(b,v)); }
}
