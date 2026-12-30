using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Controls;
using static System.Math;

class Preview {
 readonly Viewport3D view;
 readonly OrthographicCamera cam=new OrthographicCamera();
 readonly Model3DGroup scene=new Model3DGroup();
 Point3D center; double az,el,scale,zoom,span; bool face;
 public Preview(Viewport3D viewport){
   view=viewport;view.Camera=cam;
   view.Children.Add(new ModelVisual3D{Content=scene});
   var lights=new Model3DGroup();
   lights.Children.Add(new AmbientLight(Color.FromRgb(78,86,100)));
   lights.Children.Add(new DirectionalLight(Color.FromRgb(210,219,233),new Vector3D(.55,.55,-1)));
   lights.Children.Add(new DirectionalLight(Color.FromRgb(132,154,180),new Vector3D(-.94,-.32,.4)));
   lights.Children.Add(new DirectionalLight(Color.FromRgb(84,91,112),new Vector3D(.1,-1,-.25)));
   lights.Freeze();view.Children.Add(new ModelVisual3D{Content=lights});
   var ink=new MaterialGroup();
   ink.Children.Add(new DiffuseMaterial(Brushes.Black));
   ink.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(26,54,77))));
   ink.Freeze();outline.Material=ink;outline.BackMaterial=ink;
   view.Children.Add(new ModelVisual3D{Content=outline});
   Point start=default;
   view.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(view);view.CaptureMouse();};
   view.MouseMove+=(s,e)=>{if(!view.IsMouseCaptured)return;var now=e.GetPosition(view);face=false;az-=(now.X-start.X)*.012;el=Max(-1.56,Min(1.56,el+(now.Y-start.Y)*.012));start=now;Camera();};
   view.MouseLeftButtonUp+=(s,e)=>view.ReleaseMouseCapture();
   view.MouseWheel+=(s,e)=>{zoom=Max(.04,Min(6,zoom*Pow(.85,e.Delta/120.0)));Camera();};
   view.SizeChanged+=(s,e)=>Camera();
 }
 // Orthographic edge strips are depth-tested by WPF. Draw actual rims,
 // corners and the two silhouettes of a cylinder, never tessellation seams.
 readonly GeometryModel3D outline=new GeometryModel3D();
 readonly List<Action<Vector3D,Action<Point3D,Point3D>>> contours=new List<Action<Vector3D,Action<Point3D,Point3D>>>();
 void Border(Layer part,List<Point> a,List<Point> b,double z,double end,string shape){
  if(a.Count==0)return;
  var lo=a.Select(p=>new Point3D(part.x+p.X,part.y+p.Y,z)).ToArray();
  var hi=b.Select(p=>new Point3D(part.x+p.X,part.y+p.Y,end)).ToArray();
  var normals=new Vector3D[lo.Length];
  for(int i=0;i<lo.Length;i++)
   normals[i]=Vector3D.CrossProduct(lo[(i+1)%lo.Length]-lo[i],hi[i]-lo[i]);
  contours.Add((dir,line)=>{
   bool corners=shape=="hex"||shape=="rect"||shape=="profile";
   for(int i=0;i<lo.Length;i++){
    int j=(i+1)%lo.Length;
    line(lo[i],lo[j]);line(hi[i],hi[j]);
    if(corners||(Vector3D.DotProduct(normals[i],dir)>0)!=(Vector3D.DotProduct(normals[j],dir)>0))
     line(lo[j],hi[j]);
   }
  });
 }
 void Edges(Vector3D dir){
  if(contours.Count==0)return;
  // A collapsed or just updated viewport has no measured width until layout.
  double px=cam.Width/(view.ActualWidth>=1?view.ActualWidth:79);
  double radius=px*(view.ActualWidth<150?.57:.49);
  var mesh=new MeshGeometry3D();
  var points=new Point3DCollection();var indices=new Int32Collection();
  void Line(Point3D p,Point3D q){
   var normal=Vector3D.CrossProduct(dir,q-p);
   if(normal.LengthSquared<1e-15)return;
   normal.Normalize();
   var u=normal*radius;var v=Vector3D.CrossProduct(normal,dir)*radius*.38;
   p+=dir*px*.17-v;q+=dir*px*.17+v;
   int k=points.Count;
   points.Add(p-u);points.Add(q-u);points.Add(q+u);points.Add(p+u);
   indices.Add(k);indices.Add(k+1);indices.Add(k+2);
   indices.Add(k);indices.Add(k+2);indices.Add(k+3);
  }
  foreach(var contour in contours)contour(dir,Line);
  mesh.Positions=points;mesh.TriangleIndices=indices;mesh.Freeze();outline.Geometry=mesh;
 }


 void Camera(){
   var dir=new Vector3D(Cos(el)*Cos(az),Cos(el)*Sin(az),Sin(el));
   double distance=Max(scale,1)*4;
   cam.Position=center+dir*distance;cam.LookDirection=-dir;cam.UpDirection=face?new Vector3D(0,1,0):new Vector3D(0,0,1);
   cam.NearPlaneDistance=.001;cam.FarPlaneDistance=distance*3;
   cam.Width=Max(.01,(face?span:scale)*Max(1,view.ActualWidth/Max(1,view.ActualHeight))*zoom*1.17);
   Edges(dir);
 }
 public void Reset(bool end=false){face=end;az=end?-Math.PI/2:-1.06;el=end?Math.PI/2:.59;zoom=1;Camera();}
 static void Tri(MeshGeometry3D m,Point3D a,Point3D b,Point3D c) {
  if(Vector3D.CrossProduct(b-a,c-a).LengthSquared<1e-18)return;
  int k=m.Positions.Count;m.Positions.Add(a);m.Positions.Add(b);m.Positions.Add(c);
  m.TriangleIndices.Add(k);m.TriangleIndices.Add(k+1);m.TriangleIndices.Add(k+2);
 }
 static void Cap(MeshGeometry3D m,List<Point> outer,List<Point> inner,double z,bool bottom){
   var ys=outer.Concat(inner).Select(p=>Round(p.Y,9)).Distinct().OrderBy(y=>y).ToArray();
   for(int n=1;n<ys.Length;n++){
    double lo=ys[n-1],hi=ys[n],mid=(lo+hi)/2;
    var spans=new List<(double x,double y)>();
    foreach(var loop in new[]{outer,inner})for(int i=0;i<loop.Count;i++){
      Point a=loop[i],b=loop[(i+1)%loop.Count];if((a.Y>mid)==(b.Y>mid))continue;
      double slope=(b.X-a.X)/(b.Y-a.Y);
      spans.Add((a.X+slope*(lo-a.Y),a.X+slope*(hi-a.Y)));
    }
    spans.Sort((a,b)=>(a.x+a.y).CompareTo(b.x+b.y));
    for(int i=1;i<spans.Count;i+=2){
      var l=spans[i-1];var r=spans[i];
      var a=new Point3D(l.x,lo,z);var b=new Point3D(r.x,lo,z);var c=new Point3D(r.y,hi,z);var d=new Point3D(l.y,hi,z);
      if(bottom){Tri(m,a,d,c);Tri(m,a,c,b);}else{Tri(m,a,b,c);Tri(m,a,c,d);}
    }
   }
 }
 static void Wall(MeshGeometry3D m,List<Point> a,List<Point> b,double z,double end,bool inside){
  for(int i=0;i<a.Count;i++){
   int j=(i+1)%a.Count;
   var p=new Point3D(a[i].X,a[i].Y,z);var q=new Point3D(a[j].X,a[j].Y,z);
   var r=new Point3D(b[j].X,b[j].Y,end);var t=new Point3D(b[i].X,b[i].Y,end);
   if(inside){Tri(m,p,t,r);Tri(m,p,r,q);}else{Tri(m,p,q,r);Tri(m,p,r,t);}
  }
 }
 public void Render(Spec s,bool reset){
   scene.Children.Clear();s.Validate();contours.Clear();outline.Geometry=null;
   foreach(var t in s.layers){
    double end=t.z+t.height;
    var low=Layer.Ring(t.shape,t.width,t.depth);var high=t.top>0?Layer.Ring(t.shape,t.top):low;
    var inner=t.hole>0?Layer.Ring(t.bore,t.hole):new List<Point>();
    var none=new List<Point>();
    if(view.IsHitTestVisible&&s.layers.Count<=12){
     Border(t,low,high,t.z,end,t.shape);
     Border(t,inner,inner,t.cut>0?end-t.cut:t.z,end,t.bore);
    }
    var mesh=new MeshGeometry3D();
    Wall(mesh,low,high,t.z,end,false);Wall(mesh,inner,inner,t.cut>0?end-t.cut:t.z,end,true);
    bool underSocket=t.top>0&&s.layers.Any(q=>q.cut>q.height&&Abs(q.z-end)<.00001);
    if(!underSocket)Cap(mesh,high,inner,end,false);
    if(t.cut<=t.height)Cap(mesh,low,t.cut>0?none:inner,t.z,true);
    if(t.cut>0)Cap(mesh,inner,none,end-t.cut,false);
    mesh.Freeze();
    var mat=new MaterialGroup();
    var color=t.label=="平垫"||t.label=="弹垫"?Color.FromRgb(203,156,85):s.code.StartsWith("SEAL")?Color.FromRgb(55,69,84):Color.FromRgb(150,174,197);
    mat.Children.Add(new DiffuseMaterial(new SolidColorBrush(color)));
    mat.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(122,139,158)),36));
    var model=new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=new TranslateTransform3D(t.x,t.y,0)};
    model.Freeze();scene.Children.Add(model);
   }
   var b=scene.Bounds;center=new Point3D(b.X+b.SizeX/2,b.Y+b.SizeY/2,b.Z+b.SizeZ/2);
   span=Max(b.SizeX,b.SizeY);scale=Sqrt(b.SizeX*b.SizeX+b.SizeY*b.SizeY+b.SizeZ*b.SizeZ);
   if(reset)Reset();else Camera();
 }
}
